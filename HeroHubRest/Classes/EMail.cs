using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Data.SqlClient;
using DocumentFormat.OpenXml.Drawing;
using System.Threading.Tasks;
using MimeKit;
using MailKit.Security;
using MailKit.Net.Smtp;

namespace HeroHubRest.Classes
{
    class EMail
    {
        public async Task SendMailAsync(string To, string Subject, string MSG, string Fromaddress, string FromUsername, string FromPassword)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("HeroHub System", Fromaddress));
            message.To.Add(new MailboxAddress("", To));
            message.Subject = Subject;

            var bodyBuilder = new BodyBuilder { HtmlBody = MSG };
            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            try
            {
                // Connect using StartTls for port 587 or SslOnConnect for port 465
                await client.ConnectAsync("smtp.challenorfinance.co.za", 465, SecureSocketOptions.SslOnConnect);

                await client.AuthenticateAsync(FromUsername, FromPassword);
                string response = await client.SendAsync(message);

                // For HeroHub, you can log this for debugging
                Console.WriteLine($"Server Response: {response}");
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                // Log the specific SMTP error
                Console.WriteLine($"SMTP Error: {ex.Message}");
                throw;
            }
        }
       




    }
}
