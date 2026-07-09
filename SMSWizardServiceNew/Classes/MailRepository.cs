using DocumentFormat.OpenXml.Presentation;
using OpenPop.Mime;
using OpenPop.Pop3;
using SMSWizardServiceCloud.Classes;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pop3EmailReader
{
    public class MailRepository : IMailRepository
    {
        public void Connect(string hostname, string username, string password, int port, bool isUseSsl)
        {
            this._client = new Pop3Client();
            this._client.Connect(hostname, port, isUseSsl);
            this._client.Authenticate(username, password);
        }

        public void Disconect()
        {
            this._client.Disconnect();
        }

        public List<Pop3Mail> GetMail()
        {
            int messageCount = this._client.GetMessageCount();

            var allMessages = new List<Pop3Mail>(messageCount);
            if(messageCount > 100)
            {
                messageCount = 100;
            }
            for (int i = messageCount; i > 0; i--)
            {
                allMessages.Add(new Pop3Mail() { MessageNumber = i, Message = this._client.GetMessage(i) });
            }

            return allMessages;
        }

        public List<Pop3Mail> GetMail(string fromAddress)
        {
            int messageCount = this._client.GetMessageCount();

            var allMessages = new List<Pop3Mail>();

            for (int i = messageCount; i > 0; i--)
            {
                var msg = this._client.GetMessage(i);

                allMessages.Add(new Pop3Mail { Message = msg, MessageNumber = i });
            }

            var relevantMail = allMessages.Where(m => m.Message.Headers.From.Address == fromAddress).ToList();

            return relevantMail;
        }

        public List<Pop3Mail> GetMail(string fromAddress, string toAddress)
        {
            int messageCount = this._client.GetMessageCount();

            var allMessages = new List<Pop3Mail>();

            for (int i = messageCount; i > 0; i--)
            {
                var msg = this._client.GetMessage(i);

                allMessages.Add(new Pop3Mail { Message = msg, MessageNumber = i });
            }

            var relevantMail = allMessages.Where(m => m.Message.Headers.From.Address == fromAddress && m.Message.Headers.To.Any(n => n.Address == toAddress)).ToList();

            return relevantMail;
        }

        public List<string> GetAttachments(Message msg, string GuidID, string Filelocation, string AccountID, string Methode)
        {
            var  subject = GuidID;

            var getAttachments = new List<string>();

            var attachments = msg.FindAllAttachments();
            var attachmentdirectory2 = "";
            string attachmentdirectory = "";
            if (Methode == "Statement")
            {
                attachmentdirectory2 = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\" + AccountID;
                Directory.CreateDirectory(attachmentdirectory2);
            }
            else{
                attachmentdirectory = Filelocation;
                Directory.CreateDirectory(attachmentdirectory);
            }
            // var attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\";

            // string attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\" + GuidID.Substring(0, 5) + "Challenor_Finance_Statement";
            //string attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\" + CustomerID + @"\Challenor_Finance_Statement.pdf";


            //  Directory.CreateDirectory(attachmentdirectory);

            if (Methode == "Statement")
            {
                foreach (var att in attachments)
                {

                    string filename = "";
                    string filename2 = "";
                    string filenameonly = "";

                    filename = "";
                    //filename = string.Format(@"{0}{1}_{2}_{3}{4}", attachmentdirectory, Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                    //filenameonly = string.Format(@"{0}{1}_{2}_{3}{4}", @"https://smswizard.challenorfinance.co.za/Documents/Statements/", Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                    filename = string.Format(@"{0}{1}{4}", attachmentdirectory, "", "", "", Path.GetExtension(att.FileName));
                    filenameonly = string.Format(@"{0}{1}{4}", @"https://smswizard.challenorfinance.co.za/Documents/Statements/", Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));

                    //filename2 = string.Format(@"{0}{1}_{2}{3}", attachmentdirectory2, Path.GetFileNameWithoutExtension(att.FileName), System.DateTime.Now.ToString("MMddyyyyhhmmss"), Path.GetExtension(att.FileName));


                    if (att.FileName.Contains("png"))
                    {

                    }
                    else if (att.FileName.Contains("jpg"))
                    {

                    }
                    else if (att.FileName.Contains("pdf"))
                    {
                        att.Save(new FileInfo(filename));
                        //Byte[] bytes = File.ReadAllBytes(filename);
                        //String file = Convert.ToBase64String(bytes);
                        //getAttachments.Add(filenameonly);
                        //getAttachments.Add("data:application/pdf;name=Challenor_Finance_Statement;base64," + file);
                        //getAttachments.Add(filename);
                        PDFService _PDFService = new PDFService();

                        _PDFService.AddPasswrod(filename, AccountID);

                    }
                    else
                    {
                        //if(filename == "")
                        //{

                        //    att.Save(new FileInfo(filename2));
                        //}
                        //else
                        //{
                        //    att.Save(new FileInfo(filename));
                        //    att.Save(new FileInfo(filename2));
                        //}

                    }


                    //getAttachments.Add(filename);
                    //getAttachments.Add(filename2);


                }
            }
            else
            {
                foreach (var att in attachments)
                {

                    string filename = "";
                    string filename2 = "";
                    string filenameonly = "";

                    filename = "";
                    filename = string.Format(@"{0}{1}{2}{4}", attachmentdirectory, GuidID, att.FileName, "", "");
                   

                  
                        att.Save(new FileInfo(filename));

                      

                   


                    


                }
            }
                return getAttachments;
        }

        public List<string> GetAttachments(Message msg, string GuidID, string CustomerID)
        {
            var subject = GuidID;

            var getAttachments = new List<string>();

            var attachments = msg.FindAllAttachments();

            // var attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\";
            var attachmentdirectory2 = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\" + CustomerID;
            // string attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\" + GuidID.Substring(0, 5) + "Challenor_Finance_Statement";
            string attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\" + CustomerID + @"\Challenor_Finance_Statement.pdf";
          
            //  Directory.CreateDirectory(attachmentdirectory);
            Directory.CreateDirectory(attachmentdirectory2);

            foreach (var att in attachments)
            {
                string filename = "";
                string filename2 = "";
                string filenameonly = "";

                filename = "";
                //filename = string.Format(@"{0}{1}_{2}_{3}{4}", attachmentdirectory, Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                //filenameonly = string.Format(@"{0}{1}_{2}_{3}{4}", @"https://smswizard.challenorfinance.co.za/Documents/Statements/", Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                filename = string.Format(@"{0}{1}{4}", attachmentdirectory, "", "", "", Path.GetExtension(att.FileName));
                filenameonly = string.Format(@"{0}{1}{4}", @"https://smswizard.challenorfinance.co.za/Documents/Statements/", Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));

                //filename2 = string.Format(@"{0}{1}_{2}{3}", attachmentdirectory2, Path.GetFileNameWithoutExtension(att.FileName), System.DateTime.Now.ToString("MMddyyyyhhmmss"), Path.GetExtension(att.FileName));


                if (att.FileName.Contains("png"))
                {

                }
                else if (att.FileName.Contains("jpg"))
                {

                }
                else if (att.FileName.Contains("pdf"))
                {
                    att.Save(new FileInfo(filename));
                    //Byte[] bytes = File.ReadAllBytes(filename);
                    //String file = Convert.ToBase64String(bytes);
                    //getAttachments.Add(filenameonly);
                    //getAttachments.Add("data:application/pdf;name=Challenor_Finance_Statement;base64," + file);
                    //getAttachments.Add(filename);
                    PDFService _PDFService = new PDFService();

                    _PDFService.AddPasswrod(filename, CustomerID);

                }
                else
                {
                    //if(filename == "")
                    //{

                    //    att.Save(new FileInfo(filename2));
                    //}
                    //else
                    //{
                    //    att.Save(new FileInfo(filename));
                    //    att.Save(new FileInfo(filename2));
                    //}

                }


                //getAttachments.Add(filename);
                //getAttachments.Add(filename2);


            }

            return getAttachments;
        }


        public List<string> GetAttachments(Message msg, string GuidID)
        {
            var subject = GuidID;

            var getAttachments = new List<string>();

            var attachments = msg.FindAllAttachments();

            var attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\";
            var attachmentdirectory2 = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\";

            Directory.CreateDirectory(attachmentdirectory);
            Directory.CreateDirectory(attachmentdirectory2);

            foreach (var att in attachments)
            {
                string filename = "";
                string filename2 = "";
                string filenameonly = "";

                filename = "";
                //filename = string.Format(@"{0}{1}_{2}_{3}{4}", attachmentdirectory, Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                //filenameonly = string.Format(@"{0}{1}_{2}_{3}{4}", @"https://smswizard.challenorfinance.co.za/Documents/Statements/", Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                filename = string.Format(@"{0}{1}{4}", attachmentdirectory, Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                filenameonly = string.Format(@"{0}{1}{4}", @"https://smswizard.challenorfinance.co.za/Documents/Statements/", Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));

                //filename2 = string.Format(@"{0}{1}_{2}{3}", attachmentdirectory2, Path.GetFileNameWithoutExtension(att.FileName), System.DateTime.Now.ToString("MMddyyyyhhmmss"), Path.GetExtension(att.FileName));


                if (att.FileName.Contains("png"))
                {

                }
                else if (att.FileName.Contains("jpg"))
                {

                }
                else if (att.FileName.Contains("pdf"))
                {
                    att.Save(new FileInfo(filename));
                    Byte[] bytes = File.ReadAllBytes(filename);
                    String file = Convert.ToBase64String(bytes);
                    getAttachments.Add(filenameonly);
                    getAttachments.Add("data:application/pdf;name=Challenor_Finance_Statement;base64," + file);
                    getAttachments.Add(filename);
                    PDFService _PDFService = new PDFService();

                    _PDFService.AddPasswrod(filename, "Test");
                }
                else
                {
                    //if(filename == "")
                    //{

                    //    att.Save(new FileInfo(filename2));
                    //}
                    //else
                    //{
                    //    att.Save(new FileInfo(filename));
                    //    att.Save(new FileInfo(filename2));
                    //}

                }


                //getAttachments.Add(filename);
                //getAttachments.Add(filename2);


            }

            return getAttachments;
        }

        public List<string> GetAttachments(Message msg)
        {
            var subject = "Statement";

            var getAttachments = new List<string>();

            var attachments = msg.FindAllAttachments();

            var attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\";
            var attachmentdirectory2 = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\";

            Directory.CreateDirectory(attachmentdirectory);
            Directory.CreateDirectory(attachmentdirectory2);

            foreach (var att in attachments)
            {
                string filename = "";
                string filename2 = "";
                string filenameonly = "";

                filename = "";
                //filename = string.Format(@"{0}{1}_{2}_{3}{4}", attachmentdirectory, Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                //filenameonly = string.Format(@"{0}{1}_{2}_{3}{4}", @"https://smswizard.challenorfinance.co.za/Documents/Statements/", Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                filename = string.Format(@"{0}{1}{4}", attachmentdirectory, Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));
                filenameonly = string.Format(@"{0}{1}{4}", @"https://smswizard.challenorfinance.co.za/Documents/Statements/", Path.GetFileNameWithoutExtension(att.FileName), subject, System.DateTime.Now.ToString("MMddyyyy"), Path.GetExtension(att.FileName));

                //filename2 = string.Format(@"{0}{1}_{2}{3}", attachmentdirectory2, Path.GetFileNameWithoutExtension(att.FileName), System.DateTime.Now.ToString("MMddyyyyhhmmss"), Path.GetExtension(att.FileName));


                if (att.FileName.Contains("png"))
                {

                }
                else if (att.FileName.Contains("jpg"))
                {

                }
                else if (att.FileName.Contains("pdf"))
                {
                    att.Save(new FileInfo(filename));
                    Byte[] bytes = File.ReadAllBytes(filename);
                    String file = Convert.ToBase64String(bytes);
                    getAttachments.Add(filenameonly);
                    getAttachments.Add("data:application/pdf;name=Challenor_Finance_Statement;base64," + file);
                    getAttachments.Add(filename);
                }
                else
                {
                    //if(filename == "")
                    //{

                    //    att.Save(new FileInfo(filename2));
                    //}
                    //else
                    //{
                    //    att.Save(new FileInfo(filename));
                    //    att.Save(new FileInfo(filename2));
                    //}

                }


                //getAttachments.Add(filename);
                //getAttachments.Add(filename2);


            }

            return getAttachments;
        }

        public void DeleteAll()
        {
            this._client.DeleteAllMessages();
        }

        public void Delete(int msgNumber)
        {
            this._client.DeleteMessage(msgNumber);
        }

        private Pop3Client _client { get; set; }
    }

    public class Pop3Mail
    {
        public int MessageNumber { get; set; }
        public Message Message { get; set; }
    }
}
