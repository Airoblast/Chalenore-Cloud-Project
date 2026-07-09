using DataBase;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using SMSWizardREST.Data;
using SMSWizardREST.DataBase;
using SMSWizardREST.Model;
using System;
using TableDependency.SqlClient;
using TableDependency.SqlClient.Base.EventArgs;

namespace SMSWizardREST.Classes
{
    public class ServerTimeNotifier : BackgroundService
    {

        private static readonly TimeSpan Period = TimeSpan.FromSeconds(5);
        private readonly AppSettings _mySettings;
        private readonly ILogger<ServerTimeNotifier> _logger;
        private readonly IHubContext<NotificationsHub, INotificationClient> _context;
        //private static readonly WhatsAppMsgesService _wh = new WhatsAppMsgesService();
        // AppDbContext dbContext = new AppDbContext();
        //// private readonly SqlTableDependency<WhatsAppMsges> _dependency;
        // private readonly SqlTableDependency
        //     <WhatsAppMsges_Meta> _dependency_Meta;
        //// private readonly SqlTableDependency<Groups> _dependencyGroups;
        // private readonly SqlTableDependency<Conversations_Table> _dependencyConversations;
        private string _connectionString;
        private const int PollingIntervalMs = 1000;

        public ServerTimeNotifier(ILogger<ServerTimeNotifier> logger, IOptions<AppSettings> mySettings, IHubContext<NotificationsHub, INotificationClient> context)
        {
            _mySettings = mySettings.Value;
            cls_Global.Settings = mySettings.Value;
            _logger = logger;
            _context = context;
            clsDatabase _db = new clsDatabase();
            _connectionString = _db.ConnectionString();
            //clsDatabase _db = new clsDatabase();
            //_dependency = new SqlTableDependency<WhatsAppMsges>(_connectionstring, "WhatsAppMsges");
            //_dependency.OnChanged += Changed;
            //_dependency.Start();
            //_dependencyGroups = new SqlTableDependency<Groups>(_connectionstring, "Groups");
            //_dependencyGroups.OnChanged += ChangedGroups;
            //_dependencyGroups.Start();
            //_dependencyConversations = new SqlTableDependency<Conversations_Table>(_connectionstring, "Conversations");
            //_dependencyConversations.OnChanged += _dependencyConversations_OnChanged; ;
            //_dependencyConversations.Start();
            //_dependency_Meta = new SqlTableDependency<WhatsAppMsges_Meta>(_connectionstring, "WhatsAppMsges_Meta");
            //_dependency_Meta.OnChanged += _dependency_Meta_Changed;
            //_dependency_Meta.Start();
        }

       

        //private async void _dependencyConversations_OnChanged(object sender, RecordChangedEventArgs<Conversations_Table> e)
        //{
        //    if(e.ChangeType == TableDependency.SqlClient.Base.Enums.ChangeType.Insert)
        //    {
        //        await _context.Clients.All.ReceiveNotification($"ConversationID: " + e.Entity.ConversationID);

        //    }

        //    return;
        //}

        //private async void Changed(object sender, RecordChangedEventArgs<WhatsAppMsges> e)
        //{

        //   // await _context.Clients.All.ReceiveNotification($"WhatsAppMsges Update Group ID: " + e.Entity.Chat_ID);
        //   if(e.Entity.Pc == "Yes")
        //    {
        //        await _context.Clients.All.ReceiveNotification($"OutGoing: " + e.Entity.ToNumber);
        //    }
        //    else
        //    {
        //        await _context.Clients.All.ReceiveNotification($"WhatsAppMsges Update ConversationID: " + e.Entity.Conversation);
        //    }


        //    return;
        //}

        //private async void _dependency_Meta_Changed(object sender, RecordChangedEventArgs<WhatsAppMsges_Meta> e)
        //{

        //    // await _context.Clients.All.ReceiveNotification($"WhatsAppMsges Update Group ID: " + e.Entity.Chat_ID);
        //    if (e.Entity.Pc == "Yes")
        //    {
        //        await _context.Clients.All.ReceiveNotification($"OutGoing: " + e.Entity.ToNumber);
        //    }
        //    else
        //    {
        //        await _context.Clients.All.ReceiveNotification($"WhatsAppMsges Update ConversationID: " + e.Entity.Conversation);
        //    }


        //    return;
        //}
        //private async void ChangedGroups(object sender, RecordChangedEventArgs<Groups> e)
        //{
        //    await _context.Clients.All.ReceiveNotification($"Group Update");
        //    return;
        //}

        //protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        //{
        //    //using var timer = new PeriodicTimer(Period);

        //    //while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        //    //{
        //    //    var datetime = DateTime.Now;
        //    //    _logger.LogInformation("Executing {Service} {Time}", nameof(ServerTimeNotifier), datetime);

        //    //    await _context.Clients.All.ReceiveNotification($"Server time = {datetime}");
        //    //}
        //}

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Polling Service Started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // 1. Check for new Conversations
                    await ProcessNewConversations(stoppingToken);

                    // 2. Check for new Meta Messages
                    await ProcessNewMetaMessages(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in Polling Service loop.");
                }

                // Wait before checking again (throttle)
                await Task.Delay(PollingIntervalMs, stoppingToken);
            }
        }

        private async Task ProcessNewConversations(CancellationToken token)
        {
            // We fetch TOP 50 to process in batches, preventing memory overload if there's a backlog
            string selectSql = "SELECT TOP 50 ConversationID FROM Conversations WITH (NOLOCK) WHERE IsProcessed = 0 OR IsProcessed IS NULL";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync(token);

                using (SqlCommand cmd = new SqlCommand(selectSql, conn))
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync(token))
                {
                    while (await reader.ReadAsync(token))
                    {
                        string convId = reader["ConversationID"].ToString();

                        // Send Notification
                        await _context.Clients.All.ReceiveNotification($"ConversationID: " + convId);

                        // Mark as Synced immediately so we don't pick it up again
                        // We spin up a separate task for the update so we don't block the reader loop
                        _ = MarkAsSyncedAsync("Conversations", "ConversationID", convId);
                    }
                }
            }
        }

        private async Task ProcessNewMetaMessages(CancellationToken token)
        {
            string selectSql = "SELECT TOP 1 WhatsAppID, Conversation, PcDone, ToNumber FROM WhatsAppMsges_Meta WITH (NOLOCK) WHERE IsProcessed = 0 OR IsProcessed IS NULL";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync(token);

                using (SqlCommand cmd = new SqlCommand(selectSql, conn))
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync(token))
                {
                    while (await reader.ReadAsync(token))
                    {
                        string whatsAppID = reader["WhatsAppID"].ToString();
                        string pc = reader["PcDone"]?.ToString();
                        string toNumber = reader["ToNumber"]?.ToString();
                        string conversation = reader["Conversation"]?.ToString();

                        // Logic matched from your original 'Changed' event
                        if (pc == "1")
                        {
                            await _context.Clients.All.ReceiveNotification($"OutGoing: " + toNumber);
                        }
                        else
                        {
                            await _context.Clients.All.ReceiveNotification($"WhatsAppMsges Update ConversationID: " + conversation);
                        }

                        // Mark as Synced
                        _ = MarkAsSyncedAsync("WhatsAppMsges_Meta", "WhatsAppID", whatsAppID);
                    }
                }
            }
        }

        private async Task MarkAsSyncedAsync(string tableName, string pkColumn, string pkValue)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    string updateSql = $"UPDATE {tableName} SET IsProcessed = 1 WHERE {pkColumn} = @ID";

                    using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ID", pkValue);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to mark {tableName} ID {pkValue} as synced.");
            }
        }
    }
}
