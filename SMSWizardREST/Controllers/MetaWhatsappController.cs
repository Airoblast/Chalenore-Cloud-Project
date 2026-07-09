using DataBase;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.Classes;
using SMSWizardREST.MetaWhatsapp.Models;
using SMSWizardREST.Model;
using System.Data;
using System.Data.SqlClient;
using static SMSWizardREST.Model.Messages;

namespace SMSWizardREST.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MetaWhatsappController : ControllerBase
    {
        [Route("/GetMetaTemplates")]
        [HttpGet]
        public async Task<IActionResult> GetMetaTemplates()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT   Name, HeaderFormat, Header, Body, Footer, Category, Status, MessagesSend, MessagesOpned, TopBlockReason, MetaMessageID, WizardCategory
FROM            MetaTemplates";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }


            List<MetaTemplates> _WhatsAppTemplates = new List<MetaTemplates>();

            foreach (DataRow dr in dt.Rows) {
                MetaTemplates temp = new MetaTemplates();
                temp.Name = dr["Name"].ToString();
                temp.HeaderFormat = dr["HeaderFormat"].ToString();
                temp.Header = dr["Header"].ToString();
                temp.Body = dr["Body"].ToString();
                temp.Footer = dr["Footer"].ToString();
                temp.Category = dr["Category"].ToString();
                temp.Status = dr["Status"].ToString();
                temp.MetaMessageID = Convert.ToDecimal(dr["MetaMessageID"].ToString());
                temp.WizardCategory = dr["WizardCategory"].ToString();
                _WhatsAppTemplates.Add(temp);
            }




            return Ok(_WhatsAppTemplates);



        }

        [Route("/GetMetaTemplatesCategory")]
        [HttpGet]
        public async Task<IActionResult> GetMetaTemplatesCategory(string WizardCategory)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT   Name, HeaderFormat, Header, Body, Footer, Category, Status, MessagesSend, MessagesOpned, TopBlockReason, MetaMessageID
FROM            MetaTemplates
Where WizardCategory = '"+ WizardCategory +"'";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }


            List<MetaTemplates> _WhatsAppTemplates = new List<MetaTemplates>();

            foreach (DataRow dr in dt.Rows)
            {
                MetaTemplates temp = new MetaTemplates();
                temp.Name = dr["Name"].ToString();
                temp.HeaderFormat = dr["HeaderFormat"].ToString();
                temp.Header = dr["Header"].ToString();
                temp.Body = dr["Body"].ToString();
                temp.Footer = dr["Footer"].ToString();
                temp.Category = dr["Category"].ToString();
                temp.Status = dr["Status"].ToString();
                temp.MetaMessageID = Convert.ToDecimal(dr["MetaMessageID"].ToString());
                _WhatsAppTemplates.Add(temp);
            }




            return Ok(_WhatsAppTemplates);



        }

        [Route("/GetMetaTemplate")]
        [HttpGet]
        public async Task<IActionResult> GetMetaTemplate(string MetaMessageID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT   Name, HeaderFormat, Header, Body, Footer, Category, Status, MessagesSend, MessagesOpned, TopBlockReason, MetaMessageID
FROM            MetaTemplates
WHERE (MetaMessageID = @MetaMessageID)";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@MetaMessageID", SqlDbType.NVarChar).Value = MetaMessageID;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }


          
            foreach (DataRow dr in dt.Rows)
            {
                MetaTemplates temp = new MetaTemplates();
                temp.Name = dr["Name"].ToString();
                temp.HeaderFormat = dr["HeaderFormat"].ToString();
                temp.Header = dr["Header"].ToString();
                temp.Body = dr["Body"].ToString();
                temp.Footer = dr["Footer"].ToString();
                temp.Category = dr["Category"].ToString();
                temp.Status = dr["Status"].ToString();
                temp.MetaMessageID = Convert.ToDecimal(dr["MetaMessageID"].ToString());
                return Ok(temp);
            }

            return BadRequest();






        }

      

        [Route("/GetOpenConversation")]
        [HttpGet]
        public async Task<IActionResult> GetOpenConversation(string CellNo)
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (!CellNo.StartsWith("27"))
            {
                CellNo = "27" + CellNo;
            }

            ssql =
           @"SELECT   ToNumber, InOut, MAX(DateSendReceipt) as DateReceipt
FROM         WhatsAppMsges_Meta
WHERE     (ToNumber = @CellNo) AND (InOut = 'IN')AND DateSendReceipt >= DATEADD(day, -1, GETDATE())
GROUP BY  ToNumber, InOut";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@CellNo", SqlDbType.NVarChar).Value = CellNo;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            if (dt.Rows.Count > 0) 
            {
                return Ok("Cell No has a Open conversation");
            }


//            ssql =
//@"SELECT   ToNumber, InOut, MAX(DateDelivred) as DateDelivred
//FROM         WhatsAppMsges_Meta
//WHERE     (ToNumber = @CellNo) AND (InOut = 'OUT')AND DateSendReceipt >= DATEADD(day, -1, GETDATE()) AND (MetaTemplate = 'true')
//GROUP BY  ToNumber, InOut";



          
//            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
//            {
//                connection.Open();
//                cmd.Connection = connection;
//                cmd.CommandText = ssql;

//               // cmd.Parameters.Add("@CellNo", SqlDbType.NVarChar).Value = CellNo;
//                da.SelectCommand = cmd;
//                da.Fill(ds);

//                dt = ds.Tables[0];
//            }

//            if (dt.Rows.Count > 0)
//            {
//                return Ok("Cell No has a Open conversation");
//            }

            return Ok(false);






        }

        [Route("/PostMetaTemplateCategory")]
        [HttpPost]
        public List<MessagePut> PostMetaTemplateCategory(string _TempName, string _Category)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       MetaTemplates
SET                WizardCategory = @Category
WHERE        (MetaMessageID = @Name)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Category", SqlDbType.NVarChar).Value = _Category;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _TempName;
                



                try
                {
                    cmd.ExecuteNonQuery();
                    List<MessagePut> _MessagePut = new List<MessagePut>();
                    MessagePut _msg = new MessagePut();
                    _msg.success = true;
                    _MessagePut.Add(_msg);
                    return _MessagePut;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    List<MessagePut> _MessagePut = new List<MessagePut>();
                    MessagePut _msg = new MessagePut();
                    _msg.success = false;
                    _MessagePut.Add(_msg);
                    return _MessagePut;
                }

            }

        }

        [Route("/GetLastMessageMin")]
        [HttpGet]
        public async Task<IActionResult> GetLastMessageMin(string CellNo)
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (!CellNo.StartsWith("27"))
            {
                CellNo = "27" + CellNo;
            }

            ssql =
           @"SELECT TOP 1
    DATEDIFF(HOUR, DateSendReceipt, GETDATE()) AS MinutesSinceLastMessage
FROM
    WhatsAppMsges_Meta
WHERE
    InOut = 'in'
    AND ToNumber = @CellNo
ORDER BY
    DateSendReceipt DESC;";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@CellNo", SqlDbType.NVarChar).Value = CellNo;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            try
            {
                return Ok(dt.Rows[0][0].ToString());
            }
            catch (Exception ex)
            {
                return BadRequest();
            }
            






        }

    }
}
