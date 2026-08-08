using Pop3EmailReader;
using SMSWizardServiceCloud.Classes.StatementProcess;
using SMSWizardServiceNew.Classes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using ZMD_Service.Classes;

namespace SMSWizardServiceCloud.Classes.GetDailyFiles
{
    internal class cls_DailyFiles
    {
        public async Task Start()
        {
            clsDatabase _db = new clsDatabase();
            try
            {

                await checkmails();
                cls_ProcessStatementFile _process = new cls_ProcessStatementFile();
                await _process.Start();

                SMSWizardServiceCloud.Classes.FileProcessing.cls_ProcessTimeCard _processTimeCard = new SMSWizardServiceCloud.Classes.FileProcessing.cls_ProcessTimeCard();
                await _processTimeCard.ProcessPendingFiles();

            }
            catch (Exception ex)
            {

                _db.WriteToEventLog(ex.Message);
            }

        }

        private async Task checkmails()
        {
            //await SendStatementReport();
            clsGlobals.StatementsActive = true;
            clsDatabase _db = new clsDatabase();
            var client = new MailRepository();
            try
            {

                client.Connect(hostname: "mail.challenorfinance.co.za", username: "reports@challenorfinance.co.za", password: "A8und@nce2025", port: 110, isUseSsl: false);

                var allMail = client.GetMail();

                foreach (var mail in allMail)
                {
                    try
                    {
                        var subject = mail.Message.Headers.Subject;
                        if (subject == "System Generated Message Reports SLS9 - Office Reporting Channel.")
                        {
                            string attachmentdirectory = @"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\";
                            var attachments = client.GetAttachments(mail.Message, DateTime.Now.ToString("yyyyMMddHHmm"), attachmentdirectory, "", "DailyFiles");
                            client.Delete(mail.MessageNumber);
                        }

                        if (subject == "HUB Interface Application Reports.")
                        {
                            string attachmentdirectory = @"C:\Hosting\ChallenorFinance\ReportData\ToProcess\ApplicationsUpdate\";
                            var attachments = client.GetAttachments(mail.Message, DateTime.Now.ToString("yyyyMMddHHmm"), attachmentdirectory, "", "ApplicationsFiles");
                            client.Delete(mail.MessageNumber);
                        }

                        bool isTimeCard = (!string.IsNullOrEmpty(subject) && (subject.Contains("TimeCard") || subject.Contains("Task Detail Report")));
                        if (!isTimeCard)
                        {
                            var atts = mail.Message.FindAllAttachments();
                            if (atts != null)
                            {
                                foreach (var att in atts)
                                {
                                    if (att.FileName != null && att.FileName.Contains("TimeCard"))
                                    {
                                        isTimeCard = true;
                                        break;
                                    }
                                }
                            }
                        }
                        if (isTimeCard)
                        {
                            string attachmentdirectory = @"C:\Hosting\ChallenorFinance\ReportData\ToProcess\TimeCard\";
                            var attachments = client.GetAttachments(mail.Message, DateTime.Now.ToString("yyyyMMddHHmm"), attachmentdirectory, "", "TimeCardFiles");
                            client.Delete(mail.MessageNumber);
                        }




                    }
                    catch (Exception ex)
                    {

                        client.Delete(mail.MessageNumber);


                        _db.WriteToEventLog(ex.Message);
                    }
                }


                client.Disconect();
                //  await SendStatementReport();
                clsGlobals.StatementsActive = false;
                //cls_EmailSend _SendEmails = new cls_EmailSend();
                //_SendEmails.Start();
            }
            catch (Exception ex)
            {
                clsGlobals.StatementsActive = false;
                _db.WriteToEventLog(ex.Message);
                client.Disconect();
                //_db.WriteToEventLog(ex.Message);
            }
        }

    }
}
