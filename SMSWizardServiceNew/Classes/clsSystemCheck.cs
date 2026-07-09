using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using ZMD_Service.Classes;

namespace SMSWizardServiceCloud.Classes
{
    internal class clsSystemCheck
    {

        public async Task Start()
        {
            int cue = CheckQueTotal();



            if (cue > 30) 
            { 
                EMail _email = new EMail();
                string EmailSubject = "!!! Error on SMS Wizard Cue to long !!!";
                string EmailBody = "<p>Hi</p>\r\n<p>The SMS Wizard Sending Cue is <strong>{CueSize}</strong></p>\r\n<p><em><strong>Please look into the system ASAP</strong></em></p>\r\n<p>Regards</p>\r\n<p>SMS Wizards Health Check.</p>";
                EmailBody = EmailBody.Replace("{CueSize}", cue.ToString());
                string to = "carel@evolve-ss.co.za, debbiet@challenorfinance.co.za, vhecht@challenorfinance.co.za";
                //string to = "carel@evolve-ss.co.za";
                _email.SendMail(to, EmailSubject, EmailBody, "", "", "", "", "");
            }
        }

        private int CheckQueTotal()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

           


            ssql = @"SELECT        COUNT(Cell) AS Expr1
FROM            RemoteSend
WHERE        (MessageSend IS NULL) AND ( SendBy <> 'AutoStatement' ) AND (Pc = null or PC = 'No')
GROUP BY MessageSend";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
                return Convert.ToInt16(dt.Rows[0][0].ToString());
            }
        }

    }
}
