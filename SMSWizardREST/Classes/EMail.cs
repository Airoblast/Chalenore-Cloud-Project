using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net.Mail;
using System.Data;
using System.Data.SqlClient;
using System.Net.Mime;

namespace ZMD_Service.Classes
{
    class EMail
    {
        public void SendMail(string To, string Subject, string MSG, string Err, string File1, string Report, string File2, string cc)
        {

            string to = To;
           
            DataTable Table = new DataTable();
            SqlCommand cmd = new SqlCommand();
            SqlDataAdapter adapter = new SqlDataAdapter();
            //string Sigfile = @"C:\Hosting\ChallenorFinance\CloudService\sig.jpg";
            //string contentId = "image1";
            //AlternateView av1;
            //LinkedResource linkedResource = new LinkedResource(Sigfile);

            // MSG = @"Here is a linked resource: <img src=""cid:image1""/>";
            MailMessage mail;
           
                mail = new MailMessage("noreply@challenorfinance.co.za ", to);
           
            
            //MailMessage mail = new MailMessage("billing@challenorfinance.co.za ", to);
            SmtpClient client = new SmtpClient();
            //av1 = AlternateView.CreateAlternateViewFromString(MSG, Encoding.Default, MediaTypeNames.Text.Html);
          //  linkedResource.ContentId = contentId;
          //  linkedResource.ContentType.Name = Sigfile;
          //  av1.LinkedResources.Add(linkedResource);
            client.Port = 25;
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.UseDefaultCredentials = false;
            System.Net.NetworkCredential Login = new System.Net.NetworkCredential("statements@challenorfinance.co.za", "$tate202407XVII");
            client.Credentials = Login;
            client.Host = "smtp.challenorfinance.co.za";

            mail.Subject = Subject;
             mail.Body = MSG;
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

        public void SendMailStatement(string To, string Subject, string MSG, string Err, string File1, string Report, string File2, string cc)
        {

            string to = To;
           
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
            client.Port = 25;
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.UseDefaultCredentials = false;
            System.Net.NetworkCredential Login = new System.Net.NetworkCredential("statements@challenorfinance.co.za", "$tate202407XVII");
            client.Credentials = Login;
            client.Host = "smtp.challenorfinance.co.za";

            mail.Subject = Subject;
            mail.Body = MSG;
            //mail.AlternateViews.Add(av1);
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


       


    }
}
