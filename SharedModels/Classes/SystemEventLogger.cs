using System;
using System.Collections.Concurrent;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using SharedModels.DTO.Events;

namespace SharedModels.Classes
{
    /// <summary>
    /// Central audit logger writing to dbo.SystemEvents via dbo.usp_SystemEvents_Log.
    ///
    /// SAFETY CONTRACT (this system runs live financial traffic):
    ///  - Log() NEVER throws, under any circumstance.
    ///  - Log() NEVER blocks the caller: the DB write is fire-and-forget on the
    ///    thread pool, so a slow or dead audit database adds zero latency.
    ///  - Circuit breaker: after 3 consecutive write failures (e.g. the table or
    ///    proc has not been deployed yet) logging pauses for 5 minutes instead of
    ///    hammering the database.
    ///  - In-process de-dup guard: an identical event (same code/client/app/details)
    ///    within 5 minutes is skipped before it even reaches SQL. The stored
    ///    procedure applies the same rule authoritatively across servers.
    /// </summary>
    public static class SystemEventLogger
    {
        /// <summary>
        /// Optional override. When left null the shared SMSWizard connection
        /// (clsDatabase_Shared.ConnectionString) is used.
        /// </summary>
        public static string ConnectionStringOverride { get; set; }

        /// <summary>Set false to disable all event logging without redeploying.</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>Last write failure ("timestamp | exception message"), null if none. For diagnostics.</summary>
        public static string LastError { get; private set; }

        /// <summary>Total successful writes since process start. For diagnostics.</summary>
        public static long SuccessCount { get { return Interlocked.Read(ref _successCount); } }

        /// <summary>Total failed writes since process start. For diagnostics.</summary>
        public static long FailureCount { get { return Interlocked.Read(ref _failureCount); } }

        private static long _successCount;
        private static long _failureCount;

        private static readonly ConcurrentDictionary<string, DateTime> _recent =
            new ConcurrentDictionary<string, DateTime>();
        private static readonly TimeSpan DedupWindow = TimeSpan.FromMinutes(5);

        private static int _consecutiveFailures;
        private static long _pausedUntilTicks; // DateTime ticks; 0 = not paused

        /// <summary>
        /// Queue an event for the SystemEvents audit table. Safe to call from any
        /// business flow: it cannot throw and returns immediately.
        /// </summary>
        public static void Log(SystemEventDto evt)
        {
            try
            {
                if (!Enabled || evt == null ||
                    string.IsNullOrWhiteSpace(evt.EventCode) ||
                    string.IsNullOrWhiteSpace(evt.Event))
                {
                    return;
                }

                DateTime now = DateTime.Now;
                if (now.Ticks < Interlocked.Read(ref _pausedUntilTicks))
                {
                    return; // circuit breaker open - audit DB is unhealthy
                }

                // In-process de-dup: identical event inside the window -> skip the round-trip.
                string key = evt.EventCode + "|" + (evt.ClientID ?? "~") + "|" +
                             (evt.ApplicationID.HasValue ? evt.ApplicationID.Value.ToString() : "~") + "|" +
                             (evt.Details == null ? "~" : evt.Details.GetHashCode().ToString());
                DateTime seen;
                if (_recent.TryGetValue(key, out seen) && now - seen < DedupWindow)
                {
                    return;
                }
                _recent[key] = now;
                if (_recent.Count > 4000)
                {
                    SweepRecent(now);
                }

                // Fire-and-forget: the caller is never awaited, never faulted.
                Task.Run(() => WriteAsync(evt));
            }
            catch
            {
                // Auditing must never break a business flow.
            }
        }

        /// <summary>Convenience overload for the common call shape.</summary>
        public static void Log(string eventCode, string eventText, string source,
                               long? applicationId = null, string clientId = null,
                               string user = null, string details = null, string ipAddress = null,
                               string cellNo = null)
        {
            Log(new SystemEventDto
            {
                EventCode = eventCode,
                Event = eventText,
                Source = source,
                ApplicationID = applicationId,
                ClientID = clientId,
                User = user,
                Details = details,
                IPAddress = ipAddress,
                CellNo = cellNo
            });
        }

        private static async Task WriteAsync(SystemEventDto evt)
        {
            try
            {
                string connectionString = ConnectionStringOverride;
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    connectionString = new clsDatabase_Shared().ConnectionString();
                }

                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand("dbo.usp_SystemEvents_Log", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandTimeout = 10; // audit writes must stay cheap

                    command.Parameters.AddWithValue("@ClientID", (object)Truncate(evt.ClientID, 13) ?? DBNull.Value);
                    command.Parameters.AddWithValue("@ApplicationID", evt.ApplicationID.HasValue ? (object)evt.ApplicationID.Value : DBNull.Value);
                    command.Parameters.AddWithValue("@EventCode", Truncate(evt.EventCode, 50));
                    command.Parameters.AddWithValue("@Event", Truncate(evt.Event, 255));
                    command.Parameters.AddWithValue("@User", (object)Truncate(evt.User, 100) ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Details", (object)evt.Details ?? DBNull.Value);
                    command.Parameters.AddWithValue("@IPAddress", (object)Truncate(evt.IPAddress, 50) ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Source", Truncate(string.IsNullOrWhiteSpace(evt.Source) ? "Unknown" : evt.Source, 50));
                    command.Parameters.AddWithValue("@CellNo", (object)Truncate(evt.CellNo, 25) ?? DBNull.Value);

                    await connection.OpenAsync().ConfigureAwait(false);
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }

                Interlocked.Exchange(ref _consecutiveFailures, 0);
                Interlocked.Increment(ref _successCount);
            }
            catch (Exception ex)
            {
                // Swallow everything; trip the breaker after repeated failures so a
                // missing table / dead DB cannot degrade the live system.
                Interlocked.Increment(ref _failureCount);
                LastError = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + ex.Message;

                // Best-effort diagnostic trail in the existing file logs (WebHookLogs\...\DBLog.log)
                // so silent audit failures are still visible to operations.
                try
                {
                    new clsDatabase_Shared().WriteToEventLog(
                        "SystemEventLogger FAILED (" + evt.EventCode + "): " + ex.Message);
                }
                catch { /* file log unavailable - stay silent */ }

                if (Interlocked.Increment(ref _consecutiveFailures) >= 3)
                {
                    Interlocked.Exchange(ref _pausedUntilTicks, DateTime.Now.AddMinutes(5).Ticks);
                    Interlocked.Exchange(ref _consecutiveFailures, 0);
                }
            }
        }

        private static void SweepRecent(DateTime now)
        {
            foreach (var pair in _recent)
            {
                if (now - pair.Value > DedupWindow)
                {
                    DateTime removed;
                    _recent.TryRemove(pair.Key, out removed);
                }
            }
        }

        private static string Truncate(string value, int maxLength)
        {
            if (value == null)
            {
                return null;
            }
            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }
    }
}
