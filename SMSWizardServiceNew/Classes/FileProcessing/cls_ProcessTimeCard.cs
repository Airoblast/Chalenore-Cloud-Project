using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.FileProcessing
{
    public class cls_ProcessTimeCard
    {
        private readonly string _sourcePath = @"C:\Hosting\ChallenorFinance\ReportData\ToProcess\TimeCard\";
        private readonly string _destinationPath = @"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\TimeCard\";

        public async Task ProcessPendingFiles()
        {
            clsDatabase db = new clsDatabase();
            db.WriteToEventLog("TimeCard Report Processing Started");

            if (!Directory.Exists(_sourcePath))
                Directory.CreateDirectory(_sourcePath);

            if (!Directory.Exists(_destinationPath))
                Directory.CreateDirectory(_destinationPath);

            DirectoryInfo di = new DirectoryInfo(_sourcePath);
            FileInfo[] files = di.GetFiles("*.csv");

            foreach (FileInfo file in files)
            {
                try
                {
                    await ProcessSingleFile(file.FullName);

                    string destFile = Path.Combine(_destinationPath, file.Name);
                    if (File.Exists(destFile))
                        File.Delete(destFile);

                    File.Move(file.FullName, destFile);
                    db.WriteToEventLog($"TimeCard File Processed successfully: {file.Name}");
                }
                catch (Exception ex)
                {
                    db.WriteToEventLog($"Error processing TimeCard file {file.Name}: {ex.Message}");
                }
            }
        }

        public async Task ProcessSingleFile(string filePath)
        {
            clsDatabase db = new clsDatabase();
            string[] lines = File.ReadAllLines(filePath);

            bool inResults = false;
            int nameIndex = -1, deviceIdIndex = -1, taskIdIndex = -1, startIndex = -1, taskTimeIndex = -1;

            var stats = new Dictionary<(string Identifier, string DateStr, string RepName), (int Calls, int Minutes)>();

            for (int lineNo = 0; lineNo < lines.Length; lineNo++)
            {
                string line = lines[lineNo].Trim();
                if (string.IsNullOrWhiteSpace(line)) continue;

                if (!inResults)
                {
                    if (line.Contains("Results") || line.Contains("Device ID"))
                    {
                        inResults = true;
                        if (line.Contains("Device ID"))
                        {
                            var headers = ParseCsvLine(line);
                            for (int h = 0; h < headers.Count; h++)
                            {
                                string hdr = headers[h].Trim('"').Trim().ToLower();
                                if (hdr == "name") nameIndex = h;
                                else if (hdr == "device id") deviceIdIndex = h;
                                else if (hdr == "task id") taskIdIndex = h;
                                else if (hdr == "start") startIndex = h;
                                else if (hdr == "task time") taskTimeIndex = h;
                            }
                        }
                    }
                    continue;
                }

                if (deviceIdIndex == -1 && line.Contains("Device ID"))
                {
                    var headers = ParseCsvLine(line);
                    for (int h = 0; h < headers.Count; h++)
                    {
                        string hdr = headers[h].Trim('"').Trim().ToLower();
                        if (hdr == "name") nameIndex = h;
                        else if (hdr == "device id") deviceIdIndex = h;
                        else if (hdr == "task id") taskIdIndex = h;
                        else if (hdr == "start") startIndex = h;
                        else if (hdr == "task time") taskTimeIndex = h;
                    }
                    continue;
                }

                if (deviceIdIndex == -1) continue;

                var columns = ParseCsvLine(line);
                if (columns.Count <= Math.Max(deviceIdIndex, Math.Max(taskIdIndex, Math.Max(startIndex, taskTimeIndex))))
                    continue;

                string csvName = nameIndex >= 0 && nameIndex < columns.Count ? columns[nameIndex].Trim('"').Trim() : "";
                string deviceId = deviceIdIndex >= 0 && deviceIdIndex < columns.Count ? columns[deviceIdIndex].Trim('"').Trim() : "";
                string taskId = taskIdIndex >= 0 && taskIdIndex < columns.Count ? columns[taskIdIndex].Trim('"').Trim() : "";
                string startStr = startIndex >= 0 && startIndex < columns.Count ? columns[startIndex].Trim('"').Trim() : "";
                string taskTimeStr = taskTimeIndex >= 0 && taskTimeIndex < columns.Count ? columns[taskTimeIndex].Trim('"').Trim() : "";

                if (string.IsNullOrEmpty(deviceId) && string.IsNullOrEmpty(csvName))
                    continue;

                bool isTravel = taskId.Equals("Travel Time", StringComparison.OrdinalIgnoreCase);

                DateTime recordDate;
                if (!DateTime.TryParseExact(startStr, "dd MMMM yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out recordDate))
                {
                    if (!DateTime.TryParse(startStr, out recordDate))
                    {
                        continue;
                    }
                }

                string dateKey = recordDate.ToString("yyyy-MM-dd");

                int minutes = 0;
                if (!string.IsNullOrEmpty(taskTimeStr))
                {
                    var parts = taskTimeStr.Split(':');
                    if (parts.Length == 2 && int.TryParse(parts[0], out int h) && int.TryParse(parts[1], out int m))
                    {
                        minutes = h * 60 + m;
                    }
                }

                string identifier = !string.IsNullOrEmpty(deviceId) ? deviceId : csvName;
                var key = (Identifier: identifier, DateStr: dateKey, RepName: csvName);

                if (!stats.ContainsKey(key))
                {
                    stats[key] = (0, 0);
                }

                var current = stats[key];
                int callInc = isTravel ? 0 : 1;
                stats[key] = (current.Calls + callInc, current.Minutes + minutes);
            }

            foreach (var kvp in stats)
            {
                string identifier = kvp.Key.Identifier;
                string dateStr = kvp.Key.DateStr;
                string csvRepName = kvp.Key.RepName;
                int calls = kvp.Value.Calls;
                int minutes = kvp.Value.Minutes;

                string matchedPName = await ResolvePName(identifier, csvRepName, db);
                if (!string.IsNullOrEmpty(matchedPName))
                {
                    await UpsertDailyCommunication(matchedPName, dateStr, calls, minutes, db);
                }
                else
                {
                    db.WriteToEventLog($"TimeCard Warning: Could not match DeviceID/Name '{identifier}' / '{csvRepName}' to any user in PWords.");
                }
            }
        }

        private async Task<string> ResolvePName(string deviceIdOrName, string csvName, clsDatabase db)
        {
            using (SqlConnection conn = new SqlConnection(db.ConnectionString()))
            {
                await conn.OpenAsync();

                string sqlByDevice = "SELECT TOP 1 PName FROM PWords WHERE DeviceID = @DevID AND DeviceID IS NOT NULL AND DeviceID <> ''";
                using (SqlCommand cmd = new SqlCommand(sqlByDevice, conn))
                {
                    cmd.Parameters.AddWithValue("@DevID", deviceIdOrName);
                    var result = await cmd.ExecuteScalarAsync();
                    if (result != null && result != DBNull.Value && !string.IsNullOrEmpty(result.ToString()))
                    {
                        return result.ToString();
                    }
                }

                if (!string.IsNullOrEmpty(csvName))
                {
                    string sqlByName = "SELECT TOP 1 PName FROM PWords WHERE PName = @Name";
                    using (SqlCommand cmd = new SqlCommand(sqlByName, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", csvName);
                        var result = await cmd.ExecuteScalarAsync();
                        if (result != null && result != DBNull.Value && !string.IsNullOrEmpty(result.ToString()))
                        {
                            return result.ToString();
                        }
                    }
                }
            }

            return null;
        }

        private async Task UpsertDailyCommunication(string employeeName, string dateStr, int calls, int minutes, clsDatabase db)
        {
            string sqlCheck = "SELECT COUNT(1) FROM Daily_Communication WHERE Date = @Date AND Employee = @Employee";
            string sqlUpdate = @"
                UPDATE Daily_Communication 
                SET Calls = @Calls, 
                    CallMin = @CallMin 
                WHERE Date = @Date AND Employee = @Employee";

            string sqlInsert = @"
                INSERT INTO Daily_Communication (Date, Employee, Calls, CallMin, WhatsApp, Emails, SMS, Comments)
                VALUES (@Date, @Employee, @Calls, @CallMin, 0, 0, 0, 0)";

            using (SqlConnection conn = new SqlConnection(db.ConnectionString()))
            {
                await conn.OpenAsync();

                bool exists = false;
                using (SqlCommand cmd = new SqlCommand(sqlCheck, conn))
                {
                    cmd.Parameters.AddWithValue("@Date", dateStr);
                    cmd.Parameters.AddWithValue("@Employee", employeeName);
                    int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                    exists = count > 0;
                }

                if (exists)
                {
                    using (SqlCommand cmd = new SqlCommand(sqlUpdate, conn))
                    {
                        cmd.Parameters.AddWithValue("@Date", dateStr);
                        cmd.Parameters.AddWithValue("@Employee", employeeName);
                        cmd.Parameters.AddWithValue("@Calls", calls);
                        cmd.Parameters.AddWithValue("@CallMin", minutes);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(sqlInsert, conn))
                    {
                        cmd.Parameters.AddWithValue("@Date", dateStr);
                        cmd.Parameters.AddWithValue("@Employee", employeeName);
                        cmd.Parameters.AddWithValue("@Calls", calls);
                        cmd.Parameters.AddWithValue("@CallMin", minutes);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
            }
        }

        private List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            string current = "";

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    current += c;
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current);
                    current = "";
                }
                else
                {
                    current += c;
                }
            }
            result.Add(current);
            return result;
        }
    }
}
