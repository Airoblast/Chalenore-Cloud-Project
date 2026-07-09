using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net.Mail;
using System.Data;
using System.Data.SqlClient;
using System.Net.Mime;
using DocumentFormat.OpenXml.Drawing;
using System.Threading.Tasks;

namespace ZMD_Service.Classes
{
    class EMail
    {
        public void SendMail(string To, string Subject, string MSG, string Err, string File1, string Report, string File2, string cc)
        {

            string to = To;
            clsDatabase _db = new clsDatabase();
            DataTable Table = new DataTable();
            SqlCommand cmd = new SqlCommand();
            SqlDataAdapter adapter = new SqlDataAdapter();
            //string Sigfile = @"C:\Hosting\ChallenorFinance\CloudService\sig.jpg";
            //string contentId = "image1";
            //AlternateView av1;
            //LinkedResource linkedResource = new LinkedResource(Sigfile);

            // MSG = @"Here is a linked resource: <img src=""cid:image1""/>";
            MailMessage mail;
            if (Report == "FailesStatements" || Report == "")
            {
                mail = new MailMessage("noreply@challenorfinance.co.za ", to);
            }
            else
            {
               mail = new MailMessage("billing@challenorfinance.co.za ", to);
            }
            
            //MailMessage mail = new MailMessage("billing@challenorfinance.co.za ", to);
            SmtpClient client = new SmtpClient();
            //av1 = AlternateView.CreateAlternateViewFromString(MSG, Encoding.Default, MediaTypeNames.Text.Html);
          //  linkedResource.ContentId = contentId;
          //  linkedResource.ContentType.Name = Sigfile;
          //  av1.LinkedResources.Add(linkedResource);
            client.Port = 587;

            client.EnableSsl = true;
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.UseDefaultCredentials = false;
            System.Net.NetworkCredential Login = new System.Net.NetworkCredential("statements@challenorfinance.co.za", "$tate202407XVII");
            client.Credentials = Login;
            client.Host = "smtp.challenorfinance.co.za";

            mail.Subject = Subject;
             mail.Body = MSG;
            mail.CC.Add("billing@challenorfinance.co.za");
            //mail.AlternateViews.Add(av1);
            mail.IsBodyHtml = true;
            if(cc != "")
            {

                mail.CC.Add(cc);
            }
            if (File1 == "")
            {

            }
            else
            {
                mail.Attachments.Add(new Attachment(File1));
                
            }

            try
            {
                client.Send(mail);
            }
            catch
            {

            }
           
            client.Dispose();
        }

        public async Task SendMailAsync(string To, string Subject, string MSG, string Err, string File1, string Report, string File2, string Fromaddress, string FromUsername, string FromPassword)
        {
            ////////Adding the signature in message
            ///
            string to = To;
            //clsDatabase _db = new clsDatabase();
            DataTable Table = new DataTable();
            SqlCommand cmd = new SqlCommand();
            SqlDataAdapter adapter = new SqlDataAdapter();
            string Sigfile = @"C:\Hosting\ChallenorFinance\CloudService\sig.jpg";
            string contentId = "image1";
            AlternateView av1;
             LinkedResource linkedResource = new LinkedResource(Sigfile);

            // MSG = @"Here is a linked resource: <img src=""cid:image1""/>";
            MailMessage mail;

            mail = new MailMessage(Fromaddress, to);

            //MailMessage mail = new MailMessage("billing@challenorfinance.co.za ", to);
            SmtpClient client = new SmtpClient();
            av1 = AlternateView.CreateAlternateViewFromString(MSG, Encoding.Default,
    MediaTypeNames.Text.Html);
            //linkedResource.ContentId = contentId;
            //linkedResource.ContentType.Name = Sigfile;
            if (FromUsername == null || FromUsername == "")
            {
                FromUsername = "statements@challenorfinance.co.za";
                FromPassword = "$tate202407XVII";
            }
            //av1.LinkedResources.Add(linkedResource);
            client.Port = 587;

            client.EnableSsl = true;
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.UseDefaultCredentials = false;
           
            System.Net.NetworkCredential Login = new System.Net.NetworkCredential(FromUsername, FromPassword);
            client.Credentials = Login;
            client.Host = "smtp.challenorfinance.co.za";

            mail.CC.Add("billing@challenorfinance.co.za");
            mail.Subject = Subject;
            mail.Body = MSG;
            mail.AlternateViews.Add(av1);
            mail.IsBodyHtml = true;

            if (File1 == "")
            {

            }
            else
            {
                mail.Attachments.Add(new Attachment(File1));

            }

           await client.SendMailAsync(mail);
            mail.Dispose();

        }

        public async Task SendMailAsyncNewOld(string To, string Subject, string MSG, string Err, string File1, string Report, string File2, string Fromaddress)
        {
            // ... (existing code)

            string Sigfile = @"C:\Hosting\ChallenorFinance\CloudService\sig.jpg";
            string contentId = "ChallenorFinanceSignature";

            // Create the LinkedResource first.
            LinkedResource linkedResource = new LinkedResource(Sigfile);
            linkedResource.ContentId = contentId;
           // linkedResource.ContentType.Name = Path.GetFileName(Sigfile);

            // Modify the MSG string to include the image tag.
            string imgTag = $"<img src=\"cid:{contentId}\" alt=\"Challenor Finance Signature\" style=\"display: block; width: 250px; height: auto; border: 0;\">";

            // Add the image tag to the end of the HTML body.
            // Ensure the new signature is on a new line and formatted correctly.
            string newSignature = "<p style=\"margin: 0; padding: 0;\">" + imgTag + "</p>";
            MSG += newSignature;

            // Create the AlternateView from the updated MSG string.
            AlternateView av1 = AlternateView.CreateAlternateViewFromString(MSG, Encoding.UTF8, MediaTypeNames.Text.Html);

            // Add the LinkedResource to the AlternateView.
            av1.LinkedResources.Add(linkedResource);

            MailMessage mail = new MailMessage(Fromaddress, To);
            SmtpClient client = new SmtpClient();

            // ... (existing SMTP client configuration)
            client.Port = 587;

            client.EnableSsl = true;
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.UseDefaultCredentials = false;
            client.EnableSsl = true; // Enable SSL for secure transmission
            System.Net.NetworkCredential Login = new System.Net.NetworkCredential("statements@challenorfinance.co.za", "$tate202407XVII");
            client.Credentials = Login;
            client.Host = "smtp.challenorfinance.co.za";

            mail.Subject = Subject;
            mail.AlternateViews.Add(av1);
            mail.IsBodyHtml = true;

            if (!string.IsNullOrEmpty(File1))
            {
                mail.Attachments.Add(new Attachment(File1));
            }

            await client.SendMailAsync(mail);
            mail.Dispose();
        }
        public void SendMailStatement(string To, string Subject, string MSG, string Err, string File1, string Report, string File2, string cc)
        {

            string to = To;
            clsDatabase _db = new clsDatabase();
            DataTable Table = new DataTable();
            SqlCommand cmd = new SqlCommand();
            SqlDataAdapter adapter = new SqlDataAdapter();
            //string Sigfile = @"C:\Hosting\ChallenorFinance\CloudService\sig.jpg";
            //string contentId = "image1";
            //AlternateView av1;
            //LinkedResource linkedResource = new LinkedResource(Sigfile);

            // MSG = @"Here is a linked resource: <img src=""cid:image1""/>";
            MailMessage mail;
           
                mail = new MailMessage("billing@challenorfinance.co.za ", to);
            

            //MailMessage mail = new MailMessage("billing@challenorfinance.co.za ", to);
            SmtpClient client = new SmtpClient();
            //av1 = AlternateView.CreateAlternateViewFromString(MSG, Encoding.Default, MediaTypeNames.Text.Html);
            //  linkedResource.ContentId = contentId;
            //  linkedResource.ContentType.Name = Sigfile;
            //  av1.LinkedResources.Add(linkedResource);
            client.Port = 587;
            client.EnableSsl = true;
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.UseDefaultCredentials = false;
            System.Net.NetworkCredential Login = new System.Net.NetworkCredential("statements@challenorfinance.co.za", "*N48wx$tf8202602");
            client.Credentials = Login;
            client.Host = "smtp.challenorfinance.co.za";

            mail.Subject = Subject;
            mail.Body = MSG;
            //mail.AlternateViews.Add(av1);

            mail.Bcc.Add("billing@challenorfinance.co.za");
            mail.IsBodyHtml = true;
            if (cc != "")
            {

                mail.CC.Add(cc);
            }
            if (File1 == "")
            {

            }
            else
            {
                mail.Attachments.Add(new Attachment(File1));

            }

            try
            {
                client.Send(mail);
            }
            catch
            {

            }

            client.Dispose();
        }


        public void SendMailRestart(string To, string Subject, string MSG, string Err, string File1, string Report)
        {

            string to = To;
            clsDatabase _db = new clsDatabase();
            DataTable Table = new DataTable();
            SqlCommand cmd = new SqlCommand();
            SqlDataAdapter adapter = new SqlDataAdapter();



            MailMessage mail = new MailMessage("applications@challenorfinance.co.za", to);
            SmtpClient client = new SmtpClient();
            client.Port = 587;
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.UseDefaultCredentials = false;
            System.Net.NetworkCredential Login = new System.Net.NetworkCredential("pending@challenorfinance.co.za", "P@p3rPr0-2023");
            client.Credentials = Login;
            client.Host = "smtp.challenorfinance.co.za";

            mail.Subject = Subject;
            mail.Body = MSG;
           // mail.CC.Add("applications@challenorfinance.co.za");
           // mail.CC.Add("vhecht@challenorfinance.co.za");
            if (File1 == "")
            {

            }
            else
            {
                mail.Attachments.Add(new Attachment(File1));
            }

            client.Send(mail);

        }




    }
}
