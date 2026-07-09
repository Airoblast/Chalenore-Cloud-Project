using Google.Apis.PeopleService.v1.Data;
using MySqlX.XDevAPI;
using Newtonsoft.Json;
using Org.BouncyCastle.Tls;
using RestSharp;
using SMSWizardServiceCloud.Classes;
using SMSWizardServiceCloud.Classes.Amplifin;
using SMSWizardServiceCloud.Classes.ApplicationManagement;
using SMSWizardServiceCloud.Classes.BankStatementOCR;
using SMSWizardServiceCloud.Classes.Batches;
using SMSWizardServiceCloud.Classes.ChatBot;
using SMSWizardServiceCloud.Classes.FileProcessing;
using SMSWizardServiceCloud.Classes.GetDailyFiles;
using SMSWizardServiceCloud.Classes.Groups;
using SMSWizardServiceCloud.Classes.IdDocument;
using SMSWizardServiceCloud.Classes.MetaChatbot;
using SMSWizardServiceCloud.Classes.OutGoing;
using SMSWizardServiceCloud.Classes.Payslip_OCR;
using SMSWizardServiceCloud.Classes.PBX;
using SMSWizardServiceCloud.Classes.Reports;
using SMSWizardServiceCloud.Classes.StatementProcess;
using SMSWizardServiceCloud.Classes.Teds;
using SMSWizardServiceCloud.Classes.Web_Dealers;
using SMSWizardServiceCloud.dto;
using SMSWizardServiceCloud.Models;
using SMSWizardServiceNew.Classes;
using SMSWizardServiceNew.Classes.ChatBot;
using Syncfusion.Licensing;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Interop;
using ZMD_Service;
using static Google.Apis.Requests.BatchRequest;
using static SMSWizardServiceCloud.dto.amplifin_DTO;

namespace SMSWizardServiceNew
{
    public partial class Service1 : ServiceBase
    {

        private static System.Timers.Timer timeC;
        private static System.Timers.Timer timeSMS;
        private static System.Timers.Timer timeChatbotCS;
        private static System.Timers.Timer timeOutGoing;

        private static System.Timers.Timer timeBulkandStatements;
        private static System.Timers.Timer timeChatBot;
        private static System.Timers.Timer tmStatements;
        private static System.Timers.Timer tmSystemCheck;

        private static System.Timers.Timer tmAutoMail;
        private static System.Timers.Timer tmUpdateSMSLogs;

        private static System.Threading.Timer CheckandSendMetaTemplateMessages;
        private static System.Threading.Timer CheckandSendMetaMessages;
        private static System.Threading.Timer ReportData;
        private static System.Threading.Timer MetaTemplateToSMS;
        private static System.Threading.Timer getPBXData;
        private static System.Threading.Timer BankStatementOCR;

        private static System.Threading.Timer SendBatch;
        private RestClient clientHero;

        LoginResponceModel loginResponceModel = new LoginResponceModel();
        private static System.Threading.Timer DailyReportsFiles;
        private static System.Threading.Timer AmplifinReportds;
        private static System.Threading.Timer AmplifinUpdate;
        private static System.Threading.Timer ApplicationManagement;
        private static System.Threading.Timer ClientUpdate;
        private static System.Threading.Timer ProcessApplications;
        private static System.Threading.Timer ProcessUnprocessedWixSubmissions;
        //private static System.Timers.Timer timeBDay;
        //private static System.Timers.Timer timePSend;
        //private static System.Timers.Timer timerUData;

        public Service1()
        {
            InitializeComponent();
        }

        static void Main(string[] args)
        {
            Service1 serviceToRun = new Service1();


            if (Environment.UserInteractive)
            {
                serviceToRun.OnStart(null);
                Console.WriteLine("Press any key to stop the service");
                Console.Read();
                serviceToRun.OnStop();


            }
            else
            {
                ServiceBase.Run(serviceToRun);

            }

        }

        protected async override void OnStart(string[] args)
        {
            string HeroHubConnectionString = "";
            try
            {
                string exeDirectory = AppContext.BaseDirectory;
                string fileName = "Connection.dll";
                string fullPath = Path.Combine(exeDirectory, fileName);

                // 1. Read all lines into a string array
                string[] allLines = File.ReadAllLines(fullPath);

                // 2. Check if the file actually has at least 2 lines to avoid crashing
                if (allLines.Length >= 2)
                {
                    // 3. Get the second line (Index 1)
                    string row2 = allLines[1];

                    HeroHubConnectionString = row2;
                    Console.WriteLine($"Row 2 content: {row2}");
                }
                else
                {
                    Console.WriteLine("The file does not have a second row.");
                }
            }
            catch (IOException e)
            {
                Console.WriteLine("The file could not be read:");
                Console.WriteLine(e.Message);
            }
            RestClientOptions optionsHero = new RestClientOptions(HeroHubConnectionString);
            clientHero = new RestClient(optionsHero);
            clientHero.AddDefaultHeader("accept", "application/json");
            System.Net.ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            SyncfusionLicenseProvider.RegisterLicense("MzkyNjg1OEAzMjM5MmUzMDJlMzAzYjMyMzkzYkRLOGxObThVRFJ6L3RCOWY4ejRHY3o3R2ZLbDM1ME8ySGQ0SFZLdlVVL0k9");
            LoadSettings();
           
            ActivateTimers();

            ActivateNewTimers();

            //cls_IDDocument _processIDs = new cls_IDDocument();
            //await _processIDs.ProcessIDsAsync();

            //BankStatementOCR = new System.Threading.Timer(BankStatementOCR_Callback, null, 5000, Timeout.Infinite);
            // cls_ProcessStatementFile cls_ProcessStatements = new cls_ProcessStatementFile();
            // await cls_ProcessStatements.GetExclusions("B000075");
            // await EncriptUsers();
            //clsPBX clsPBX = new clsPBX();
            //await clsPBX.Start();

            //  StoreConsultance _store = new StoreConsultance();
            //  await _store.Start();

            //clsPBX clsPBX = new clsPBX();
            //await clsPBX.Start();

            //cls_Daily_Communication cls_Daily_Communication = new cls_Daily_Communication();
            //await cls_Daily_Communication.Start();

            // cls_Daily_Communication _clsDC = new cls_Daily_Communication();
            //   await _clsDC.StartCall();
            // cls_SendBatches _SendBatches = new cls_SendBatches();
            //   await _SendBatches.Start();

            // cls_ProcessStatementFile _ProcessStatementFile = new cls_ProcessStatementFile();
            // await _ProcessStatementFile.Start();

            // clsLoadMessages _LoadMsges = new clsLoadMessages();
            // await _LoadMsges.Start();
            //clsGroups _clsGroup = new clsGroups();
            //await _clsGroup.start();


            // cls_UpdateSMSLog cls_UpdateSMSLog = new cls_UpdateSMSLog();
            //  await cls_UpdateSMSLog.Start();

        }

        private async Task EncriptUsers()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        TOP (200) ID, PName, PWord
FROM            PWords";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            cls_Global _gl = new cls_Global();
            
            foreach (DataRow dr in dt.Rows) 
            {

                _db.Runq("UPDATE       PWords  SET                PWord = '"+ _gl.CalculateMD5Hash(dr[2].ToString()) + "' WHERE        (ID = '"+ dr[0].ToString() + "')");


            }
        }
        private void ActivateNewTimers()
        {
            DateTime now = DateTime.Now;
            DateTime scheduledTime = new DateTime(now.Year, now.Month, now.Day, 08, 01, 0);

            // If it's already past 8 AM today, set it for 8 AM tomorrow
            if (now > scheduledTime)
            {
                scheduledTime = scheduledTime.AddDays(1);
            }

            int delayUntilEightAM = (int)(scheduledTime - now).TotalMilliseconds;
            ApplicationManagement = new System.Threading.Timer(
       ApplicationManagement_Callback,
       null,
       delayUntilEightAM,
       Timeout.Infinite
            );
        }


        private void ActivateTimers()
        {
           
            timeC = new System.Timers.Timer(2000);
            timeC.Elapsed += timeC_Tick;
            ////clsGlobals.CheckandSendActive = false;
            timeC.Enabled = true;

            timeSMS = new System.Timers.Timer(2000);
            timeSMS.Elapsed += timeSMS_Tick;
            timeSMS.Enabled = true;

            //timeChatbotCS = new System.Timers.Timer(2000);
            //timeChatbotCS.Elapsed += timeChatbotCS_Tick;
            //timeChatbotCS.Enabled = true;

            //timeOutGoing = new System.Timers.Timer(59000 * 5);
            //timeOutGoing.Elapsed += timeOutGoing_Tick;
            //timeOutGoing.Enabled = true;

            //timeBulkandStatements = new System.Timers.Timer(59000 * 5);
            //timeBulkandStatements.Elapsed += timeBulkandStatements_Tick;
            //timeBulkandStatements.Enabled = true;

            timeChatBot = new System.Timers.Timer(2000);
            timeChatBot.Elapsed += timeChatBot_Tick;
            timeChatBot.Enabled = true;

            tmStatements = new System.Timers.Timer(59000 * 5);
            tmStatements.Elapsed += tmStatements_Tick;
            clsGlobals.StatementsActive = false;
            tmStatements.Enabled = true;

            tmAutoMail = new System.Timers.Timer(2000);
            tmAutoMail.Elapsed += tmAutoMail_Tick;
            clsGlobals.StatementsActive = false;
            tmAutoMail.Enabled = true;

            tmUpdateSMSLogs = new System.Timers.Timer(59000 * 5);
            tmUpdateSMSLogs.Elapsed += tmUpdateSMSLogs_Tick;
            clsGlobals.UpdateSMSLogActive = false;
            tmUpdateSMSLogs.Enabled = true;

            tmSystemCheck = new System.Timers.Timer(59000 * 60);
            tmSystemCheck.Elapsed += tmSystemCheckLogs_Tick;
            tmSystemCheck.Enabled = true;

            //////timerUData = new System.Timers.Timer(55000);
            //////timerUData.Elapsed += timerUData_Tick;
            ////////timeC.AutoReset = true;
            //////timerUData.Enabled = true;
            ///
           CheckandSendMetaTemplateMessages = new System.Threading.Timer(CheckandSendMetaTemplateMessages_Callback, null, 50000, Timeout.Infinite);
            CheckandSendMetaMessages = new System.Threading.Timer(CheckandSendMetaMessages_Callback, null, 2000, Timeout.Infinite);
            ReportData = new System.Threading.Timer(ReportData_Callback, null, 30000, Timeout.Infinite);
            MetaTemplateToSMS = new System.Threading.Timer(MetaTemplateToSMS_Callback, null, 50000, Timeout.Infinite);
            getPBXData = new System.Threading.Timer(getPBXData_Callback, null, 50000, Timeout.Infinite);
            SendBatch = new System.Threading.Timer(SendBatch_Callback, null, 50000, Timeout.Infinite);
            DailyReportsFiles = new System.Threading.Timer(DailyReportsFiles_Callback, null, 30000, Timeout.Infinite);



            AmplifinReportds = new System.Threading.Timer(AmplifinReportds_Callback, null, 59000, Timeout.Infinite);
            AmplifinUpdate = new System.Threading.Timer(AmplifinUpdate_Callback, null, 3000, Timeout.Infinite);
            ClientUpdate = new System.Threading.Timer(ClientUpdateUpdate_Callback, null, 3000, Timeout.Infinite);

            BankStatementOCR = new System.Threading.Timer(BankStatementOCR_Callback, null, 5000, Timeout.Infinite);
            ProcessApplications = new System.Threading.Timer(ProcessApplications_Callback, null, 10000, Timeout.Infinite);
            ProcessUnprocessedWixSubmissions = new System.Threading.Timer(ProcessUnprocessedWixSubmissions_Callback, null, 15000, Timeout.Infinite);
           
        }

        public void LoadSettings()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        APIID, APIPass, APIAddress, BDays, ImportFile, ImportBat, ImportTime, NoofMSG, WhatsApp, WhatsAppToken FROM            System";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            clsGlobals.APIID = dt.Rows[0][0].ToString();
            clsGlobals.APIPass = dt.Rows[0][1].ToString();
            clsGlobals.APIAddress = dt.Rows[0][2].ToString();
            clsGlobals.BDays = dt.Rows[0][3].ToString();
            clsGlobals.ImportFile = dt.Rows[0][4].ToString();
            clsGlobals.ImportBat = dt.Rows[0][5].ToString();
            clsGlobals.ImportTime = dt.Rows[0][6].ToString();
            clsGlobals.NoofMSG = Convert.ToInt16(dt.Rows[0][7].ToString());
            clsGlobals.WhatsApp = dt.Rows[0][8].ToString();
            clsGlobals.ChannelToken = dt.Rows[0][9].ToString();

        }

        private void ApplicationManagementScheduleNextRun()
        {
            DateTime now = DateTime.Now;
            // Target is today at 8:00 AM
            DateTime scheduledTime = new DateTime(now.Year, now.Month, now.Day, 08, 01, 0);

            // If it's already past 8:00 AM, schedule for tomorrow
            if (now > scheduledTime)
            {
                scheduledTime = scheduledTime.AddDays(1);
            }

            double tickTime = (scheduledTime - now).TotalMilliseconds;

            // Change the timer to fire once at the exact target time
            ApplicationManagement.Change((long)tickTime, Timeout.Infinite);
        }

        private async void ApplicationManagement_Callback(Object state)
        {
            try
            {
                //await MyJobMethodAsync();
                cls_ApplicationManagement _Weekly = new cls_ApplicationManagement();
               await _Weekly.Start71421();
                Console.WriteLine("Application Management Task Running at: " + DateTime.Now.ToString());


            }
            catch (Exception ex)
            {
                // Log error
            }
            finally
            {
                // Always reschedule the next day's run
                ApplicationManagementScheduleNextRun();
            }
        }

        private async void CheckandSendMetaTemplateMessages_Callback(Object state)
        {
            // Console.WriteLine(DateTime.Now.ToString());
            try
            {
               
                cls_CheckSendTemplateMessages _EntityStaticData = new cls_CheckSendTemplateMessages();
                await _EntityStaticData.Start();
            }
            catch
            {

            }
            CheckandSendMetaTemplateMessages.Change(9000, Timeout.Infinite);
        }

        private async void CheckandSendMetaMessages_Callback(Object state)
        {
            // Console.WriteLine(DateTime.Now.ToString());
            try
            {

                cls_ChatbotCheckAndSend_Meta _clsMessanger = new cls_ChatbotCheckAndSend_Meta();
                await _clsMessanger.CheckandSend();
            }
            catch
            {

            }
            CheckandSendMetaMessages.Change(2000, Timeout.Infinite);
        }
        private async void ReportData_Callback(Object state)
        {
            // Console.WriteLine(DateTime.Now.ToString());
            try
            {
                if (DateTime.Now.ToString("HH:mm") == "02:30")
                {
                    cls_SourceCodeAnalisys _clsMessanger = new cls_SourceCodeAnalisys();
                    await _clsMessanger.Start();
                }
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("SourceCodeAnalisys Error: " + ex.Message);
            }

            try
            {
                if (DateTime.Now.ToString("HH:mm") == "05:50")
                {
                    cls_Daily_Communication _clsDC = new cls_Daily_Communication();
                    await _clsDC.Start();
                }
            }
            catch(Exception ex) {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("Daily Communication Error: " + ex.Message);
            }

            try
            {

                cls_processApplicationUpdateFiles _clsDC = new cls_processApplicationUpdateFiles();
                    await _clsDC.Start();
                
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("Daily Communication Error: " + ex.Message);
            }

			

			Int32 run = 59000;
            ReportData.Change(run, Timeout.Infinite);
        }

        private async void MetaTemplateToSMS_Callback(Object state)
        {
            // Console.WriteLine(DateTime.Now.ToString());
            try
            {
                cls_MetaTemplatetoSMS _cls_MetaTemplatetoSMS = new cls_MetaTemplatetoSMS();
                await _cls_MetaTemplatetoSMS.Start();

            }
            catch { }

           
            Int32 run = 59000;
            MetaTemplateToSMS.Change(run, Timeout.Infinite);
        }


        private async void SendBatch_Callback(Object state)
        {
            // Console.WriteLine(DateTime.Now.ToString());
            try
            {

                
                    cls_SendBatches _SendBatches = new cls_SendBatches();
                    await _SendBatches.Start();
              

            }
            catch (Exception ex)
            {
                clsDatabase clsDatabase = new clsDatabase();
                clsDatabase.WriteToEventLog(ex.Message);

            }
            try
            {

                cls_ProcessStatements _cls_ProcessStatements = new cls_ProcessStatements();
                await _cls_ProcessStatements.Start();
            }
            catch (Exception ex)
            {
                clsDatabase clsDatabase = new clsDatabase();
                clsDatabase.WriteToEventLog(ex.Message);
            }


            Int32 run = 59000;
            SendBatch.Change(run, Timeout.Infinite);
        }

        private async void DailyReportsFiles_Callback(Object state)
        {
            
            try
            {
                cls_DailyFiles _DailyFiles = new cls_DailyFiles();
                await _DailyFiles.Start();

            }
            catch (Exception ex)
            {
                
            }


            Int32 run = 30000;
            DailyReportsFiles.Change(run, Timeout.Infinite);
        }

        private async void getPBXData_Callback(Object state)
        {
            // Console.WriteLine(DateTime.Now.ToString());
            try
            {
                
                if (DateTime.Now.ToString("HH:mm") == "02:15")
                {
                    clsPBX clsPBX = new clsPBX();
                    await clsPBX.Start();
                }

               
            }
            catch (Exception ex)
            {
                clsDatabase clsDatabase = new clsDatabase();
                clsDatabase.WriteToEventLog(ex.Message);

            }


            Int32 run = 59000;
            getPBXData.Change(run, Timeout.Infinite);
        }

        private async void BankStatementOCR_Callback(Object state)
        {
            // Console.WriteLine(DateTime.Now.ToString());
            try
            {
                cls_BankStatementOCR _BankStatementOCR = new cls_BankStatementOCR();
               await _BankStatementOCR.ProcessBankStatementsAsync();

               

               

            }
            catch (Exception ex)
            {
               

            }
            try
            {
  cls_PayslipOCR _payslips = new cls_PayslipOCR();
                await _payslips.ProcessPaysliptsAsync();
            }
            catch (Exception ex)
            {


            }

            try
            {
                cls_IDDocument _processIDs = new cls_IDDocument();
               await _processIDs.ProcessIDsAsync();
            }
            catch (Exception ex)
            {


            }
            Int32 run = 59000;
            BankStatementOCR.Change(run, Timeout.Infinite);
        }

        

        private async void AmplifinReportds_Callback(Object state)
        {

            try
            {
                if (DateTime.Now.ToString("HH:mm") == "07:45")
                {
                    // Make sure to add the using statement for the new class namespace if needed
                    cls_DailyAmplifinReport _report = new cls_DailyAmplifinReport();
                    await _report.ProcessReport();
                    //await _report.ProcessReportTracking();
                }
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("Daily Amplifin Report Error: " + ex.Message);
            }
            Int32 run1 = 59000;
            AmplifinReportds.Change(run1, Timeout.Infinite);
        }

        private async void AmplifinUpdate_Callback(Object state)
        {
            try
            {
                if (loginResponceModel == null)
                {
                    AccountsLogin _account = new AccountsLogin();
                    _account.Email = "carel@evolve-ss.co.za";
                    _account.Password = "cmtmCC#0321";
                    loginResponceModel = await LoginJwt(_account);
                    clientHero.AddDefaultHeader("Authorization", "Bearer " + loginResponceModel.Token);
                }

                var request = new RestRequest("Amplifin/PollReplies", Method.Post);
                var response = await clientHero.ExecuteAsync(request);

                if (response.IsSuccessful && !string.IsNullOrEmpty(response.Content))
                {
                    var result = JsonConvert.DeserializeObject<ServiceResponse<List<GetNextReply>>>(response.Content);
                    if (result != null && result.Data != null && result.Data.Count > 0)
                    {
                        var reply = result.Data[0];
                        if (reply.reply_cd == "3025")
                        {
                            Int32 run1 = 59000 * 5;
                            AmplifinUpdate.Change(run1, Timeout.Infinite);
                            return;
                        }

                        clsDatabase _db = new clsDatabase();
                        using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                        {
                            await connection.OpenAsync();

                            foreach (var item in result.Data)
                            {
                                if (string.IsNullOrEmpty(item.record_id)) continue;

                                string authStatus = null;
                                string mandateStatus = null;

                                switch (item.response_type)
                                {
                                    case "555":
                                        if (item.response_cd == "207") authStatus = "Authenticated";
                                        break;
                                    case "103":
                                        if (item.response_cd == "207") mandateStatus = "CANCELLED";
                                        break;
                                    case "403":
                                        if (item.response_cd == "207") mandateStatus = "ACTIVE";
                                        break;
                                    case "549":
                                        mandateStatus = "SUSPENDED";
                                        break;
                                }

                                if (authStatus != null)
                                {
                                    string sql = "UPDATE Amplifin_Mandates SET AuthenticationStatus = @Status, LastUpdated = GETDATE() WHERE RecordID = @RecID";
                                    using (SqlCommand cmd = new SqlCommand(sql, connection))
                                    {
                                        cmd.Parameters.AddWithValue("@Status", authStatus);
                                        cmd.Parameters.AddWithValue("@RecID", item.record_id);
                                        await cmd.ExecuteNonQueryAsync();
                                    }

                                    if (authStatus == "Authenticated")
                                    {
                                        long? appId = null;
                                        string createdUserId = null;
                                        string selectMandate = "SELECT ApplicationID, CreatedUserID FROM Amplifin_Mandates WHERE RecordID = @RecordID";
                                        using (SqlCommand cmd = new SqlCommand(selectMandate, connection))
                                        {
                                            cmd.Parameters.AddWithValue("@RecordID", item.record_id);
                                            using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                                            {
                                                if (await reader.ReadAsync())
                                                {
                                                    appId = Convert.IsDBNull(reader["ApplicationID"]) ? (long?)null : Convert.ToInt64(reader["ApplicationID"]);
                                                    createdUserId = reader["CreatedUserID"] as string;
                                                }
                                            }
                                        }

                                        if (appId.HasValue)
                                        {
                                            decimal? amount = null;
                                            int? term = null;
                                            decimal? installment = null;

                                            string selectApp = "SELECT FinalLoanAmount, FinalTerm, FinalInstallment, AgreedLoanAmount, AgreedTerm, AgreedInstallment FROM ApplicationData WHERE ApplicationID = @AppID";
                                            using (SqlCommand cmd = new SqlCommand(selectApp, connection))
                                            {
                                                cmd.Parameters.AddWithValue("@AppID", appId.Value);
                                                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                                                {
                                                    if (await reader.ReadAsync())
                                                    {
                                                        amount = Convert.IsDBNull(reader["FinalLoanAmount"]) ? (Convert.IsDBNull(reader["AgreedLoanAmount"]) ? (decimal?)null : Convert.ToDecimal(reader["AgreedLoanAmount"])) : Convert.ToDecimal(reader["FinalLoanAmount"]);
                                                        term = Convert.IsDBNull(reader["FinalTerm"]) ? (Convert.IsDBNull(reader["AgreedTerm"]) ? (int?)null : Convert.ToInt32(reader["AgreedTerm"])) : Convert.ToInt32(reader["FinalTerm"]);
                                                        installment = Convert.IsDBNull(reader["FinalInstallment"]) ? (Convert.IsDBNull(reader["AgreedInstallment"]) ? (decimal?)null : Convert.ToDecimal(reader["AgreedInstallment"])) : Convert.ToDecimal(reader["FinalInstallment"]);
                                                    }
                                                }
                                            }

                                            string insertAudit = @"
                                                INSERT INTO [dbo].[LoanAgreementAudit] 
                                                ([ApplicationID], [Amount], [Term], [Installment], [UpdateType], [UpdateDateTime], [UserID], [ClientGuid])
                                                VALUES 
                                                (@ApplicationId, @Amount, @Term, @Installment, 'Debicheck mandate', GETDATE(), @UserID, NULL)";
                                            using (SqlCommand cmd = new SqlCommand(insertAudit, connection))
                                            {
                                                cmd.Parameters.AddWithValue("@ApplicationId", (int)appId.Value);
                                                cmd.Parameters.AddWithValue("@Amount", (object)amount ?? DBNull.Value);
                                                cmd.Parameters.AddWithValue("@Term", (object)term ?? DBNull.Value);
                                                cmd.Parameters.AddWithValue("@Installment", installment ?? 0m);
                                                cmd.Parameters.AddWithValue("@UserID", createdUserId ?? "System");
                                                await cmd.ExecuteNonQueryAsync();
                                            }
                                        }
                                    }
                                }

                                if (mandateStatus != null)
                                {
                                    string sql = "UPDATE Amplifin_Mandates SET Status = @Status, LastUpdated = GETDATE() WHERE RecordID = @RecID";
                                    using (SqlCommand cmd = new SqlCommand(sql, connection))
                                    {
                                        cmd.Parameters.AddWithValue("@Status", mandateStatus);
                                        cmd.Parameters.AddWithValue("@RecID", item.record_id);
                                        await cmd.ExecuteNonQueryAsync();
                                    }
                                }

                                if (item.inst_num != null)
                                {
                                    string loanRefNo = null;
                                    string selectMandate = "SELECT LoanRefNo FROM Amplifin_Mandates WHERE RecordID = @RecordID";
                                    using (SqlCommand cmd = new SqlCommand(selectMandate, connection))
                                    {
                                        cmd.Parameters.AddWithValue("@RecordID", item.record_id);
                                        loanRefNo = await cmd.ExecuteScalarAsync() as string;
                                    }

                                    if (loanRefNo != null && loanRefNo.EndsWith("B"))
                                    {
                                        string instStatus = null;
                                        DateTime? actionDate = null;
                                        string selectInst = "SELECT Status, ActionDate FROM Amplifin_Instalments WHERE RecordID = @RecordID AND InstalmentNumber = @InstNum";
                                        using (SqlCommand cmd = new SqlCommand(selectInst, connection))
                                        {
                                            cmd.Parameters.AddWithValue("@RecordID", item.record_id);
                                            cmd.Parameters.AddWithValue("@InstNum", Convert.ToInt32(item.inst_num));
                                            using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                                            {
                                                if (await reader.ReadAsync())
                                                {
                                                    instStatus = reader["Status"] as string;
                                                    actionDate = reader["ActionDate"] as DateTime?;
                                                }
                                            }
                                        }

                                        if (actionDate.HasValue && actionDate.Value.Month == 12 &&
                                            (instStatus == "INCOMPLETE" || instStatus == "DISPUTED"))
                                        {
                                            string authNo = loanRefNo.Substring(0, loanRefNo.Length - 1);
                                            string authNoA = authNo + "A";

                                            string selectMandateA = "SELECT RecordID FROM Amplifin_Mandates WHERE LoanRefNo = @AuthNoA AND Status <> 'CANCELLED'";
                                            string recordIdA = null;
                                            using (SqlCommand cmd = new SqlCommand(selectMandateA, connection))
                                            {
                                                cmd.Parameters.AddWithValue("@AuthNoA", authNoA);
                                                recordIdA = await cmd.ExecuteScalarAsync() as string;
                                            }

                                            if (recordIdA != null)
                                            {
                                                int? instNumA = null;
                                                DateTime? originalActionDateA = null;
                                                string selectSuspended = "SELECT InstalmentNumber, ActionDate FROM Amplifin_Instalments WHERE RecordID = @RecordID AND MONTH(ActionDate) = 12 AND Status = 'SUSPENDED'";
                                                using (SqlCommand cmd = new SqlCommand(selectSuspended, connection))
                                                {
                                                    cmd.Parameters.AddWithValue("@RecordID", recordIdA);
                                                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                                                    {
                                                        if (await reader.ReadAsync())
                                                        {
                                                            instNumA = Convert.ToInt32(reader["InstalmentNumber"]);
                                                            originalActionDateA = reader["ActionDate"] as DateTime?;
                                                        }
                                                    }
                                                }

                                                if (instNumA.HasValue)
                                                {
                                                    DateTime newActionDate = DateTime.Today.AddDays(2);
                                                    if (originalActionDateA.HasValue && originalActionDateA.Value > DateTime.Today)
                                                    {
                                                        newActionDate = originalActionDateA.Value;
                                                    }
                                                    string newActionDtStr = newActionDate.ToString("yyyyMMdd");

                                                    string reactivateSql = "UPDATE Amplifin_Instalments SET Status = 'ACTIVE', ActionDate = @NewDate, LastUpdated = GETDATE() WHERE RecordID = @RecordID AND InstalmentNumber = @InstNum";
                                                    using (SqlCommand cmd = new SqlCommand(reactivateSql, connection))
                                                    {
                                                        cmd.Parameters.AddWithValue("@NewDate", newActionDate);
                                                        cmd.Parameters.AddWithValue("@RecordID", recordIdA);
                                                        cmd.Parameters.AddWithValue("@InstNum", instNumA.Value);
                                                        await cmd.ExecuteNonQueryAsync();
                                                    }

                                                    var reactivateRequest = new RestRequest($"Amplifin/ReactivateInstalment/{recordIdA}/{instNumA.Value}", Method.Post);
                                                    reactivateRequest.AddQueryParameter("newActionDt", newActionDtStr);
                                                    await clientHero.ExecuteAsync(reactivateRequest);
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("AmplifinUpdate_Callback Exception: " + ex.Message);
            }

            Int32 run = 1000;
            AmplifinUpdate.Change(run, Timeout.Infinite);
        }

        private async void ProcessApplications_Callback(Object state)
        {
            try
            {
                if (loginResponceModel == null || string.IsNullOrEmpty(loginResponceModel.Token))
                {
                    AccountsLogin _account = new AccountsLogin();
                    _account.Email = "carel@evolve-ss.co.za";
                    _account.Password = "cmtmCC#0321";
                    loginResponceModel = await LoginJwt(_account);
                    if (loginResponceModel != null)
                    {
                        clientHero.AddDefaultHeader("Authorization", "Bearer " + loginResponceModel.Token);
                    }
                }

                if (loginResponceModel != null)
                {
                    var request = new RestRequest("ProcessAllInProgressApplications", Method.Post);
                    await clientHero.ExecuteAsync(request);
                    Console.WriteLine("ProcessApplications Task Running at: " + DateTime.Now.ToString());
                }
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("ProcessApplications Error: " + ex.Message);
            }
            finally
            {
                ProcessApplications.Change(5 * 60 * 1000, Timeout.Infinite);
            }
        }

        private async void ProcessUnprocessedWixSubmissions_Callback(Object state)
        {
            try
            {
                if (loginResponceModel == null || string.IsNullOrEmpty(loginResponceModel.Token))
                {
                    AccountsLogin _account = new AccountsLogin();
                    _account.Email = "carel@evolve-ss.co.za";
                    _account.Password = "cmtmCC#0321";
                    loginResponceModel = await LoginJwt(_account);
                    if (loginResponceModel != null)
                    {
                        clientHero.AddDefaultHeader("Authorization", "Bearer " + loginResponceModel.Token);
                    }
                }

                if (loginResponceModel != null)
                {
                    var request = new RestRequest("ProcessUnprocessedWixSubmissions", Method.Post);
                    await clientHero.ExecuteAsync(request);
                    Console.WriteLine("ProcessUnprocessedWixSubmissions Task Running at: " + DateTime.Now.ToString());
                }
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("ProcessUnprocessedWixSubmissions Error: " + ex.Message);
            }
            finally
            {
                ProcessUnprocessedWixSubmissions.Change(5 * 60 * 1000, Timeout.Infinite);
            }
        }

        protected override void OnStop()
        { 
        }

        private async static void tmSystemCheckLogs_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                clsSystemCheck _clsSystemCheck = new clsSystemCheck();
                await _clsSystemCheck.Start();
            }
            catch
            {

            }
        }
        private async static void timeC_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                Random rnd = new Random();
                
                timeC.Enabled = false;
                timeC.Interval = 8000;
                clsMessanger _clsMessanger = new clsMessanger();
                await _clsMessanger.CheckandSend();
                timeC.Enabled = true;
            }
            catch(Exception ex)
            {
                timeC.Enabled = true;
            }

        }

        private async static void timeChatbotCS_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                //timeChatbotCS.Enabled = false;
                Console.WriteLine(DateTime.Now.ToString());
                cls_ChatbotCheckAndSend_Meta _clsMessanger = new cls_ChatbotCheckAndSend_Meta();
                await _clsMessanger.CheckandSend();
           
            }
            catch
            {
                //timeChatbotCS.Enabled = true;
            }
            CheckandSendMetaTemplateMessages.Change(19000, Timeout.Infinite);
        }

        private async static void timeOutGoing_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                timeOutGoing.Enabled = false;

                clsCheckandSendOutgoing _clsMessanger = new clsCheckandSendOutgoing();
                await _clsMessanger.CheckandSend();
               
            }
            catch
            {

            }
            timeOutGoing.Enabled = true;
        }

        private async static void timeBulkandStatements_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                timeBulkandStatements.Enabled = false;

                cls_BulkandStatements _clsMessanger = new cls_BulkandStatements();
                await _clsMessanger.CheckandSend();
            }
            catch
            {

            }

            timeBulkandStatements.Enabled = true;
        }

        private async static void timeSMS_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                clsSendSMS _clsMessanger = new clsSendSMS();
                await _clsMessanger.CheckandSend(true);
            }
            catch
            {

            }


        }

        private async static void timeChatBot_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                
                timeChatBot.Enabled = false;
                clsDatabase _db = new clsDatabase();
              //  _db.WriteToEventLog("Chatbot Running :" + DateTime.Now.ToString());
                clsChatBot _clsMessanger = new clsChatBot();
                await _clsMessanger.Start();
                cls_MetaChatBot _clsMetaChatBot = new cls_MetaChatBot();
                await _clsMetaChatBot.Start();

            }
            catch(Exception ex)
            {

                timeChatBot.Enabled = true;
            }

            timeChatBot.Enabled = true;
        }

        private async static void tmStatements_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                tmStatements.Enabled = false;

                clsStatements _clsStatements = new clsStatements();
                await _clsStatements.Start();
            }
            catch
            {

            }

            tmStatements.Enabled = true;
        }


        private async static void tmAutoMail_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                tmAutoMail.Enabled = false;

                cls_AutoMail _clsStatements = new cls_AutoMail();
                await _clsStatements.Start();
            }
            catch
            {

            }

            tmAutoMail.Enabled = true;
        }

        private async static void tmUpdateSMSLogs_Tick(Object source, ElapsedEventArgs e)
        {
            try
            {
                tmUpdateSMSLogs.Enabled = false;

                cls_UpdateSMSLog _clsStatements = new cls_UpdateSMSLog();
                await _clsStatements.Start();
            }
            catch(Exception ex)
            {

            }

            tmUpdateSMSLogs.Enabled = true;
        }

        //private async static void timerUData_Tick(Object source, ElapsedEventArgs e)
        //{
        //    timerUData.Enabled = false;
        //    clsUpdateData _clsUpdateData = new clsUpdateData();
        //    await _clsUpdateData.UpdateDataStart();
        //    timerUData.Enabled = true;
        //}

        private async static void ClientUpdateUpdate_Callback(Object state)
        {
            //cls_FurnitureVibe _FV = new cls_FurnitureVibe();
            //await _FV.Start();
            cls_TedsApplications _Teds = new cls_TedsApplications();
            await _Teds.Start();
            cls_FVApplications _FV = new cls_FVApplications();
            await _FV.Start();
            ClientUpdate.Change(59000, Timeout.Infinite);
        }

        private async Task<LoginResponceModel> LoginJwt(AccountsLogin _account)
        {
            // NOTE: This class (AccountsLogin) and its methods (CalculateMD5Hash) are missing in the provided context,
            // but the API call structure is maintained for your backend.
            clsDatabase _db = new clsDatabase();
            _account.Password = _db.CalculateMD5Hash(_account.Password);

            var request = new RestRequest("LoginJwt", Method.Post);
            request.AddHeader("accept", "application/json");
            request.AddJsonBody(_account);
            try
            {
                var response = await clientHero.ExecuteAsync(request);
                if (response.IsSuccessful)
                {
                    var MyData = JsonConvert.DeserializeObject<LoginResponceModel>(response.Content);
                    return MyData;
                }
                else
                {
                    // Set the error message for display
                    var content = response.Content;
                    //errorMessage = "Login failed. Invalid username or password.";
                    Console.WriteLine($"API Error: {response.StatusCode} - {response.ErrorMessage}");
                    return null;
                }
            }
            catch (Exception ex)
            {
               // errorMessage = "A network error occurred. Please try again.";
                Console.WriteLine($"Network error: {ex.Message}");
                return null;
            }
        }
    }
}
