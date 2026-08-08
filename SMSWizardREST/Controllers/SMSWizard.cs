using DataBase;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualBasic;
using SMSWizardREST.Classes;
using SMSWizardREST.Model;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Xml.Linq;
using static SMSWizardREST.Model.Messages;
using static SMSWizardREST.Model.mod_Templates;
using static System.Net.Mime.MediaTypeNames;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace SMSWizardREST.Controllers
{
    //[Authorize]
    [ApiController]
    [Route("[controller]")]
    public class SMSWizard : ControllerBase
    {
       

        [Route("/GetRole")]
        [HttpGet]
        public List<RoleAccess> GetRole(string Role)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"

SELECT       *
FROM            RoleAccess
WHERE        (RoleName = '" + Role + @"')

";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<RoleAccess> userList = new List<RoleAccess>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                RoleAccess users = new RoleAccess();
                users.Role = dt.Rows[i]["RoleName"].ToString();
                users.SAdmin = Convert.ToBoolean(dt.Rows[i]["SAdmin"].ToString());
                users.Admin = Convert.ToBoolean(dt.Rows[i]["Admin"].ToString());
                users.Reports = Convert.ToBoolean(dt.Rows[i]["Reports"].ToString());
                users.ClientEdit = Convert.ToBoolean(dt.Rows[i]["EditClient"].ToString());
                users.InBound = Convert.ToBoolean(dt.Rows[i]["Inbound"].ToString());
                users.Template = Convert.ToBoolean(dt.Rows[i]["Templates"].ToString());
                users.QuickMsg = Convert.ToBoolean(dt.Rows[i]["QuickSMS"].ToString());
                users.BulkMsg = Convert.ToBoolean(dt.Rows[i]["BulkSMS"].ToString());
                users.Mobileadvert = Convert.ToBoolean(dt.Rows[i]["MobileAdvert"].ToString());
                users.CreateAuto = Convert.ToBoolean(dt.Rows[i]["CreateAuto"].ToString());
                users.ViewEmploye = Convert.ToBoolean(dt.Rows[i]["ViewEmply"].ToString());
                users.OpenApp = Convert.ToBoolean(dt.Rows[i]["OpenApp"].ToString());
                users.QuickBal = Convert.ToBoolean(dt.Rows[i]["QuickBal"].ToString());
                users.ViewClient = Convert.ToBoolean(dt.Rows[i]["ViewClient"].ToString());
                users.WhatsApp = Convert.ToBoolean(dt.Rows[i]["WhatsApp"].ToString());
                users.Conversation = Convert.ToBoolean(dt.Rows[i]["Conversations"].ToString());
                users.Teams = Convert.ToBoolean(dt.Rows[i]["Teams"].ToString());
                users.Chatbot = Convert.ToBoolean(dt.Rows[i]["Chatbot"].ToString());

                users.FailedStatements = Convert.ToBoolean(dt.Rows[i]["FailedStatements"].ToString());
                userList.Add(users);

                return userList;
            }

            return null;

        }

        [Route("/GetTemplateNames")]
        [HttpGet]
        public List<Templates> GetTemplateNames(string UserName, string? Category)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            if( Category == null)
            {
                Category = "";
            }
            string ssql = "";

            ssql =
                @"
SELECT        Name, UserName
FROM            MsgTemplates
WHERE        (Name <> '') AND (UserName = '') AND (Category LIKE '%"+ Category + @"%') OR
                         (UserName = '" + UserName + "') AND (Category LIKE '%"+ Category + @"%')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<Templates> userList = new List<Templates>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Templates users = new Templates();
                users.Name = dt.Rows[i]["Name"].ToString();

                userList.Add(users);


            }
            return userList;

        }

        [Route("/GetUserNames")]
        [HttpGet]
        public List<Templates> GetuserNames()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        PName
FROM            PWords";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<Templates> userList = new List<Templates>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Templates users = new Templates();
                users.Name = dt.Rows[i]["PName"].ToString();

                userList.Add(users);


            }
            return userList;

        }

        [Route("/GetTemplateMsg")]
        [HttpGet]
        public List<Templates> GetTemplateMsg(string Name)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
SELECT        Name, msg
FROM            MsgTemplates
WHERE        (Name = '" + Name + @"')


";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }



            List<Templates> userList = new List<Templates>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Templates users = new Templates();
                users.Name = dt.Rows[i]["Name"].ToString();
                users.Msg = dt.Rows[i]["Msg"].ToString();

                userList.Add(users);


            }
            return userList;

        }

        [Route("/GetWhatsApps")]
        [HttpGet]
        public WhatsAppMessages GetWhatsApps(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql =
                @"
SELECT        WhatsAppID, Message, ToNumber, Conversation, DateSend, DateDelivred, DateRead, InOut, SendBy, 
case When InOut = 'IN' then 'Received'
when NOT(DateRead is NULL) AND InOut = 'OUT'  then 'Read' 
	When NOT(DateDelivred is NULL) then 'Delivered' Else 'Send' end as Status
FROM            WhatsAppMsges
Where (ToNumber like '%" + Search + @"%') OR
      (Message like '%" + Search + @"%') OR
      (Conversation like '%" + Search + @"%') 	  
        order by DateSend Desc
";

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


            WhatsAppMessages userList = new WhatsAppMessages();
            List<WhatsAppMessage> _WhatsAppMessage = new List<WhatsAppMessage>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    WhatsAppMessage users = new WhatsAppMessage();
                    users.WhatsAppID = dt.Rows[i]["WhatsAppID"].ToString();

                    users.Message = dt.Rows[i]["Message"].ToString();
                    if (dt.Rows[i]["Message"].ToString().Length > 55)
                    {
                        Shortmsg = dt.Rows[i]["Message"].ToString().Substring(0, 55) + "...";
                    }
                    else
                    {
                        Shortmsg = dt.Rows[i]["Message"].ToString();
                    }

                    users.MessageShort = Shortmsg;
                    users.CellNumber = dt.Rows[i]["ToNumber"].ToString();
                    users.Conversation = dt.Rows[i]["Conversation"].ToString();
                    users.DateSend = dt.Rows[i]["DateSend"].ToString();
                    users.DateDelivred = dt.Rows[i]["DateDelivred"].ToString();
                    users.DateRead = dt.Rows[i]["DateRead"].ToString();
                    users.SendBy = dt.Rows[i]["SendBy"].ToString();
                    users.INOut = dt.Rows[i]["InOut"].ToString();
                    users.Status = dt.Rows[i]["Status"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.WhatsAppMessage = _WhatsAppMessage;
            userList.perPage = perPage;


            return userList;



        }

        [Route("/GetCategorys")]
        [HttpGet]
        public IActionResult GetCategorys()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql =
                @"Select * from Cetegorys
";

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

           List< mod_Categorys> _cats = new List<mod_Categorys>();
           foreach(DataRow row in dt.Rows)
            {
                mod_Categorys mod_Categorys = new mod_Categorys();
                mod_Categorys.CategoryName = row[0].ToString();
                _cats.Add(mod_Categorys);
            }


            return Ok(_cats);



        }

        [Route("/GetSMSesApps")]
        [HttpGet]
        public SMSMessages GetSMSesApps(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql =
                @"
SELECT      [key],  tonumber, message, CAST(timesent AS datetime) as timesent, timedelivered, statusdescription, 'Out' as In_OUT
into #r1
FROM            SendLog
WHERE        (tonumber LIKE N'%" + Search + @"%')
ORDER BY CAST(timesent AS datetime) DESC

insert into #r1
SELECT        [Key], fromnumber, message, CAST(timereceived AS datetime) as timereceived,'' as timedelivered,'' as  statusdescription, 'In' as In_OUT
FROM            RecvLog
WHERE        (fromnumber LIKE N'%" + Search + @"%')

Select [key],  tonumber, message, timesent, timedelivered, statusdescription,  In_OUT
from #r1
ORDER BY CAST(timesent AS datetime) DESC


drop table #r1


";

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


            SMSMessages userList = new SMSMessages();
            List<SMSMessage> _SMSMessage = new List<SMSMessage>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    SMSMessage users = new SMSMessage();
                    users.KeyID = dt.Rows[i]["Key"].ToString();

                    users.Message = dt.Rows[i]["Message"].ToString();
                    if (dt.Rows[i]["Message"].ToString().Length > 55)
                    {
                        Shortmsg = dt.Rows[i]["Message"].ToString().Substring(0, 55) + "...";
                    }
                    else
                    {
                        Shortmsg = dt.Rows[i]["Message"].ToString();
                    }

                    users.MessageShort = Shortmsg;
                    users.CellNumber = dt.Rows[i]["tonumber"].ToString();
                    users.DateSend = dt.Rows[i]["timesent"].ToString();
                    users.DateDelivred = dt.Rows[i]["timedelivered"].ToString();

                    users.Status = dt.Rows[i]["statusdescription"].ToString();
                    users.In_Out = dt.Rows[i]["In_OUT"].ToString();
                    _SMSMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.SMSMessage = _SMSMessage;
            userList.perPage = perPage;


            return userList;



        }

        [Route("/GetConversations")]
        [HttpGet]
        public Conversations GetConversations(Int32 Page, Int32 perPage, string UserName, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql =
                @"SELECT  WhatsAppMsges.Conversation, Conversations.ToCell, case when ConversationRead.ReadDate is null then 1 else 0 end as [Read], WhatsAppMsges.DateSend, Conversations.Status
into #r1
FROM            TeamAccess INNER JOIN
                         Teams ON TeamAccess.TeamID = Teams.TeamID INNER JOIN
                         WhatsAppMsges INNER JOIN
                         Conversations ON WhatsAppMsges.Conversation = Conversations.ConversationID INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID ON Teams.TeamID = ConversationLink.TeamUserLink LEFT OUTER JOIN
                         ConversationRead ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.ToCell like '%" + Search + @"%') AND (WhatsAppMsges.Conversation like '%" + Search + @"%') AND (Conversations.Meta = 0)

insert into #r1
SELECT        WhatsAppMsges.Conversation, Conversations.ToCell, CASE WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, Conversations.Status
FROM            WhatsAppMsges INNER JOIN
                         Conversations ON WhatsAppMsges.Conversation = Conversations.ConversationID INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID INNER JOIN
                         PWords ON ConversationLink.TeamUserLink = PWords.PName LEFT OUTER JOIN
                         ConversationRead ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"') AND (Conversations.ToCell like '%" + Search + @"%') AND (WhatsAppMsges.Conversation like '%" + Search + @"%') AND (Conversations.Meta = 0)

Select Conversation, ToCell, SUM([Read]) as UnRead, Status
From #r1
Group by Conversation, ToCell, Status
Order by MAX(DateSend) Desc

drop table #r1";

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


            Conversations userList = new Conversations();
            List<Conversation> _WhatsAppMessage = new List<Conversation>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Conversation users = new Conversation();
                    users.ConversationID = dt.Rows[i]["Conversation"].ToString();
                    users.CellNumber = dt.Rows[i]["ToCell"].ToString();
                    users.UnRead = Convert.ToInt32(dt.Rows[i]["UnRead"].ToString());
                    users.Status = dt.Rows[i]["Status"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Conversation = _WhatsAppMessage;
            userList.perPage = perPage;


            return userList;



        }

        [Route("/GetConversationsNew")]
        [HttpGet]
        public Conversations GetConversationsNew( string UserName)
        {
            
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql =
                @"SELECT  WhatsAppMsges.Conversation, Conversations.ToCell, case when ConversationRead.ReadDate is null then 1 else 0 end as [Read], WhatsAppMsges.DateSend, Conversations.Status
into #r1
FROM            TeamAccess INNER JOIN
                         Teams ON TeamAccess.TeamID = Teams.TeamID INNER JOIN
                         WhatsAppMsges INNER JOIN
                         Conversations ON WhatsAppMsges.Conversation = Conversations.ConversationID INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID ON Teams.TeamID = ConversationLink.TeamUserLink LEFT OUTER JOIN
                         ConversationRead ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.Meta = 0)

insert into #r1
SELECT        WhatsAppMsges.Conversation, Conversations.ToCell, CASE WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, Conversations.Status
FROM            WhatsAppMsges INNER JOIN
                         Conversations ON WhatsAppMsges.Conversation = Conversations.ConversationID INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID INNER JOIN
                         PWords ON ConversationLink.TeamUserLink = PWords.PName LEFT OUTER JOIN
                         ConversationRead ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"')  AND (Conversations.Meta = 0)

Select Conversation, ToCell, SUM([Read]) as UnRead, Status
From #r1
Group by Conversation, ToCell, Status
Order by MAX(DateSend) Desc

drop table #r1";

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


            Conversations userList = new Conversations();
            List<Conversation> _WhatsAppMessage = new List<Conversation>();
            
             foreach(DataRow row in dt.Rows)
            {
                string Shortmsg;
                Conversation users = new Conversation();
                users.ConversationID = row["Conversation"].ToString();
                users.CellNumber = row["ToCell"].ToString();
                users.UnRead = Convert.ToInt32(row["UnRead"].ToString());
                users.Status = row["Status"].ToString();


                _WhatsAppMessage.Add(users);
            }
            
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = 0;
            userList.page = 0;
            userList.Conversation = _WhatsAppMessage;
            userList.perPage = 0;


            return userList;



        }

        [Route("/GetFailedStatements")]
        [HttpGet]
        public FailedStatements GetFailedStatements(Int32 Page, Int32 perPage)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql =
                @"SELECT  ID, AccountID, HasWhatsApp, HasEmail, Date
FROM            FailedStatements";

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


            FailedStatements userList = new FailedStatements();
            List<Faluere> _WhatsAppMessage = new List<Faluere>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Faluere users = new Faluere();
                    users.FalureID = dt.Rows[i]["ID"].ToString();
                    users.AccountID = dt.Rows[i]["AccountID"].ToString();
                    users.FDateTime = dt.Rows[i]["Date"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Faluere = _WhatsAppMessage;
            userList.perPage = perPage;


            return userList;



        }

        [Route("/GetFailedStatementsAll")]
        [HttpGet]
        public List<Faluere> GetFailedStatementsAll()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql =
                @"SELECT        ID, AccountID, HasWhatsApp, HasEmail, Date
FROM            FailedStatements
WHERE        (Date >= DATEADD(day, - 15, GETDATE()))";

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



            List<Faluere> _WhatsAppMessage = new List<Faluere>();

            foreach (DataRow dr in dt.Rows)
            {
                string Shortmsg;
                Faluere users = new Faluere();
                users.FalureID = dr["ID"].ToString();
                users.AccountID = dr["AccountID"].ToString();
                users.FDateTime = dr["Date"].ToString();


                _WhatsAppMessage.Add(users);
            }




            return _WhatsAppMessage;



        }


        [Route("/GetConversationsNew1")]
        [HttpGet]
        public async Task<List<Conversations>> GetConversationsNew1(Int32 Page, Int32 perPage, string UserName, string? Search, string? Closed)
        {
            cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            await _ChalenoreFinance.UpdateClient();
            string ssql = "";
            if(Search != null)
            {
                if (Search.Contains("User:"))
                {
                    Search = Search.Replace("User:", "");
                    ssql =
                      @"

SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast,
                          Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID inner join
						 ConversationsByUser On ConversationLink.ConversationID = ConversationsByUser.ConversationID
						 Where (ConversationsByUser.SendBy = '" + Search + @"' )  AND (Conversations.Meta = 0)

insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg with(nolock) ON ConversationLink.ConversationID = LastOutMsg.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID inner join
						 ConversationsByUser On ConversationLink.ConversationID = ConversationsByUser.ConversationID
						 Where (ConversationsByUser.SendBy = '" + Search + @"' )  AND (Conversations.Meta = 0)


Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSend) Desc

drop table #r1";
                }
                else
                {
                    if (Closed != null)
                    {
                        ssql =
                       @"SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast,
                          Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0) OR
                         (TeamAccess.UserID = '" + UserName + @"') AND (WhatsAppMsges.Conversation LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0)
insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg with(nolock) ON ConversationLink.ConversationID = LastOutMsg.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"')  AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0) OR
                         (PWords.PName = '" + UserName + @"') AND (WhatsAppMsges.Conversation LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0)

Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSend) Desc

drop table #r1";
                    }
                    else
                    {
                        ssql =

                        @"SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0) OR
                         (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (WhatsAppMsges.Conversation LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0)
insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg with(nolock) ON ConversationLink.ConversationID = LastOutMsg.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0) OR
                         (PWords.PName = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (WhatsAppMsges.Conversation LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0)

Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSend) Desc

drop table #r1";
                    }

                }
            }
            else
            {
                if (Closed != null)
                {
                    ssql =
                   @"SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast,
                          Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0) OR
                         (TeamAccess.UserID = '" + UserName + @"') AND (WhatsAppMsges.Conversation LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0)
insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg with(nolock) ON ConversationLink.ConversationID = LastOutMsg.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"')  AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0) OR
                         (PWords.PName = '" + UserName + @"') AND (WhatsAppMsges.Conversation LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0)

Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSend) Desc

drop table #r1";
                }
                else
                {
                    ssql =

                    @"SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0) OR
                         (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (WhatsAppMsges.Conversation LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0)
insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges.DateSend, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg.DateSend, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg with(nolock) ON ConversationLink.ConversationID = LastOutMsg.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges with(nolock) ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0) OR
                         (PWords.PName = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (WhatsAppMsges.Conversation LIKE '%" + Search + @"%')  AND (Conversations.Meta = 0) 

Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSend) Desc

drop table #r1";
                }

            }



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.CommandTimeout = 0;
                da.SelectCommand = cmd;
                dt.Clear();
                da.Fill(dt);


            }


            List<Conversations> userListList = new List<Conversations>();
            Conversations userList = new Conversations();
            List<Conversation> _WhatsAppMessage = new List<Conversation>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Conversation users = new Conversation();
                    users.ConversationID = dt.Rows[i]["Conversation"].ToString();
                    users.CellNumber = dt.Rows[i]["ToCell"].ToString();
                    users.UnRead = Convert.ToInt32(dt.Rows[i]["UnRead"].ToString());
                    users.Status = dt.Rows[i]["Status"].ToString();
                    if (dt.Rows[i]["ClosedBy"].ToString() != null)
                    {
                        users.ClosedBy = dt.Rows[i]["ClosedBy"].ToString();
                    }
                    if (dt.Rows[i]["DateClosed"].ToString() != null)
                    {
                        users.ClosedDate = dt.Rows[i]["DateClosed"].ToString();
                    }

                    users.Avatar = dt.Rows[i]["Avatar"].ToString();
                    users.CustomerName = dt.Rows[i]["ClientName"].ToString();
                    users.CustomerAccountID = dt.Rows[i]["ClientAcc"].ToString();

                    //users.CustomerName = await _ChalenoreFinance.GetClient(dt.Rows[i]["ToCell"].ToString(),"Name","");
                    //users.CustomerAccountID = await _ChalenoreFinance.GetClient(dt.Rows[i]["ToCell"].ToString(),"AccountNo","");
                    users.Team = "Team:" + dt.Rows[i]["TeamName"].ToString();
                    users.Active = dt.Rows[i]["Active"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Conversation = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetConversationsNewMeta")]
        [HttpGet]
        public async Task<List<Conversations>> GetConversationsNewMeta(Int32 Page, Int32 perPage, string UserName, string? Search, string? Closed)
        {
            cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            await _ChalenoreFinance.UpdateClient();
            string ssql = "";
            if (Search != null)
            {
                if (Search.Contains("User:"))
                {
                    Search = Search.Replace("User:", "");
                    ssql =
                      @"

SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast,
                          Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg_Meta with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg_Meta.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID inner join
						 ConversationsByUser On ConversationLink.ConversationID = ConversationsByUser.ConversationID
						 Where (ConversationsByUser.SendBy = '" + Search + @"' ) AND (Conversations.Meta = 1)

insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg_Meta with(nolock) ON ConversationLink.ConversationID = LastOutMsg_Meta.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID inner join
						 ConversationsByUser On ConversationLink.ConversationID = ConversationsByUser.ConversationID
						 Where (ConversationsByUser.SendBy = '" + Search + @"' ) AND (Conversations.Meta = 1)


Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSendReceipt) Desc

drop table #r1";
                }
                else
                {
                    if (Closed != null)
                    {
                        ssql =
                       @"SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast,
                          Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg_Meta with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg_Meta.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.ToCell LIKE '%" + Search + @"%') AND (Conversations.Meta = 1)
insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg_Meta with(nolock) ON ConversationLink.ConversationID = LastOutMsg_Meta.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"')  AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 1)

Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSendReceipt) Desc

drop table #r1";
                    }
                    else
                    {
                        ssql =

                        @"SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg_Meta with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg_Meta.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 1) 
insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg_Meta with(nolock) ON ConversationLink.ConversationID = LastOutMsg_Meta.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 1) 

Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSendReceipt) Desc

drop table #r1";
                    }

                }
            }
            else
            {
                if (Closed != null)
                {
                    ssql =
                   @"SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast,
                          Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg_Meta with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg_Meta.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 1) 
insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg_Meta with(nolock) ON ConversationLink.ConversationID = LastOutMsg_Meta.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"')  AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 1) 

Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSendReceipt) Desc

drop table #r1";
                }
                else
                {
                    ssql =

                    @"SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
INTO              [#r1]
FROM            LastOutMsg_Meta with(nolock) RIGHT OUTER JOIN
                         ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         TeamAccess with(nolock) INNER JOIN
                         Teams with(nolock) ON TeamAccess.TeamID = Teams.TeamID ON ConversationLink.TeamUserLink = Teams.TeamID ON LastOutMsg_Meta.Conversation = ConversationLink.ConversationID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 1) 
insert into #r1
SELECT        Conversations.ConversationID, Conversations.ToCell, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN ConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], WhatsAppMsges_Meta.DateSendReceipt, 
                         Conversations.Status, Conversations.ClosedBy, Conversations.DateClosed, CASE WHEN InOut = 'IN' THEN 'C' ELSE 'C' END AS Avatar, Teams.TeamName, DATEDIFF(minute, LastOutMsg_Meta.DateSendReceipt, GETDATE()) AS Minlast, Conversations.ClientName, Conversations.ClientAcc
FROM            ConversationLink with(nolock) INNER JOIN
                         Conversations with(nolock) ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords with(nolock) ON ConversationLink.TeamUserLink = PWords.PName INNER JOIN
                         ConversationLink AS ConversationLink_1 with(nolock) ON ConversationLink.ConversationID = ConversationLink_1.ConversationID LEFT OUTER JOIN
                         LastOutMsg_Meta with(nolock) ON ConversationLink.ConversationID = LastOutMsg_Meta.Conversation LEFT OUTER JOIN
                         Teams with(nolock) ON ConversationLink_1.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         WhatsAppMsges_Meta with(nolock) ON Conversations.ConversationID = WhatsAppMsges_Meta.Conversation LEFT OUTER JOIN
                         ConversationRead with(nolock) ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"') AND (Conversations.Status = 'Open') AND (Conversations.ToCell LIKE '%" + Search + @"%')  AND (Conversations.Meta = 1) 

Select ConversationID as Conversation, ClientName, ClientAcc, ToCell, SUM([Read]) as UnRead, Status, ClosedBy, DateClosed,Avatar, MAX(TeamName) as TeamName, Minlast, case when Minlast is null then 'No'  else 'Yes' end as Active
From #r1
Group by ConversationID, ToCell, Status, Avatar, Minlast, ClientName, ClientAcc, ClosedBy, DateClosed
Order by MAX(DateSendReceipt) Desc

drop table #r1";
                }

            }



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.CommandTimeout = 0;
                da.SelectCommand = cmd;
                dt.Clear();
                da.Fill(dt);


            }


            List<Conversations> userListList = new List<Conversations>();
            Conversations userList = new Conversations();
            List<Conversation> _WhatsAppMessage = new List<Conversation>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Conversation users = new Conversation();
                    users.ConversationID = dt.Rows[i]["Conversation"].ToString();
                    users.CellNumber = dt.Rows[i]["ToCell"].ToString();
                    users.UnRead = Convert.ToInt32(dt.Rows[i]["UnRead"].ToString());
                    users.Status = dt.Rows[i]["Status"].ToString();
                    if (dt.Rows[i]["ClosedBy"].ToString() != null)
                    {
                        users.ClosedBy = dt.Rows[i]["ClosedBy"].ToString();
                    }
                    if (dt.Rows[i]["DateClosed"].ToString() != null)
                    {
                        users.ClosedDate = dt.Rows[i]["DateClosed"].ToString();
                    }

                    users.Avatar = dt.Rows[i]["Avatar"].ToString();
                    users.CustomerName = dt.Rows[i]["ClientName"].ToString();
                    users.CustomerAccountID = dt.Rows[i]["ClientAcc"].ToString();

                    //users.CustomerName = await _ChalenoreFinance.GetClient(dt.Rows[i]["ToCell"].ToString(),"Name","");
                    //users.CustomerAccountID = await _ChalenoreFinance.GetClient(dt.Rows[i]["ToCell"].ToString(),"AccountNo","");
                    users.Team = "Team:" + dt.Rows[i]["TeamName"].ToString();
                    users.Active = dt.Rows[i]["Active"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Conversation = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetConversationsNewMetaOptimized")]
        [HttpGet]
        public async Task<List<Conversations>> GetConversationsNewMetaOptimized(string UserName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();

            // OPTIONAL: If this update is slow, consider moving it to a background job or 
            // only running it when a specific client is opened, rather than on every list load.
            // await _ChalenoreFinance.UpdateClient(); 

            string ssql = @"-- 1. Create the Temp Table (Keep it simple)
IF OBJECT_ID('tempdb..#MyConvs') IS NOT NULL DROP TABLE #MyConvs;

SELECT 
    C.ConversationID, 
    CAST(C.ToCell AS VARCHAR(25)) as ToCell,
    C.ClientName, 
    C.ClientAcc, 
    C.Status, 
    C.ClosedBy, 
    C.DateClosed,
    T.TeamName
INTO #MyConvs
FROM Conversations C
INNER JOIN ConversationLink CL ON C.ConversationID = CL.ConversationID
LEFT JOIN TeamAccess TA ON CL.TeamUserLink = TA.TeamID
LEFT JOIN Teams T ON CL.TeamUserLink = T.TeamID
WHERE C.Meta = 1
  AND (TA.UserID = @UserName OR CL.TeamUserLink = @UserName);

CREATE CLUSTERED INDEX IX_Temp_ConvID ON #MyConvs(ConversationID);

-- 2. Message Stats (No changes needed here)
IF OBJECT_ID('tempdb..#MsgStats') IS NOT NULL DROP TABLE #MsgStats;

SELECT 
    WM.Conversation,
    MAX(WM.DateSendReceipt) as MaxDateSend,
    COUNT(CASE WHEN CR.ReadDate IS NULL AND WM.DateSendReceipt IS NOT NULL THEN 1 END) as UnRead
INTO #MsgStats
FROM WhatsAppMsges_Meta WM WITH (NOLOCK)
LEFT JOIN ConversationRead CR ON WM.WhatsAppID = CR.WhatsAppID AND CR.UserID = @UserName
WHERE WM.Conversation IN (SELECT ConversationID FROM #MyConvs)
GROUP BY WM.Conversation;

CREATE CLUSTERED INDEX IX_Temp_MsgConv ON #MsgStats(Conversation);

-- 3. Final Result with CTE to handle the ""Clean"" logic properly
;WITH CleanedConvs AS (
    SELECT *,
        -- If it starts with 27, take everything from the 3rd character onwards
        CASE WHEN ToCell LIKE '27%' THEN SUBSTRING(ToCell, 3, 20) 
             ELSE ToCell END as JoinCell
    FROM #MyConvs
),
CleanedData AS (
    SELECT 
        -- If it starts with 0, take everything from the 2nd character onwards
        CASE WHEN Cell LIKE '0%' THEN SUBSTRING(CAST(Cell AS VARCHAR(25)), 2, 20) 
             ELSE CAST(Cell AS VARCHAR(25)) END as CleanDataCell,
        -- Do the same for Home Tel
        CASE WHEN Tel_Home LIKE '0%' THEN SUBSTRING(CAST(Tel_Home AS VARCHAR(25)), 2, 20) 
             ELSE CAST(Tel_Home AS VARCHAR(25)) END as CleanDataTel,
        Acc, [Name], Surname
    FROM [dbo].[data]
    WHERE (Cell IS NOT NULL AND Cell <> '') OR (Tel_Home IS NOT NULL AND Tel_Home <> '')
)
SELECT 
    C.ConversationID,
    C.ToCell,
    COALESCE(D1.[Name], D2.[Name], C.ClientName) as ClientName,
    CAST(COALESCE(D1.Acc, D2.Acc, TRY_CAST(C.ClientAcc AS INT)) AS VARCHAR(20)) as ClientAcc,
    C.Status,
    C.ClosedBy,
    C.DateClosed,
    C.TeamName,
    ISNULL(MS.UnRead, 0) as UnRead,
    MS.MaxDateSend,
    CASE WHEN C.DateClosed IS NULL THEN 'No' ELSE 'Yes' END as Active
FROM CleanedConvs C
LEFT JOIN #MsgStats MS ON C.ConversationID = MS.Conversation
-- Lookup 1: Match on Mobile
LEFT JOIN (
    SELECT *, ROW_NUMBER() OVER(PARTITION BY CleanDataCell ORDER BY Acc DESC) as RN 
    FROM CleanedData 
    WHERE CleanDataCell <> ''
) D1 ON C.JoinCell = D1.CleanDataCell AND D1.RN = 1
-- Lookup 2: Match on Home Tel
LEFT JOIN (
    SELECT *, ROW_NUMBER() OVER(PARTITION BY CleanDataTel ORDER BY Acc DESC) as RN 
    FROM CleanedData 
    WHERE CleanDataTel <> ''
) D2 ON C.JoinCell = D2.CleanDataTel AND D2.RN = 1 AND D1.Acc IS NULL

ORDER BY MS.MaxDateSend DESC;;
            ";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                // Parameterize the query to prevent SQL injection and help caching plan
                cmd.Parameters.Add("@UserName", SqlDbType.NVarChar).Value = UserName;

                // Increase timeout just in case, though this query should be sub-second now
                cmd.CommandTimeout = 60;

                da.SelectCommand = cmd;
                dt.Clear();
                da.Fill(dt);
            }

            // Map the results to your object model
            List<Conversations> userListList = new List<Conversations>();
            Conversations userList = new Conversations();
            List<Conversation> _WhatsAppMessage = new List<Conversation>();

            foreach (DataRow row in dt.Rows)
            {
                try
                {
                    Conversation users = new Conversation();
                    users.ConversationID = row["ConversationID"].ToString();
                    users.CellNumber = row["ToCell"].ToString();

                    // Safe conversion for integers
                    int unread = 0;
                    int.TryParse(row["UnRead"].ToString(), out unread);
                    users.UnRead = unread;

                    users.Status = row["Status"].ToString();
                    users.ClosedBy = row["ClosedBy"].ToString();
                    users.ClosedDate = row["DateClosed"].ToString();

                    // Determine Avatar based on In/Out logic if needed, 
                    // or default to 'C' as per your original query
                    users.Avatar = "C";

                    users.CustomerName = row["ClientName"].ToString();
                    users.CustomerAccountID = row["ClientAcc"].ToString();
                    users.Team = "Team:" + row["TeamName"].ToString();

                    // Directly use the SQL calculated value, avoiding the slow separate call
                    users.Active = row["Active"].ToString();

                    _WhatsAppMessage.Add(users);
                }
                catch
                {
                    // Consider logging error here if needed
                }
            }

            // Return the full list to Blazor. 
            // Note: Since we aren't paginating in SQL anymore, we return everything.
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = 1;
            userList.page = 1;
            userList.Conversation = _WhatsAppMessage;
            userList.perPage = dt.Rows.Count; // Return count of all rows

            userListList.Add(userList);

            return userListList;
        }

        [Route("/GetConversationsMsges")]
        [HttpGet]
        public async Task<List<ConversationMsges>> GetConversationsMsges(string UserName, string ConversationID)
        {
            try
            {


                clsDatabase _db = new clsDatabase();
                SqlCommand cmd = new SqlCommand();
                DataSet ds = new DataSet();
                DataTable dt = new DataTable();
                string ssql = "";

                ssql =
                    @"SELECT        Conversations.ConversationID, Conversations.ToCell, case when WhatsAppMsges.msgType = 'image' then 'Image'
		When WhatsAppMsges.msgType = 'document' then 'Document:' + WhatsAppMsges.File_Name
		when WhatsAppMsges.msgType = 'text' then WhatsAppMsges.Message end as Message, WhatsAppMsges.DateSend, WhatsAppMsges.InOut, ConversationLink.TeamUserLink,
case When InOut = 'IN' then ''
when NOT(DateRead is NULL) AND InOut = 'OUT'  then 'Read' 
	When NOT(DateDelivred is NULL) then 'Delivered' Else 'Sending' end as Status, case when InOut = 'IN' then 'Client' else SendBy end As SendBy, WhatsAppMsges.WhatsAppID, case when InOut = 'IN' then 'C' else SUBSTRING(SendBy, 1, 2) END as Avatar,
	WhatsAppMsges.MsgType, WhatsAppMsges.FileName as Url, 
	case when WhatsAppMsges.msgType = 'image' then ''
		When WhatsAppMsges.msgType = 'document' then 'https://smswizard.challenorfinance.co.za/images/icons/pdf.png'
		when WhatsAppMsges.msgType = 'text' then '' end as icon,
		WhatsAppMsges.QuotedMsg as Quoted
into #r1
FROM            TeamAccess INNER JOIN
                         Teams ON TeamAccess.TeamID = Teams.TeamID INNER JOIN
                         WhatsAppMsges INNER JOIN
                         Conversations ON WhatsAppMsges.Conversation = Conversations.ConversationID INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID ON Teams.TeamID = ConversationLink.TeamUserLink LEFT OUTER JOIN
                         ConversationRead ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.ConversationID = '" + ConversationID + @"')

insert into #r1
SELECT       Conversations.ConversationID, Conversations.ToCell, case when WhatsAppMsges.msgType = 'image' then 'Image'
		When WhatsAppMsges.msgType = 'document' then 'Document:' + WhatsAppMsges.File_Name
		when WhatsAppMsges.msgType = 'text' then WhatsAppMsges.Message end as Message, WhatsAppMsges.DateSend, WhatsAppMsges.InOut, ConversationLink.TeamUserLink,
case When InOut = 'IN' then ''
when NOT(DateRead is NULL) AND InOut = 'OUT'  then 'Read' 
	When NOT(DateDelivred is NULL) then 'Delivered' Else 'Sending' end as Status, case when InOut = 'IN' then 'Client' else SendBy end As SendBy, WhatsAppMsges.WhatsAppID, case when InOut = 'IN' then 'C' else SUBSTRING(SendBy, 1, 2) END as Avatar,
	WhatsAppMsges.MsgType, WhatsAppMsges.FileName as Url, 
	case when WhatsAppMsges.msgType = 'image' then ''
		When WhatsAppMsges.msgType = 'document' then 'https://smswizard.challenorfinance.co.za/images/icons/pdf.png'
		when WhatsAppMsges.msgType = 'text' then '' end as icon,
		WhatsAppMsges.QuotedMsg as Quoted
FROM            WhatsAppMsges INNER JOIN
                         Conversations ON WhatsAppMsges.Conversation = Conversations.ConversationID INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID INNER JOIN
                         PWords ON ConversationLink.TeamUserLink = PWords.PName LEFT OUTER JOIN
                         ConversationRead ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"') AND (Conversations.ConversationID = '" + ConversationID + @"')


Select *
From #r1
Order by DateSend

drop table #r1";

                SqlDataAdapter da = new SqlDataAdapter();
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    connection.Open();
                    cmd.Connection = connection;
                    cmd.CommandText = ssql;
                    da.SelectCommand = cmd;
                    da.Fill(ds);

                    dt = ds.Tables[0];
                }



                List<ConversationMsges> userList = new List<ConversationMsges>();
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    ConversationMsges users = new ConversationMsges();
                    users.ConversationID = dt.Rows[i]["ConversationID"].ToString();
                    users.CellNumber = dt.Rows[i]["ToCell"].ToString();
                    users.Message = dt.Rows[i]["Message"].ToString();
                    users.DateSend = dt.Rows[i]["DateSend"].ToString();
                    users.InOut = dt.Rows[i]["InOut"].ToString();
                    users.Status = dt.Rows[i]["Status"].ToString();
                    users.WhatsAppID = dt.Rows[i]["WhatsAppID"].ToString();
                    users.Name = dt.Rows[i]["SendBy"].ToString();
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();

                    users.Url = dt.Rows[i]["Url"].ToString();
                    users.icon = dt.Rows[i]["icon"].ToString();
                    users.MsgType = dt.Rows[i]["MsgType"].ToString();
                    if (dt.Rows[i]["InOut"].ToString() == "OUT")
                    {
                        users.Pic = "pic01";
                    }
                    else
                    {
                        users.Pic = "";
                    }

                    users.Id = dt.Rows[i]["WhatsAppID"].ToString();
                    users.Quoted = dt.Rows[i]["Quoted"].ToString();
                    userList.Add(users);


                }
                cls_ChalenoreFinance cls_ChalenoreFinance = new cls_ChalenoreFinance();
                await cls_ChalenoreFinance.MarkRead(ConversationID, UserName);
                await cls_ChalenoreFinance.MarkReadUser(ConversationID, UserName);
                return userList;
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLogREST(ex.Message);
                return null;
            }

        }

        [Route("/GetConversationsMsgesMeta")]
        [HttpGet]
        public async Task<List<ConversationMsges>> GetConversationsMsgesMeta(string UserName, string ConversationID)
        {
            try
            {


                clsDatabase _db = new clsDatabase();
                SqlCommand cmd = new SqlCommand();
                DataSet ds = new DataSet();
                DataTable dt = new DataTable();
                string ssql = "";

                ssql =
                    @"SELECT        Conversations.ConversationID, Conversations.ToCell, case when WhatsAppMsges_Meta.msgType = 'image' then 'Image'
		When WhatsAppMsges_Meta.msgType = 'document' then 'Document:' + WhatsAppMsges_Meta.File_Name
		when WhatsAppMsges_Meta.msgType = 'text' then WhatsAppMsges_Meta.Message end as Message, WhatsAppMsges_Meta.DateSendReceipt, WhatsAppMsges_Meta.InOut, ConversationLink.TeamUserLink,
case When InOut = 'IN' then ''
when NOT(DateRead is NULL) AND InOut = 'OUT'  then 'Read' 
	When NOT(DateDelivred is NULL) then 'Delivered' Else 'Sending' end as Status, case when InOut = 'IN' then 'Client' else SendBy end As SendBy, WhatsAppMsges_Meta.WhatsAppID, case when InOut = 'IN' then 'C' else SUBSTRING(SendBy, 1, 2) END as Avatar,
	WhatsAppMsges_Meta.MsgType, WhatsAppMsges_Meta.FileName as Url, 
	case when WhatsAppMsges_Meta.msgType = 'image' then ''
		When WhatsAppMsges_Meta.msgType = 'document' then 'https://smswizard.challenorfinance.co.za/images/icons/pdf.png'
		when WhatsAppMsges_Meta.msgType = 'text' then '' end as icon,
		WhatsAppMsges_Meta.QuotedMsg as Quoted
into #r1
FROM            TeamAccess INNER JOIN
                         Teams ON TeamAccess.TeamID = Teams.TeamID INNER JOIN
                         WhatsAppMsges_Meta INNER JOIN
                         Conversations ON WhatsAppMsges_Meta.Conversation = Conversations.ConversationID INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID ON Teams.TeamID = ConversationLink.TeamUserLink LEFT OUTER JOIN
                         ConversationRead ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.ConversationID = '" + ConversationID + @"')

insert into #r1
SELECT       Conversations.ConversationID, Conversations.ToCell, case when WhatsAppMsges_Meta.msgType = 'image' then 'Image'
		When WhatsAppMsges_Meta.msgType = 'document' then 'Document:' + WhatsAppMsges_Meta.File_Name
		when WhatsAppMsges_Meta.msgType = 'text' then WhatsAppMsges_Meta.Message end as Message, WhatsAppMsges_Meta.DateSendReceipt, WhatsAppMsges_Meta.InOut, ConversationLink.TeamUserLink,
case When InOut = 'IN' then ''
when NOT(DateRead is NULL) AND InOut = 'OUT'  then 'Read' 
	When NOT(DateDelivred is NULL) then 'Delivered' Else 'Sending' end as Status, case when InOut = 'IN' then 'Client' else SendBy end As SendBy, WhatsAppMsges_Meta.WhatsAppID, case when InOut = 'IN' then 'C' else SUBSTRING(SendBy, 1, 2) END as Avatar,
	WhatsAppMsges_Meta.MsgType, WhatsAppMsges_Meta.FileName as Url, 
	case when WhatsAppMsges_Meta.msgType = 'image' then ''
		When WhatsAppMsges_Meta.msgType = 'document' then 'https://smswizard.challenorfinance.co.za/images/icons/pdf.png'
		when WhatsAppMsges_Meta.msgType = 'text' then '' end as icon,
		WhatsAppMsges_Meta.QuotedMsg as Quoted
FROM            WhatsAppMsges_Meta INNER JOIN
                         Conversations ON WhatsAppMsges_Meta.Conversation = Conversations.ConversationID INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID INNER JOIN
                         PWords ON ConversationLink.TeamUserLink = PWords.PName LEFT OUTER JOIN
                         ConversationRead ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges_Meta.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (PWords.PName = '" + UserName + @"') AND (Conversations.ConversationID = '" + ConversationID + @"')


Select *
From #r1
Order by DateSendReceipt

drop table #r1";

                SqlDataAdapter da = new SqlDataAdapter();
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    connection.Open();
                    cmd.Connection = connection;
                    cmd.CommandText = ssql;
                    da.SelectCommand = cmd;
                    da.Fill(ds);

                    dt = ds.Tables[0];
                }



                List<ConversationMsges> userList = new List<ConversationMsges>();
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    ConversationMsges users = new ConversationMsges();
                    users.ConversationID = dt.Rows[i]["ConversationID"].ToString();
                    users.CellNumber = dt.Rows[i]["ToCell"].ToString();
                    users.Message = dt.Rows[i]["Message"].ToString();
                    users.DateSend = dt.Rows[i]["DateSendReceipt"].ToString();
                    users.InOut = dt.Rows[i]["InOut"].ToString();
                    users.Status = dt.Rows[i]["Status"].ToString();
                    users.WhatsAppID = dt.Rows[i]["WhatsAppID"].ToString();
                    users.Name = dt.Rows[i]["SendBy"].ToString();
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();

                    users.Url = dt.Rows[i]["Url"].ToString();
                    users.icon = dt.Rows[i]["icon"].ToString();
                    users.MsgType = dt.Rows[i]["MsgType"].ToString();
                    if (dt.Rows[i]["InOut"].ToString() == "OUT")
                    {
                        users.Pic = "pic01";
                    }
                    else
                    {
                        users.Pic = "";
                    }

                    users.Id = dt.Rows[i]["WhatsAppID"].ToString();
                    users.Quoted = dt.Rows[i]["Quoted"].ToString();
                    userList.Add(users);


                }
                cls_ChalenoreFinance cls_ChalenoreFinance = new cls_ChalenoreFinance();
                await cls_ChalenoreFinance.MarkRead(ConversationID, UserName);
                await cls_ChalenoreFinance.MarkReadUser(ConversationID, UserName);
                return userList;
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLogREST(ex.Message);
                return null;
            }

        }


        [Route("/GetTeams")]
        [HttpGet]
        public async Task<List<Teams>> GetTeams(Int32 Page, Int32 perPage)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        TeamID, TeamName, Email, Email2, SalesCode
FROM            Teams";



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


            List<Teams> userListList = new List<Teams>();
            Teams userList = new Teams();
            List<Team> _WhatsAppMessage = new List<Team>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Team users = new Team();
                    users.TeamID = dt.Rows[i]["TeamID"].ToString();
                    users.Name = dt.Rows[i]["TeamName"].ToString();
                    users.Email = dt.Rows[i]["Email"].ToString();
                    users.Email2 = dt.Rows[i]["Email2"].ToString();
                    users.SalesCode = dt.Rows[i]["SalesCode"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Team = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetTeamEmails")]
        [HttpGet]
        public async Task<List<TeamEmails>> GetTeamEmails(string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        EmailAddress
FROM            TeamsEmail
WHERE        (teamID = @TeamID)";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = TeamID;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }


            List<TeamEmails> EmailList = new List<TeamEmails>();
           
            foreach (DataRow row in dt.Rows)
            {
                try
                {
                    string Shortmsg;
                    TeamEmails email = new TeamEmails();
                    email.Email = row[0].ToString();


                    EmailList.Add(email);
                }
                catch
                {

                }





            }
           
            return EmailList;



        }

        [Route("/GetTeamUsers")]
        [HttpGet]
        public async Task<List<TeamUsers>> GetTeamUsers(string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT DISTINCT Teams.TeamID, TeamAccess.UserID, MIN(DISTINCT CASE WHEN PWords.PName IS NULL THEN 'User' ELSE 'Manager' END) AS Manager
FROM            Teams INNER JOIN
                         TeamAccess ON Teams.TeamID = TeamAccess.TeamID LEFT OUTER JOIN
                         TeamManages ON Teams.TeamID = TeamManages.TeamID LEFT OUTER JOIN
                         PWords ON TeamManages.UserID = PWords.PName AND TeamAccess.UserID = PWords.PName
GROUP BY Teams.TeamID, TeamAccess.UserID
Having        (Teams.TeamID = '" + TeamID + "')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<TeamUsers> userList = new List<TeamUsers>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                TeamUsers users = new TeamUsers();
                users.TeamID = dt.Rows[i]["TeamID"].ToString();
                users.Name = dt.Rows[i]["UserID"].ToString();
                users.Manager = dt.Rows[i]["Manager"].ToString();


                userList.Add(users);


            }

            return userList;


        }

        [Route("/GetChatBotOption")]
        [HttpGet]
        public List<ChatBotOption> GetChatBotOption()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT       Id, Triger as Menuoption, Team as TeamLink
FROM            ChatBot
where (OptionType = 'TeamConversation')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<ChatBotOption> userList = new List<ChatBotOption>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                ChatBotOption users = new ChatBotOption();
                users.BotID = dt.Rows[i]["Id"].ToString();
                users.MenuOption = dt.Rows[i]["Menuoption"].ToString();
                users.TeamLink = dt.Rows[i]["TeamLink"].ToString();

                userList.Add(users);


            }
            return userList;

        }

        [Route("/GetClients")]
        [HttpGet]
        public async Task<List<Clients>> GetClients(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        Acc AS [Account No], Name, ID_No AS [ID No], Cell AS [Cell No], Employer, SAccCode AS [Sales Person]
FROM            data
WHERE        (Acc LIKE '%" + Search + "%') OR (Name LIKE '%" + Search + "%') OR (ID_No LIKE '%" + Search + "%') OR (Cell LIKE '%" + Search + "%') OR (Employer LIKE '%" + Search + "%') OR (SAccCode LIKE '%" + Search + "%') OR (DealerCode LIKE '%" + Search + @"%')
GROUP BY Acc, Name, ID_No, Cell, Employer, SAccCode
ORDER BY [Account No] DESC";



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


            List<Clients> userListList = new List<Clients>();
            Clients userList = new Clients();
            List<Client> _WhatsAppMessage = new List<Client>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Client users = new Client();
                    users.Acc = dt.Rows[i]["Account No"].ToString();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.ID_No = dt.Rows[i]["ID No"].ToString();
                    users.Cell = dt.Rows[i]["Cell No"].ToString();
                    users.Employer = dt.Rows[i]["Employer"].ToString();
                    users.SAccCode = dt.Rows[i]["Sales Person"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Client = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetClient")]
        [HttpGet]
        public List<Client> GetClient(string AccountID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        Acc, Name, Postal_Address, Arrears, FirstInst, LastInst, Dealer, Goods, Bank_Type, Bank_Branch, Bank_Acc_No, DODate, Inst, Acc_Total, Now_Due, CrCtrlr, [Full First Name] as Full_First_Name, Surname, ID_No, Emp_No, Work_Address, 
                         Street_Address, Cell, Tel_Home, Tel_Work, Tel_Fax, Employer, Bureaux_Score, Date_Of_Score, Auth_No, GoodBad, SAccCode, BDay, Email, EasyPay, DealerCode
FROM            data
WHERE        (Acc = '" + AccountID + "')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<Client> userList = new List<Client>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Client _client = new Client();
                _client.Acc = dt.Rows[i]["Acc"].ToString();
                _client.Name = dt.Rows[i]["Name"].ToString();
                _client.Postal_Address = dt.Rows[i]["Postal_Address"].ToString();
                _client.Arrears = dt.Rows[i]["Arrears"].ToString();
                _client.FirstInst = dt.Rows[i]["FirstInst"].ToString();
                _client.LastInst = dt.Rows[i]["LastInst"].ToString();
                _client.Dealer = dt.Rows[i]["Dealer"].ToString();
                _client.Goods = dt.Rows[i]["Goods"].ToString();
                _client.Bank_Type = dt.Rows[i]["Bank_Type"].ToString();
                _client.Bank_Branch = dt.Rows[i]["Bank_Branch"].ToString();
                _client.Bank_Acc_No = dt.Rows[i]["Bank_Acc_No"].ToString();
                _client.DODate = dt.Rows[i]["DODate"].ToString();
                _client.Inst = dt.Rows[i]["Inst"].ToString();
                _client.Acc_Total = dt.Rows[i]["Acc_Total"].ToString();
                _client.Now_Due = dt.Rows[i]["Now_Due"].ToString();
                _client.CrCtrlr = dt.Rows[i]["CrCtrlr"].ToString();
                _client.Full_First_Name = dt.Rows[i]["Full_First_Name"].ToString();
                _client.Surname = dt.Rows[i]["Surname"].ToString();
                _client.ID_No = dt.Rows[i]["ID_No"].ToString();
                _client.Emp_No = dt.Rows[i]["Emp_No"].ToString();
                _client.Work_Address = dt.Rows[i]["Work_Address"].ToString();
                _client.Street_Address = dt.Rows[i]["Street_Address"].ToString();
                _client.Cell = dt.Rows[i]["Cell"].ToString();
                _client.Tel_Home = dt.Rows[i]["Tel_Home"].ToString();
                _client.Tel_Work = dt.Rows[i]["Tel_Work"].ToString();
                _client.Tel_Fax = dt.Rows[i]["Tel_Fax"].ToString();
                _client.Employer = dt.Rows[i]["Employer"].ToString();
                _client.Bureaux_Score = dt.Rows[i]["Bureaux_Score"].ToString();
                _client.Date_Of_Score = dt.Rows[i]["Date_Of_Score"].ToString();
                _client.Auth_No = dt.Rows[i]["Auth_No"].ToString();
                _client.GoodBad = dt.Rows[i]["GoodBad"].ToString();
                _client.SAccCode = dt.Rows[i]["SAccCode"].ToString();
                _client.BDay = dt.Rows[i]["BDay"].ToString();
                _client.Email = dt.Rows[i]["Email"].ToString();
                _client.EasyPay = dt.Rows[i]["EasyPay"].ToString();
                _client.DealerCode = dt.Rows[i]["DealerCode"].ToString();


                userList.Add(_client);


            }
            return userList;

        }

        [Route("/GetProfile")]
        [HttpGet]
        public List<Profile> GetProfile(string UserName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        PName, PWord, Email, CellNo
FROM            PWords
WHERE        (PName = '" + UserName + "')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<Profile> userList = new List<Profile>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Profile _client = new Profile();
                _client.Name = dt.Rows[i]["PName"].ToString();
                _client.Email = dt.Rows[i]["Email"].ToString();
                _client.CellNo = dt.Rows[i]["CellNo"].ToString();



                userList.Add(_client);


            }
            return userList;

        }

        [Route("/GetEmplyers")]
        [HttpGet]
        public async Task<List<Emplyers>> GetEmplyers(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        Contract AS [Contract No], Employer, Add1 AS Address, Add2 AS Address, Add3 AS Address, Add4 AS Address, Tel_No_Used AS [Tel No Used], Email AS [Email Address], Spoke_to AS [Spoke To], Designation, 
                         Spvsr_Name AS [Suppervisor Name]
FROM            Emplyers
WHERE        (Employer LIKE N'%" + Search + "%') OR (Contract LIKE N'%" + Search + "%')";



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


            List<Emplyers> userListList = new List<Emplyers>();
            Emplyers userList = new Emplyers();
            List<Emplyer> _WhatsAppMessage = new List<Emplyer>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Emplyer users = new Emplyer();
                    users.ContractNo = dt.Rows[i]["Contract No"].ToString();
                    users.Employer = dt.Rows[i]["Employer"].ToString();
                    users.Address = dt.Rows[i]["Address"].ToString();
                    users.Address1 = dt.Rows[i]["Address1"].ToString();
                    users.Address2 = dt.Rows[i]["Address2"].ToString();
                    users.Address3 = dt.Rows[i]["Address3"].ToString();
                    users.Tel_No_Used = dt.Rows[i]["Tel No Used"].ToString();
                    users.Email_Address = dt.Rows[i]["Email Address"].ToString();
                    users.Spoke_To = dt.Rows[i]["Spoke To"].ToString();
                    users.Designation = dt.Rows[i]["Designation"].ToString();
                    users.Suppervisor_Name = dt.Rows[i]["Suppervisor Name"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Emplyer = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetChatBotTemplates")]
        [HttpGet]
        public async Task<ChatBotTemps> GetChatBotTemplates(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        Id, Name, Template
FROM            WhatsappTemplates
WHERE        (Name LIKE '%" + Search + "%')";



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


            ChatBotTemps userListList = new ChatBotTemps();
            ChatBotTemps userList = new ChatBotTemps();
            List<ChatBotTemp> _WhatsAppMessage = new List<ChatBotTemp>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    ChatBotTemp users = new ChatBotTemp();
                    users.id = dt.Rows[i]["id"].ToString();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.Template = dt.Rows[i]["Template"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userListList.TotalCount = dt.Rows.Count;
            userListList.totalPages = (dt.Rows.Count / perPage);
            userListList.page = Page;
            userListList.ChatBotTemp = _WhatsAppMessage;
            userListList.perPage = perPage;



            return userListList;



        }

        [Route("/GetChatBotTemplate")]
        [HttpGet]
        public List<ChatBotTemp> GetChatBotTemplate(string ID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        Id, Name, Template
FROM            WhatsappTemplates
WHERE        (Id = '" + ID + "')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<ChatBotTemp> userList = new List<ChatBotTemp>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                ChatBotTemp _client = new ChatBotTemp();
                _client.id = dt.Rows[i]["ID"].ToString();
                _client.Name = dt.Rows[i]["Name"].ToString();
                _client.Template = dt.Rows[i]["Template"].ToString();



                userList.Add(_client);


            }
            return userList;

        }

        [Route("/GetGeneralTemplates")]
        [HttpGet]
        public async Task<MyTemps> GetGeneralTemplates(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        Line, Name, Msg, UserName, Category
FROM            MsgTemplates
WHERE        (UserName = '') AND (Name LIKE '%" + Search + "%')";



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


            MyTemps userListList = new MyTemps();
            MyTemps userList = new MyTemps();
            List<MyTemp> _WhatsAppMessage = new List<MyTemp>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    MyTemp users = new MyTemp();
                    users.id = dt.Rows[i]["Line"].ToString();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.Template = dt.Rows[i]["msg"].ToString();

                    users.UserName = dt.Rows[i]["UserName"].ToString();
                    users.Category = dt.Rows[i]["Category"].ToString();

                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userListList.TotalCount = dt.Rows.Count;
            userListList.totalPages = (dt.Rows.Count / perPage);
            userListList.page = Page;
            userListList.MyTemp = _WhatsAppMessage;
            userListList.perPage = perPage;



            return userListList;



        }

        [Route("/GetMyTemplates")]
        [HttpGet]
        public async Task<MyTemps> GetMyTemplates(Int32 Page, Int32 perPage, string UserName, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        Line, Name, Msg, UserName, Category
FROM            MsgTemplates
WHERE        (UserName = '" + UserName + "') AND (Name LIKE '%" + Search + "%')";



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


            MyTemps userListList = new MyTemps();
            MyTemps userList = new MyTemps();
            List<MyTemp> _WhatsAppMessage = new List<MyTemp>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    MyTemp users = new MyTemp();
                    users.id = dt.Rows[i]["Line"].ToString();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.Template = dt.Rows[i]["msg"].ToString();

                    users.UserName = dt.Rows[i]["UserName"].ToString();
                    users.Category = dt.Rows[i]["Category"].ToString();

                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userListList.TotalCount = dt.Rows.Count;
            userListList.totalPages = (dt.Rows.Count / perPage);
            userListList.page = Page;
            userListList.MyTemp = _WhatsAppMessage;
            userListList.perPage = perPage;



            return userListList;



        }

        [Route("/GetMyTemplate")]
        [HttpGet]

        [Route("/GetConversationUsers")]
        [HttpGet]
        public async Task<ConversationUsers> GetConversationUsers(Int32 Page, Int32 perPage, string ConversationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        ConversationLink.ConversationID, 
case when TeamAccess.UserID IS NULL then '' else ConversationLink.TeamUserLink end as Team, 
case when TeamAccess.UserID IS NULL then  ConversationLink.TeamUserLink else TeamAccess.UserID end as User1
FROM            ConversationLink LEFT OUTER JOIN
                         TeamAccess ON ConversationLink.TeamUserLink = TeamAccess.TeamID
Where ConversationLink.ConversationID = '"+ ConversationID + "'";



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


            ConversationUsers userListList = new ConversationUsers();
            ConversationUsers userList = new ConversationUsers();
            List<ConversationUser> _WhatsAppMessage = new List<ConversationUser>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    ConversationUser users = new ConversationUser();

                    users.Name = dt.Rows[i]["User1"].ToString();

                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userListList.TotalCount = dt.Rows.Count;
            userListList.totalPages = (dt.Rows.Count / perPage);
            userListList.page = Page;
            userListList.ConversationUser = _WhatsAppMessage;
            userListList.perPage = perPage;



            return userListList;



        }

       

        [Route("/GetDealers")]
        [HttpGet]
        public async Task<List<Dealers>> GetDealers(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        Line, SalesRep, DealerName, DealerCode, Address, City, PostalCode, Cell, Owner, Contact, ContactNo
FROM            Dealers
WHERE        (DealerName LIKE '%" + Search + "%')";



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


            List<Dealers> userListList = new List<Dealers>();
            Dealers userList = new Dealers();
            List<Dealer> _WhatsAppMessage = new List<Dealer>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Dealer users = new Dealer();
                    users.Line = dt.Rows[i]["Line"].ToString();
                    users.SalesRep = dt.Rows[i]["SalesRep"].ToString();
                    users.DealerName = dt.Rows[i]["DealerName"].ToString();
                    users.DealerCode = dt.Rows[i]["DealerCode"].ToString();
                    users.Address = dt.Rows[i]["Address"].ToString();
                    users.City = dt.Rows[i]["City"].ToString();
                    users.PostalCode = dt.Rows[i]["PostalCode"].ToString();
                    users.Cell = dt.Rows[i]["Cell"].ToString();
                    users.Owner = dt.Rows[i]["Owner"].ToString();
                    users.Contact = dt.Rows[i]["Contact"].ToString();
                    users.ContactNo = dt.Rows[i]["ContactNo"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Dealer = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetDealersWithCodes")]
        [HttpGet]
        public async Task<List<DealersWithCodes>> GetDealersWithCodes(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT ID, PName as Name, Email, CellNo, 
       COALESCE (NULLIF (RTRIM(LTRIM(RepID)), ''), NULLIF (RTRIM(LTRIM(DealerID)), ''), NULLIF (RTRIM(LTRIM(ConsultentID)), '')) AS Dealer_Code
FROM dbo.PWords
WHERE (COALESCE (NULLIF (RTRIM(LTRIM(RepID)), ''), NULLIF (RTRIM(LTRIM(DealerID)), ''), NULLIF (RTRIM(LTRIM(ConsultentID)), '')) IS NOT NULL)
AND (COALESCE (NULLIF (RTRIM(LTRIM(RepID)), ''), NULLIF (RTRIM(LTRIM(DealerID)), ''), NULLIF (RTRIM(LTRIM(ConsultentID)), '')) <> '')";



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


            List<DealersWithCodes> userListList = new List<DealersWithCodes>();
            DealersWithCodes userList = new DealersWithCodes();
            List<DealerWithCode> _Dealers = new List<DealerWithCode>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    DealerWithCode users = new DealerWithCode();
                    users.ID = dt.Rows[i]["ID"].ToString();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.Email = dt.Rows[i]["Email"].ToString();
                    users.CellNo = dt.Rows[i]["CellNo"].ToString();
                    users.Dealer_Code = dt.Rows[i]["Dealer_Code"].ToString();


                    _Dealers.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Dealer = _Dealers;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetDealer")]
        [HttpGet]
        public List<Dealer> GetDealer(string ID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT      line,  SalesRep, DealerName, DealerCode, Address, City, PostalCode, Cell, Owner, Contact, ContactNo
FROM            Dealers
WHERE        (line LIKE '%" + ID + "%')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<Dealer> userList = new List<Dealer>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Dealer _Dealer = new Dealer();

                _Dealer.Line = dt.Rows[i]["Line"].ToString();
                _Dealer.SalesRep = dt.Rows[i]["SalesRep"].ToString();
                _Dealer.DealerName = dt.Rows[i]["DealerName"].ToString();
                _Dealer.DealerCode = dt.Rows[i]["DealerCode"].ToString();
                _Dealer.Address = dt.Rows[i]["Address"].ToString();
                _Dealer.City = dt.Rows[i]["City"].ToString();
                _Dealer.PostalCode = dt.Rows[i]["PostalCode"].ToString();
                _Dealer.Cell = dt.Rows[i]["Cell"].ToString();
                _Dealer.Owner = dt.Rows[i]["Owner"].ToString();
                _Dealer.Contact = dt.Rows[i]["Contact"].ToString();
                _Dealer.ContactNo = dt.Rows[i]["ContactNo"].ToString();

                userList.Add(_Dealer);


            }
            return userList;

        }

        [Route("/GetNotifications")]
        [HttpGet]
        public List<Notification> GetNotifications(string UserName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT DISTINCT TeamAccess.UserID, Conversations.ConversationID, Notification.NotificationSend, Conversations.Status
into #r1
FROM            TeamAccess INNER JOIN
                         Teams ON TeamAccess.TeamID = Teams.TeamID INNER JOIN
                         Conversations INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID ON Teams.TeamID = ConversationLink.TeamUserLink LEFT OUTER JOIN
                         Notification ON TeamAccess.UserID = Notification.UserID AND Conversations.ConversationID = Notification.ConversationID
WHERE        (Notification.NotificationSend IS NULL) AND (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.Status = 'Open')

insert into #r1
SELECT         ConversationLink.TeamUserLink, Conversations.ConversationID, Notification.NotificationSend, Conversations.Status
FROM            PWords INNER JOIN
                         Notification ON PWords.PName = Notification.UserID RIGHT OUTER JOIN
                         Conversations INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID ON Notification.UserID = ConversationLink.TeamUserLink AND Notification.ConversationID = Conversations.ConversationID
WHERE        (Conversations.Status = 'Open') AND (ConversationLink.TeamUserLink = '" + UserName + @"') AND  (Notification.NotificationSend IS NULL)

select * from #r1

drop table #r1";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }


            cls_ChalenoreFinance _Cf = new cls_ChalenoreFinance();
            List<Notification> userList = new List<Notification>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Notification _Dealer = new Notification();

                _Dealer.UserID = dt.Rows[i]["UserID"].ToString();
                _Dealer.ConversationID = dt.Rows[i]["ConversationID"].ToString();
                userList.Add(_Dealer);
                _Cf.UpdateConversatioNotifications(UserName);

            }
            return userList;

        }

        [Route("/GetNotificationsNonConversation")]
        [HttpGet]
        public List<Notification> GetNotificationsNonConversation(string UserName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"Select * 
into #Notification
from Notification
Where UserID = '"+ UserName + @"'

SELECT        data.Name, data.Acc, case when substring(data.Cell, 0, 1) = 0 then  '27' + Substring(data.Cell, 2, 10) else '27' + data.Cell end AS Cell
into #Details
FROM            data INNER JOIN
                         [Last Account] ON data.Acc = [Last Account].Expr1 AND data.ID_No = [Last Account].ID_No
SELECT        WhatsAppMsges.Message, WhatsAppMsges.SendBy, WhatsAppMsges.ToNumber, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges.DateSend, [#Details].Name, [#Details].Acc, case when #Notification.WhatsAppID is null then 1 else 0 end as Unread
INTO              [#r1]
FROM            WhatsAppMsges LEFT OUTER JOIN
                         #Notification ON WhatsAppMsges.WhatsAppID = #Notification.WhatsAppID LEFT OUTER JOIN
                         PWords ON WhatsAppMsges.SendBy = PWords.PName LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges.ToNumber
WHERE        (WhatsAppMsges.Pc = 'Yes') AND (WhatsAppMsges.ToNumber LIKE '%%') AND (WhatsAppMsges.SendBy = '')

Select '' as Conversation, ToNumber, SUM(Unread) as UnRead, '',Avatar, '' as TeamName, '' Active, Name, Acc
From #r1
Group by  ToNumber,  Avatar, Name, Acc
Having SUM(Unread) > 0
Order by MAX(DateSend) Desc


drop table #Details, #r1, #Notification";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }


            cls_ChalenoreFinance _Cf = new cls_ChalenoreFinance();
            List<Notification> userList = new List<Notification>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Notification _Dealer = new Notification();

                _Dealer.UserID = dt.Rows[i]["ToNumber"].ToString();
                _Dealer.ConversationID = dt.Rows[i]["ToNumber"].ToString();
                _Dealer.UnreadMSGES = dt.Rows[i]["UnRead"].ToString();
                userList.Add(_Dealer);
                _Cf.UpdateNonConversatioNotifications(UserName ,dt.Rows[i]["ToNumber"].ToString());

            }
            return userList;

        }

        [Route("/GetPConversations")]
        [HttpGet]
        public async Task<List<Conversations>> GetPConversations(Int32 Page, Int32 perPage, string UserName, string? Search, string? Closed)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            if(Closed == null)
            {
            ssql =
           @"SELECT        data.Name, data.Acc, case when substring(data.Cell, 0, 1) = 0 then  '27' + Substring(data.Cell, 2, 10) else '27' + data.Cell end AS Cell
into #Details
FROM            data INNER JOIN
                         [Last Account] ON data.Acc = [Last Account].Expr1 AND data.ID_No = [Last Account].ID_No

SELECT        WhatsAppMsges.Message, WhatsAppMsges.SendBy, WhatsAppMsges.ToNumber, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges.DateSend, [#Details].Name, [#Details].Acc
						 into #r1
FROM            WhatsAppMsges LEFT OUTER JOIN
                         PWords ON WhatsAppMsges.SendBy = PWords.PName  LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges.ToNumber
WHERE        (WhatsAppMsges.Pc = 'Yes') AND (WhatsAppMsges.ToNumber LIKE '%%')AND (WhatsAppMsges.SendBy = '') AND (WhatsAppMsges.PcDone is NULL)

Select '' as Conversation, ToNumber, SUM([Read]) as UnRead, '',Avatar, '' as TeamName, '' Active, Name, Acc
From #r1
Group by  ToNumber,  Avatar, Name, Acc
Order by MAX(DateSend) Desc


drop table #Details, #r1";
            }
            else
            {
                ssql =
          @"SELECT        data.Name, data.Acc, case when substring(data.Cell, 0, 1) = 0 then  '27' + Substring(data.Cell, 2, 10) else '27' + data.Cell end AS Cell
into #Details
FROM            data INNER JOIN
                         [Last Account] ON data.Acc = [Last Account].Expr1 AND data.ID_No = [Last Account].ID_No

SELECT        WhatsAppMsges.Message, WhatsAppMsges.SendBy, WhatsAppMsges.ToNumber, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges.DateSend, [#Details].Name, [#Details].Acc
						 into #r1
FROM            WhatsAppMsges LEFT OUTER JOIN
                         PWords ON WhatsAppMsges.SendBy = PWords.PName  LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges.ToNumber
WHERE        (WhatsAppMsges.Pc = 'Yes') AND (WhatsAppMsges.ToNumber LIKE '%%')AND (WhatsAppMsges.SendBy = '')

Select '' as Conversation, ToNumber, SUM([Read]) as UnRead, '',Avatar, '' as TeamName, '' Active, Name, Acc
From #r1
Group by  ToNumber,  Avatar, Name, Acc
Order by MAX(DateSend) Desc


drop table #Details, #r1";
            }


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

            cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();
            List<Conversations> userListList = new List<Conversations>();
            Conversations userList = new Conversations();
            List<Conversation> _WhatsAppMessage = new List<Conversation>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Conversation users = new Conversation();
                    users.ConversationID = dt.Rows[i]["Conversation"].ToString();
                    users.CellNumber = dt.Rows[i]["ToNumber"].ToString();
                    users.UnRead = Convert.ToInt32(dt.Rows[i]["UnRead"].ToString());
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();
                    users.CustomerName = dt.Rows[i]["Name"].ToString();
                    users.CustomerAccountID = dt.Rows[i]["Acc"].ToString();
                    users.Active = await _ChalenoreFinance.getConversationActive(dt.Rows[i]["Conversation"].ToString());
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Conversation = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetPConversationsNew")]
        [HttpGet]
        public async Task<List<Conversations>> GetPConversationsNew(Int32 Page, Int32 perPage, string UserName, string? Search, string? Closed)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            if (Closed == null)
            {
                ssql =
               @"SELECT        TeamAccess.TeamID, PWords.PName
into #team
FROM            TeamAccess INNER JOIN
                         PWords ON TeamAccess.UserID = PWords.PName
GROUP BY TeamAccess.TeamID, PWords.PName
HAVING        (PWords.PName = '"+ UserName + @"')


SELECT        data.Name, data.Acc, case when substring(data.Cell, 0, 1) = 0 then  '27' + Substring(data.Cell, 2, 10) else '27' + data.Cell end AS Cell
into #Details
FROM            data INNER JOIN
                         [Last Account] ON data.Acc = [Last Account].Expr1 AND data.ID_No = [Last Account].ID_No

SELECT        WhatsAppMsges.Message, WhatsAppMsges.SendBy, WhatsAppMsges.ToNumber, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges.DateSend, [#Details].Name, [#Details].Acc, TeamAccess.TeamID
INTO              [#r1]
FROM            WhatsAppMsges INNER JOIN
                         TeamAccess ON WhatsAppMsges.SendBy = TeamAccess.UserID LEFT OUTER JOIN
                         PWords ON WhatsAppMsges.SendBy = PWords.PName LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges.ToNumber
WHERE        (WhatsAppMsges.Pc = 'Yes') AND (WhatsAppMsges.ToNumber LIKE '%"+ Search + @"%') AND (WhatsAppMsges.PcDone is NULL)

SELECT        WhatsAppMsges.Message, WhatsAppMsges.SendBy, WhatsAppMsges.ToNumber, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges.DateSend, [#Details].Name, [#Details].Acc, WhatsAppMsges.PcDone
INTO              [#r2]
FROM            WhatsAppMsges LEFT OUTER JOIN
                         PWords ON WhatsAppMsges.SendBy = PWords.PName LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges.ToNumber
WHERE        (WhatsAppMsges.Pc = 'Yes') AND (WhatsAppMsges.ToNumber LIKE '%"+ Search + @"%') AND (WhatsAppMsges.SendBy = '') AND (WhatsAppMsges.PcDone is NULL) 

Select '' as Conversation, #r1.ToNumber, SUM(#r1.[Read]) as UnRead, '',#r1.Avatar, '' as TeamName, '' Active, #r1.Name, #r1.Acc, #r2.SendBy
From #r1  Inner Join
						 #Team ON #Team.TeamID = #r1.TeamID inner join 
						 #r2 on #r2.ToNumber = #r1.ToNumber
Group by  #r1.ToNumber,  #r1.Avatar, #r1.Name, #r1.Acc, #r2.SendBy
Order by MAX(#r1.DateSend) Desc


drop table #Details, #r1, #Team , #r2
";
            }
            else
            {
                ssql =
          @"SELECT        TeamAccess.TeamID, PWords.PName
into #team
FROM            TeamAccess INNER JOIN
                         PWords ON TeamAccess.UserID = PWords.PName
GROUP BY TeamAccess.TeamID, PWords.PName
HAVING        (PWords.PName = '"+ UserName + @"')


SELECT        data.Name, data.Acc, case when substring(data.Cell, 0, 1) = 0 then  '27' + Substring(data.Cell, 2, 10) else '27' + data.Cell end AS Cell
into #Details
FROM            data INNER JOIN
                         [Last Account] ON data.Acc = [Last Account].Expr1 AND data.ID_No = [Last Account].ID_No

SELECT        WhatsAppMsges.Message, WhatsAppMsges.SendBy, WhatsAppMsges.ToNumber, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges.DateSend, [#Details].Name, [#Details].Acc, TeamAccess.TeamID
INTO              [#r1]
FROM            WhatsAppMsges INNER JOIN
                         TeamAccess ON WhatsAppMsges.SendBy = TeamAccess.UserID LEFT OUTER JOIN
                         PWords ON WhatsAppMsges.SendBy = PWords.PName LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges.ToNumber
WHERE        (WhatsAppMsges.Pc = 'Yes') AND (WhatsAppMsges.ToNumber LIKE '%"+ Search + @"%')

SELECT        WhatsAppMsges.Message, WhatsAppMsges.SendBy, WhatsAppMsges.ToNumber, CASE WHEN WhatsAppMsges.DateSend IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges.DateSend, [#Details].Name, [#Details].Acc, WhatsAppMsges.PcDone
INTO              [#r2]
FROM            WhatsAppMsges LEFT OUTER JOIN
                         PWords ON WhatsAppMsges.SendBy = PWords.PName LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges.ToNumber
WHERE        (WhatsAppMsges.Pc = 'Yes') AND (WhatsAppMsges.ToNumber LIKE '%"+ Search +@"%') AND (WhatsAppMsges.SendBy = '')

Select '' as Conversation, #r1.ToNumber, SUM(#r1.[Read]) as UnRead, '',#r1.Avatar, '' as TeamName, '' Active, #r1.Name, #r1.Acc, #r2.SendBy
From #r1  Inner Join
						 #Team ON #Team.TeamID = #r1.TeamID inner join 
						 #r2 on #r2.ToNumber = #r1.ToNumber
Group by  #r1.ToNumber,  #r1.Avatar, #r1.Name, #r1.Acc, #r2.SendBy
Order by MAX(#r1.DateSend) Desc


drop table #Details, #r1, #Team , #r2 ";
            }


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

            cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();
            List<Conversations> userListList = new List<Conversations>();
            Conversations userList = new Conversations();
            List<Conversation> _WhatsAppMessage = new List<Conversation>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Conversation users = new Conversation();
                    users.ConversationID = dt.Rows[i]["Conversation"].ToString();
                    users.CellNumber = dt.Rows[i]["ToNumber"].ToString();
                    users.UnRead = Convert.ToInt32(dt.Rows[i]["UnRead"].ToString());
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();
                    users.CustomerName = dt.Rows[i]["Name"].ToString();
                    users.CustomerAccountID = dt.Rows[i]["Acc"].ToString();
                    users.Active = await _ChalenoreFinance.getConversationActive(dt.Rows[i]["Conversation"].ToString());
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Conversation = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }


        [Route("/GetPConversationsNewMeta")]
        [HttpGet]
        public async Task<List<Conversations>> GetPConversationsNewMeta(Int32 Page, Int32 perPage, string UserName, string? Search, string? Closed)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            if (Closed == null)
            {
                ssql =
               @"SELECT        TeamAccess.TeamID, PWords.PName
into #team
FROM            TeamAccess INNER JOIN
                         PWords ON TeamAccess.UserID = PWords.PName
GROUP BY TeamAccess.TeamID, PWords.PName
HAVING        (PWords.PName = '" + UserName + @"')


SELECT        data.Name, data.Acc, case when substring(data.Cell, 0, 1) = 0 then  '27' + Substring(data.Cell, 2, 10) else '27' + data.Cell end AS Cell
into #Details
FROM            data INNER JOIN
                         [Last Account] ON data.Acc = [Last Account].Expr1 AND data.ID_No = [Last Account].ID_No

SELECT        WhatsAppMsges_Meta.Message, WhatsAppMsges_Meta.SendBy, WhatsAppMsges_Meta.ToNumber, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges_Meta.DateSendReceipt, [#Details].Name, [#Details].Acc, TeamAccess.TeamID
INTO              [#r1]
FROM            WhatsAppMsges_Meta left outer  JOIN
                         TeamAccess ON WhatsAppMsges_Meta.SendBy = TeamAccess.UserID LEFT OUTER JOIN
                         PWords ON WhatsAppMsges_Meta.SendBy = PWords.PName LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges_Meta.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges_Meta.ToNumber
WHERE        (WhatsAppMsges_Meta.Outgoing = 'Yes') AND (WhatsAppMsges_Meta.ToNumber LIKE '%" + Search + @"%') AND (WhatsAppMsges_Meta.PcDone = 0) AND (WhatsAppMsges_Meta.MetaTemplate = 0 or WhatsAppMsges_Meta.MetaTemplate is null)

SELECT        WhatsAppMsges_Meta.Message, WhatsAppMsges_Meta.SendBy, WhatsAppMsges_Meta.ToNumber, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges_Meta.DateSendReceipt, [#Details].Name, [#Details].Acc, WhatsAppMsges_Meta.PcDone
INTO              [#r2]
FROM            WhatsAppMsges_Meta LEFT OUTER JOIN
                         PWords ON WhatsAppMsges_Meta.SendBy = PWords.PName LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges_Meta.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges_Meta.ToNumber
WHERE        (WhatsAppMsges_Meta.Outgoing = 'Yes') AND (WhatsAppMsges_Meta.ToNumber LIKE '%" + Search + @"%') AND (WhatsAppMsges_Meta.SendBy = '') AND (WhatsAppMsges_Meta.PcDone = 0) 

Select '' as Conversation, #r1.ToNumber, SUM(#r1.[Read]) as UnRead, '',#r1.Avatar, '' as TeamName, '' Active, #r1.Name, #r1.Acc, #r2.SendBy
From #r1  left outer  Join
						 #Team ON #Team.TeamID = #r1.TeamID inner join 
						 #r2 on #r2.ToNumber = #r1.ToNumber
Group by  #r1.ToNumber,  #r1.Avatar, #r1.Name, #r1.Acc, #r2.SendBy
Order by MAX(#r1.DateSendReceipt) Desc


drop table #Details, #r1, #Team , #r2
";
            }
            else
            {
                ssql =
          @"SELECT        TeamAccess.TeamID, PWords.PName
into #team
FROM            TeamAccess INNER JOIN
                         PWords ON TeamAccess.UserID = PWords.PName
GROUP BY TeamAccess.TeamID, PWords.PName
HAVING        (PWords.PName = '" + UserName + @"')


SELECT        data.Name, data.Acc, case when substring(data.Cell, 0, 1) = 0 then  '27' + Substring(data.Cell, 2, 10) else '27' + data.Cell end AS Cell
into #Details
FROM            data INNER JOIN
                         [Last Account] ON data.Acc = [Last Account].Expr1 AND data.ID_No = [Last Account].ID_No

SELECT        WhatsAppMsges_Meta.Message, WhatsAppMsges_Meta.SendBy, WhatsAppMsges_Meta.ToNumber, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges_Meta.DateSendReceipt, [#Details].Name, [#Details].Acc, TeamAccess.TeamID
INTO              [#r1]
FROM            WhatsAppMsges_Meta INNER JOIN
                         TeamAccess ON WhatsAppMsges_Meta.SendBy = TeamAccess.UserID LEFT OUTER JOIN
                         PWords ON WhatsAppMsges_Meta.SendBy = PWords.PName LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges_Meta.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges_Meta.ToNumber
WHERE        (WhatsAppMsges_Meta.Outgoing = 'Yes') AND (WhatsAppMsges_Meta.ToNumber LIKE '%" + Search + @"%')

SELECT        WhatsAppMsges_Meta.Message, WhatsAppMsges_Meta.SendBy, WhatsAppMsges_Meta.ToNumber, CASE WHEN WhatsAppMsges_Meta.DateSendReceipt IS NULL THEN 0 WHEN PConversationRead.ReadDate IS NULL THEN 1 ELSE 0 END AS [Read], 
                         'C' AS Avatar, WhatsAppMsges_Meta.DateSendReceipt, [#Details].Name, [#Details].Acc, WhatsAppMsges_Meta.PcDone
INTO              [#r2]
FROM            WhatsAppMsges_Meta LEFT OUTER JOIN
                         PWords ON WhatsAppMsges_Meta.SendBy = PWords.PName LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges_Meta.WhatsAppID = PConversationRead.WhatsAppID LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = WhatsAppMsges_Meta.ToNumber
WHERE        (WhatsAppMsges_Meta.Outgoing = 'Yes') AND (WhatsAppMsges_Meta.ToNumber LIKE '%" + Search + @"%') AND (WhatsAppMsges_Meta.SendBy = '')

Select '' as Conversation, #r1.ToNumber, SUM(#r1.[Read]) as UnRead, '',#r1.Avatar, '' as TeamName, '' Active, #r1.Name, #r1.Acc, #r2.SendBy
From #r1  Inner Join
						 #Team ON #Team.TeamID = #r1.TeamID inner join 
						 #r2 on #r2.ToNumber = #r1.ToNumber
                         where (#r1.ToNumber <> '27673385940' AND #r1.ToNumber <> '27824474251')
Group by  #r1.ToNumber,  #r1.Avatar, #r1.Name, #r1.Acc, #r2.SendBy
Order by MAX(#r1.DateSendReceipt) Desc


drop table #Details, #r1, #Team , #r2 ";
            }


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

            cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();
            List<Conversations> userListList = new List<Conversations>();
            Conversations userList = new Conversations();
            List<Conversation> _WhatsAppMessage = new List<Conversation>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Conversation users = new Conversation();
                    users.ConversationID = dt.Rows[i]["Conversation"].ToString();
                    users.CellNumber = dt.Rows[i]["ToNumber"].ToString();
                    users.UnRead = Convert.ToInt32(dt.Rows[i]["UnRead"].ToString());
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();
                    users.CustomerName = dt.Rows[i]["Name"].ToString();
                    users.CustomerAccountID = dt.Rows[i]["Acc"].ToString();
                    users.Active = await _ChalenoreFinance.getConversationActive(dt.Rows[i]["Conversation"].ToString());
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Conversation = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetPConversationsMsges")]
        [HttpGet]
        public async Task<List<ConversationMsges>> GetPConversationsMsges(string UserName, string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        '' AS Expr1, ToNumber AS ToCell, 
                         CASE WHEN WhatsAppMsges.msgType = 'image' THEN 'Image' WHEN WhatsAppMsges.msgType = 'document' THEN 'Document:' + WhatsAppMsges.File_Name WHEN WhatsAppMsges.msgType = 'text' THEN WhatsAppMsges.Message
                          END AS Message, DateSend, InOut, '' AS Expr2, CASE WHEN InOut = 'IN' THEN '' WHEN NOT (DateRead IS NULL) AND InOut = 'OUT' THEN 'Read' WHEN NOT (DateDelivred IS NULL) 
                         THEN 'Delivered' ELSE 'Sending' END AS Status, CASE WHEN InOut = 'IN' THEN 'Client' ELSE SendBy END AS SendBy, WhatsAppID, CASE WHEN InOut = 'IN' THEN 'C' ELSE SUBSTRING(SendBy, 1, 2) END AS Avatar, msgType, 
                         FileName AS Url, 
                         CASE WHEN WhatsAppMsges.msgType = 'image' THEN '' WHEN WhatsAppMsges.msgType = 'document' THEN 'https://smswizard.challenorfinance.co.za/images/icons/pdf.png' WHEN WhatsAppMsges.msgType = 'text' THEN ''
                          END AS icon
FROM            WhatsAppMsges
WHERE        (ToNumber = '" + CellNo + @"') AND (Pc = 'Yes')
ORDER BY DateSend";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<ConversationMsges> userList = new List<ConversationMsges>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                ConversationMsges users = new ConversationMsges();
                users.CellNumber = dt.Rows[i]["ToCell"].ToString();
                users.Message = dt.Rows[i]["Message"].ToString();
                users.DateSend = dt.Rows[i]["DateSend"].ToString();
                users.InOut = dt.Rows[i]["InOut"].ToString();
                users.Status = dt.Rows[i]["Status"].ToString();
                users.WhatsAppID = dt.Rows[i]["WhatsAppID"].ToString();
                users.Name = dt.Rows[i]["SendBy"].ToString();
                users.Avatar = dt.Rows[i]["Avatar"].ToString();

                users.Url = dt.Rows[i]["Url"].ToString();
                users.icon = dt.Rows[i]["icon"].ToString();
                users.MsgType = dt.Rows[i]["MsgType"].ToString();
                if (dt.Rows[i]["InOut"].ToString() == "OUT")
                {
                    users.Pic = "pic01";
                }
                else
                {
                    users.Pic = "";
                }

                users.Id = dt.Rows[i]["WhatsAppID"].ToString();
                userList.Add(users);


            }
            cls_ChalenoreFinance cls_ChalenoreFinance = new cls_ChalenoreFinance();
            await cls_ChalenoreFinance.MarkPcRead(dt.Rows[0]["ToCell"].ToString(), UserName);
            return userList;


        }

        [Route("/GetPConversationsMsgesMeta")]
        [HttpGet]
        public async Task<List<ConversationMsges>> GetPConversationsMsgesMeta(string UserName, string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        '' AS Expr1, ToNumber AS ToCell, 
                         CASE WHEN WhatsAppMsges_Meta.msgType = 'image' THEN 'Image' WHEN WhatsAppMsges_Meta.msgType = 'document' THEN 'Document:' + WhatsAppMsges_Meta.File_Name WHEN WhatsAppMsges_Meta.msgType = 'text' THEN WhatsAppMsges_Meta.Message
                          END AS Message, DateSendReceipt, InOut, '' AS Expr2, CASE WHEN InOut = 'IN' THEN '' WHEN NOT (DateRead IS NULL) AND InOut = 'OUT' THEN 'Read' WHEN NOT (DateDelivred IS NULL) 
                         THEN 'Delivered' ELSE 'Sending' END AS Status, CASE WHEN InOut = 'IN' THEN 'Client' ELSE SendBy END AS SendBy, WhatsAppID, CASE WHEN InOut = 'IN' THEN 'C' ELSE SUBSTRING(SendBy, 1, 2) END AS Avatar, msgType, 
                         FileName AS Url, 
                         CASE WHEN WhatsAppMsges_Meta.msgType = 'image' THEN '' WHEN WhatsAppMsges_Meta.msgType = 'document' THEN 'https://smswizard.challenorfinance.co.za/images/icons/pdf.png' WHEN WhatsAppMsges_Meta.msgType = 'text' THEN ''
                          END AS icon
FROM            WhatsAppMsges_Meta
WHERE        (ToNumber = '" + CellNo + @"') AND (Outgoing = 'Yes')
ORDER BY DateSendReceipt";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            List<ConversationMsges> userList = new List<ConversationMsges>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                ConversationMsges users = new ConversationMsges();
                users.CellNumber = dt.Rows[i]["ToCell"].ToString();
                users.Message = dt.Rows[i]["Message"].ToString();
                users.DateSend = dt.Rows[i]["DateSendReceipt"].ToString();
                users.InOut = dt.Rows[i]["InOut"].ToString();
                users.Status = dt.Rows[i]["Status"].ToString();
                users.WhatsAppID = dt.Rows[i]["WhatsAppID"].ToString();
                users.Name = dt.Rows[i]["SendBy"].ToString();
                users.Avatar = dt.Rows[i]["Avatar"].ToString();

                users.Url = dt.Rows[i]["Url"].ToString();
                users.icon = dt.Rows[i]["icon"].ToString();
                users.MsgType = dt.Rows[i]["MsgType"].ToString();
                if (dt.Rows[i]["InOut"].ToString() == "OUT")
                {
                    users.Pic = "pic01";
                }
                else
                {
                    users.Pic = "";
                }

                users.Id = dt.Rows[i]["WhatsAppID"].ToString();
                userList.Add(users);


            }
            cls_ChalenoreFinance cls_ChalenoreFinance = new cls_ChalenoreFinance();
            await cls_ChalenoreFinance.MarkPcRead(dt.Rows[0]["ToCell"].ToString(), UserName);
            return userList;


        }

        [Route("/GetIsValidWhatsapp")]
        [HttpGet]
        public MessagePut GetIsValidWhatsapp(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        CellNo
FROM            ClientWhatsApp
WHERE       (CellNo like '%" + CellNo + "%')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            MessagePut _msg = new MessagePut();
            if (dt.Rows.Count > 0)
            {
                _msg.success = true;
            }
            else
            {
                _msg.success = false;

            }
            return _msg;



        }

       

        [Route("/PostQuickMessageMeta")]
        [HttpPost]
        public List<MessagePut> PostQuickMessageMeta(MessageQuick _MsgDetails)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
           
            

//                if (!_MsgDetails.to.Contains("@"))
//                {
//                    if (_MsgDetails.Quoted == null)
//                    {
//                        ssql =
//                        @"INSERT INTO RemoteSend
//                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc, WhatsAppID)
//VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc, @WhatsAppID);

//INSERT INTO WhatsAppMsges
//                         (WhatsAppID, Message, InOut, MessageID, ToNumber, SendBy, DateSend, msgType, Conversation, Synced)
//VALUES        (@WhatsappID,@Msg, 'OUT',@MessageID,@Cell,@SendBy, GETDATE(), 'text',@ConversationID, GETDATE());";
//                        //                        ssql =
//                        //                       @"INSERT INTO WhatsAppMsges
//                        //                         (WhatsAppID, Message, InOut, MessageID, ToNumber, SendBy, DateSend, msgType, Conversation, Synced)
//                        //VALUES        (@WhatsappID,@Msg, 'OUT',@MessageID,@Cell,@SendBy, GETDATE(), 'text',@ConversationID, GETDATE());";
//                    }
//                    else
//                    {
                        ssql =
                        @"INSERT INTO RemoteSend_Meta
                         (Cell, Msg, SendBy, ConversationID, Type, Outgoing, Quoted, WhatsAppID)
VALUES        (@Cell,@Msg,@SendBy,@ConversationID,@Type,@Pc,@Quoted,@WhatsAppID);";
                 //   }
//                }
//                else
//                {
//                    if (_MsgDetails.Quoted == null)
//                    {
//                        ssql =
//                        @"INSERT INTO RemoteSend
//                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc, WhatsAppID)
//VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc, @WhatsAppID);";
//                    }
//                    else
//                    {
//                        ssql =
//                        @"INSERT INTO RemoteSend
//                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc, Quoted, WhatsAppID)
//VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc, @Quoted, @WhatsAppID);";
//                    }
//                }

            
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string text = _MsgDetails.to.Replace(" ", "");
                string MsgID = _db.Get_NextNo("WhatsApp", "WM", 6);


                cmd.Parameters.Add("@MessageID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = text;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = _MsgDetails.body;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = _MsgDetails.SendBy;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = _MsgDetails.ConversationID;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = _MsgDetails.MsgType;
                cmd.Parameters.Add("@SendAsSMS", SqlDbType.NVarChar).Value = _MsgDetails.SendAsSMS;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = _MsgDetails.Pc;
                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = DateTime.Now.ToString("yyyyMMddHHmmss");
                if (_MsgDetails.Quoted == null)
                {
                    cmd.Parameters.Add("@Quoted", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@Quoted", SqlDbType.NVarChar).Value = _MsgDetails.Quoted;
                }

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

      

        [Route("/PostTransferConversation")]
        [HttpPost]
        public async Task<List<MessagePut>> PostTransferConversation(TransferConversationTeam _TransConversation)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       ConversationLink
SET                TeamUserLink = @NewTeamID
WHERE        (ConversationID = @ConversationID) AND (TeamUserLink like 'T%')";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = _TransConversation.ConversationID;
                //cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = _TransConversation.OldTeamID;
                cmd.Parameters.Add("@NewTeamID", SqlDbType.NVarChar).Value = _TransConversation.NewTeamID;



                try
                {
                    cmd.ExecuteNonQuery();
                    cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
                   await _cf.PostTransferConversation(_TransConversation.ConversationID, _TransConversation.NewTeamID, _TransConversation.User);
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

        [Route("/PostQuickMessageDocument")]
        [HttpPost]
        public List<MessagePut> PostQuickMessageDocument(MessageQuickDocument _MsgDetails)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (_MsgDetails.Quoted == null)
            {
                ssql =
    @"INSERT INTO RemoteSend
                         (Cell, Base64, SendBy, FileName, Type, ConversationID, fn, Pc, Msg)
VALUES        (@Cell,@Base64,@SendBy,@fileName, @msgType, @ConversationID, @fn, @Pc, @Msg)";
            }
            else
            {
                ssql =
    @"INSERT INTO RemoteSend
                         (Cell, Base64, SendBy, FileName, Type, ConversationID, fn, Pc, Quoted, Msg)
VALUES        (@Cell,@Base64,@SendBy,@fileName, @msgType, @ConversationID, @fn, @Pc, @Quoted, @Msg)";
            }

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = _MsgDetails.to;
                cmd.Parameters.Add("@Base64", SqlDbType.NVarChar).Value = _MsgDetails.Media;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = _MsgDetails.SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = _MsgDetails.Type;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = _MsgDetails.ConversationID;
                cmd.Parameters.Add("@fileName", SqlDbType.NVarChar).Value = _MsgDetails.FileName;
                cmd.Parameters.Add("@fn", SqlDbType.NVarChar).Value = _MsgDetails.Fn;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = _MsgDetails.Pc;
                if (_MsgDetails.Quoted == null)
                {

                }
                else
                {
                    cmd.Parameters.Add("@Quoted", SqlDbType.NVarChar).Value = _MsgDetails.Quoted;
                }
                if (_MsgDetails.Body == null)
                {
                    cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = _MsgDetails.Body;
                }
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

        [Route("/PostQuickMessageDocumentMeta")]
        [HttpPost]
        public List<MessagePut> PostQuickMessageDocumentMeta(MessageQuickDocument _MsgDetails)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
                         
                ssql =
    @"INSERT INTO RemoteSend_Meta
                         (Cell, SendBy, FileName, Type, ConversationID, fn, Outgoing, Quoted)
VALUES        (@Cell,@SendBy,@fileName, @msgType, @ConversationID, @fn, @Pc, @Quoted)";
            

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = _MsgDetails.to;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = _MsgDetails.SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = _MsgDetails.Type;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = _MsgDetails.ConversationID;
                cmd.Parameters.Add("@fileName", SqlDbType.NVarChar).Value = _MsgDetails.FileName;
                cmd.Parameters.Add("@fn", SqlDbType.NVarChar).Value = _MsgDetails.Fn;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = _MsgDetails.Pc;
                if (_MsgDetails.Quoted == null)
                {
                        cmd.Parameters.Add("@Quoted", SqlDbType.NVarChar).Value = DBNull.Value;
                    }
                else
                {
                    cmd.Parameters.Add("@Quoted", SqlDbType.NVarChar).Value = _MsgDetails.Quoted;
                }
               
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

        [Route("/PostUserToConversation")]
        [HttpPost]
        public async Task<List<MessagePut>> PostUserToconversation(string UserName, string conversationID, string User)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();
            if (_cF.CheckTeamAdmin(User, conversationID) == false)
            {

                List<MessagePut> _MessagePut = new List<MessagePut>();
                MessagePut _msg = new MessagePut();
                _msg.success = false;
                _MessagePut.Add(_msg);
                return _MessagePut;
            }


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO ConversationLink
                         (ConversationID, TeamUserLink)
VALUES        (@ConversationID,@UserID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@UserID", SqlDbType.NVarChar).Value = UserName;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = conversationID;


                try
                {
                    cmd.ExecuteNonQuery();
                   await _cF.PostNewUserToConversation(UserName, conversationID, User);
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

        [Route("/PostNewTeam")]
        [HttpPost]
        public List<MessagePut> PostNewTeam(string TeamName)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Teams
                         (TeamID, TeamName)
VALUES        (@TeamID,@TeamName)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string TeamID = _db.Get_NextNoCF("Team", "T", 6);
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = TeamID;
                cmd.Parameters.Add("@TeamName", SqlDbType.NVarChar).Value = TeamName;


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

        [Route("/PostNewTeamUser")]
        [HttpPost]
        public List<MessagePut> PostNewTeamUser(string TeamID, string UserID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO TeamAccess
                         (TeamID, UserID)
VALUES        (@TeamID,@UserID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = TeamID;
                cmd.Parameters.Add("@UserID", SqlDbType.NVarChar).Value = UserID;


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

        [Route("/DeleteTeamUser")]
        [HttpDelete]
        public List<MessagePut> DeleteTeamUser(string TeamID, string UserID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM TeamAccess
WHERE        (TeamID = '" + TeamID + "') AND (UserID = '" + UserID + "')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;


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

        [Route("/PostUpdateTeamManager")]
        [HttpPost]
        public List<MessagePut> PostUpdateTeamManager(string TeamID, string UserID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO TeamManages
                         (TeamID, ManagerID, UserID)
VALUES        (@TeamID,@ManagerID,@UserID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ManagerID", SqlDbType.NVarChar).Value = TeamID + UserID;
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = TeamID;
                cmd.Parameters.Add("@UserID", SqlDbType.NVarChar).Value = UserID;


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

        [Route("/PostDeleteTeamManager")]
        [HttpPost]
        public List<MessagePut> PostDeleteTeamManager(string TeamID, string UserID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM TeamManages
WHERE        (TeamID = @TeamID) AND (UserID = @UserID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = TeamID;
                cmd.Parameters.Add("@UserID", SqlDbType.NVarChar).Value = UserID;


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

        [Route("/PostUpdateChatBotLinktoTeam")]
        [HttpPost]
        public List<MessagePut> PostUpdateChatBotLinktoTeam(string ChatBotID, string TeamId)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       ChatBot
SET                Team = @TeamID
WHERE        (Id = @ChatbotID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ChatbotID", SqlDbType.NVarChar).Value = ChatBotID;
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = TeamId;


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

        [Route("/PostEmailRequest")]
        [HttpPost]
        public List<MessagePut> PostEmailRequest(EmailRequest _emailRequest)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO AutoEmail
                         (EmailAddress, Type, RequestDate)
VALUES        (@EmailAddress,@Type, GETDATE())";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@EmailAddress", SqlDbType.NVarChar).Value = _emailRequest.Email;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = _emailRequest.Type;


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

        [Route("/PostUpdateClient")]
        [HttpPost]
        public async Task<List<MessagePut>> PostUpdateClient(Client _Client)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       data
SET                Name = @Name, Postal_Address = @Postal_Address, Arrears = @Arrears, FirstInst = @FirstInst, LastInst = @LastInst, Dealer = @Dealer, Goods = @Goods, Bank_Type = @Bank_Type, Bank_Branch = @Bank_Branch, 
                         Bank_Acc_No = @Bank_Acc_No, DODate = @DODate, Inst = @Inst, Acc_Total = @Acc_Total, Now_Due = @Now_Due, CrCtrlr = @CrCtrlr, [Full First Name] = @Full_First_Name, Surname = @Surname, ID_No = @ID_No, 
                         Emp_No = @Emp_No, Work_Address = @Work_Address, Street_Address = @Street_Address, Cell = @Cell, Tel_Home = @Tel_Home, Tel_Work = @Tel_Work, Tel_Fax = @Tel_Fax, Employer = @Employer, 
                         Bureaux_Score = @Bureaux_Score, Date_Of_Score = @Date_Of_Score, Auth_No = @Auth_No, GoodBad = @GoodBad, SAccCode = @SAccCode, BDay = @BDay, Email = @Email, EasyPay = @EasyPay, 
                         DealerCode = @DealerCode
WHERE        (Acc = @Acc)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Acc", SqlDbType.NVarChar).Value = _Client.Acc;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _Client.Name;
                cmd.Parameters.Add("@Postal_Address", SqlDbType.NVarChar).Value = _Client.Postal_Address;
                cmd.Parameters.Add("@Arrears", SqlDbType.NVarChar).Value = _Client.Arrears;
                cmd.Parameters.Add("@FirstInst", SqlDbType.NVarChar).Value = _Client.FirstInst;
                cmd.Parameters.Add("@LastInst", SqlDbType.NVarChar).Value = _Client.LastInst;
                cmd.Parameters.Add("@Dealer", SqlDbType.NVarChar).Value = _Client.Dealer;
                cmd.Parameters.Add("@Goods", SqlDbType.NVarChar).Value = _Client.Goods;
                cmd.Parameters.Add("@Bank_Type", SqlDbType.NVarChar).Value = _Client.Bank_Type;
                cmd.Parameters.Add("@Bank_Branch", SqlDbType.NVarChar).Value = _Client.Bank_Branch;
                cmd.Parameters.Add("@Bank_Acc_No", SqlDbType.NVarChar).Value = _Client.Bank_Acc_No;
                cmd.Parameters.Add("@DODate", SqlDbType.NVarChar).Value = _Client.DODate;
                cmd.Parameters.Add("@Inst", SqlDbType.NVarChar).Value = _Client.Inst;
                cmd.Parameters.Add("@Acc_Total", SqlDbType.NVarChar).Value = _Client.Acc_Total;
                cmd.Parameters.Add("@Now_Due", SqlDbType.NVarChar).Value = _Client.Now_Due;
                cmd.Parameters.Add("@CrCtrlr", SqlDbType.NVarChar).Value = _Client.CrCtrlr;
                cmd.Parameters.Add("@Full_First_Name", SqlDbType.NVarChar).Value = _Client.Full_First_Name;
                cmd.Parameters.Add("@Surname", SqlDbType.NVarChar).Value = _Client.Surname;
                cmd.Parameters.Add("@ID_No", SqlDbType.NVarChar).Value = _Client.ID_No;
                cmd.Parameters.Add("@Emp_No", SqlDbType.NVarChar).Value = _Client.Emp_No;
                cmd.Parameters.Add("@Work_Address", SqlDbType.NVarChar).Value = _Client.Work_Address;
                cmd.Parameters.Add("@Street_Address", SqlDbType.NVarChar).Value = _Client.Street_Address;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = _Client.Cell;
                cmd.Parameters.Add("@Tel_Home", SqlDbType.NVarChar).Value = _Client.Tel_Home;
                cmd.Parameters.Add("@Tel_Work", SqlDbType.NVarChar).Value = _Client.Tel_Work;
                cmd.Parameters.Add("@Tel_Fax", SqlDbType.NVarChar).Value = _Client.Tel_Fax;
                cmd.Parameters.Add("@Employer", SqlDbType.NVarChar).Value = _Client.Employer;
                cmd.Parameters.Add("@Bureaux_Score", SqlDbType.NVarChar).Value = _Client.Bureaux_Score;
                cmd.Parameters.Add("@Date_Of_Score", SqlDbType.NVarChar).Value = _Client.Date_Of_Score;
                cmd.Parameters.Add("@Auth_No", SqlDbType.NVarChar).Value = _Client.Auth_No;
                cmd.Parameters.Add("@GoodBad", SqlDbType.NVarChar).Value = _Client.GoodBad;
                cmd.Parameters.Add("@SAccCode", SqlDbType.NVarChar).Value = _Client.SAccCode;
                cmd.Parameters.Add("@BDay", SqlDbType.NVarChar).Value = _Client.BDay;
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = _Client.Email;
                cmd.Parameters.Add("@EasyPay", SqlDbType.NVarChar).Value = _Client.EasyPay;
                cmd.Parameters.Add("@DealerCode", SqlDbType.NVarChar).Value = _Client.DealerCode;



                try
                {
                    cmd.ExecuteNonQuery();
                    cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();
                    await _ChalenoreFinance.UpdateClient();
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

        [Route("/PostUpdateChatbotTemp")]
        [HttpPost]
        public List<MessagePut> PostUpdateChatbotTemp(ChatBotTemp _ChatBotTemp)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       WhatsappTemplates
SET                Name = @Name, Template = @Template
WHERE        (Id = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _ChatBotTemp.id;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _ChatBotTemp.Name;
                cmd.Parameters.Add("@Template", SqlDbType.NVarChar).Value = _ChatBotTemp.Template;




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

        [Route("/PostAddChatbotTemp")]
        [HttpPost]
        public List<MessagePut> PostAddChatbotTemp()
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO WhatsappTemplates
                         (Name, Template)
VALUES        ('New Template', 'New Template')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;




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

        [Route("/PostDeleteChatbotTemp")]
        [HttpPost]
        public List<MessagePut> PostDeleteChatbotTemp(ChatBotTemp _ChatBotTemp)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM WhatsappTemplates
WHERE        (Id = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _ChatBotTemp.id;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _ChatBotTemp.Name;
                cmd.Parameters.Add("@Template", SqlDbType.NVarChar).Value = _ChatBotTemp.Template;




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

        [Route("/PostUpdateDealer")]
        [HttpPost]
        public List<MessagePut> PostUpdateDealer(Dealer _Dealer)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       Dealers
SET                SalesRep = @SalesRep, DealerName = @DealerName, DealerCode = @DealerCode, Address = @Address, City = @City, PostalCode = @PostalCode, Cell = @Cell, Owner = @Owner, Contact = @Contact, 
                         ContactNo = @ContactNo
WHERE        (Line = @Line)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Line", SqlDbType.NVarChar).Value = _Dealer.Line;
                cmd.Parameters.Add("@SalesRep", SqlDbType.NVarChar).Value = _Dealer.SalesRep;
                cmd.Parameters.Add("@DealerName", SqlDbType.NVarChar).Value = _Dealer.DealerName;
                cmd.Parameters.Add("@DealerCode", SqlDbType.NVarChar).Value = _Dealer.DealerCode;
                cmd.Parameters.Add("@Address", SqlDbType.NVarChar).Value = _Dealer.Address;
                cmd.Parameters.Add("@City", SqlDbType.NVarChar).Value = _Dealer.City;
                cmd.Parameters.Add("@PostalCode", SqlDbType.NVarChar).Value = _Dealer.PostalCode;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = _Dealer.Cell;
                cmd.Parameters.Add("@Owner", SqlDbType.NVarChar).Value = _Dealer.Owner;
                cmd.Parameters.Add("@Contact", SqlDbType.NVarChar).Value = _Dealer.Contact;
                cmd.Parameters.Add("@ContactNo", SqlDbType.NVarChar).Value = _Dealer.ContactNo;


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

        [Route("/PostUpdateTeam")]
        [HttpPost]
        public List<MessagePut> PostUpdateTeam(Team _Team)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       Teams
SET                TeamName = @Name, Email = @Email, Email2 = @Email2, SalesCode = @SalesCode
WHERE        (TeamID = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _Team.TeamID;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _Team.Name;
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = _Team.Email;
                cmd.Parameters.Add("@Email2", SqlDbType.NVarChar).Value = _Team.Email2;
                cmd.Parameters.Add("@SalesCode", SqlDbType.NVarChar).Value = _Team.SalesCode;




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

        [Route("/PostDeleteTeam")]
        [HttpPost]
        public List<MessagePut> PostDeleteTeam(Team _Team)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM Teams
WHERE        (TeamID = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _Team.TeamID;




                try
                {
                    cmd.ExecuteNonQuery();
                    List<MessagePut> _MessagePut = _cF.DeleteUsersfromTeam(_Team.TeamID);
                    //MessagePut _msg = new MessagePut();
                    //_msg.success = true;
                    //_MessagePut.Add(_msg);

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

        [Route("/PostAddTeam")]
        [HttpPost]
        public List<MessagePut> PostAddTeam()
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Teams
                         (TeamID, TeamName)
VALUES        (@TeamID, 'New Team')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MsgID = _db.Get_NextNo("Team", "T", 6);
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = MsgID;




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

        [Route("/PostAddTeamEmail")]
        [HttpPost]
        public List<MessagePut> PostAddTeamEmail(string Email, string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO TeamsEmail
                         (teamID, EmailAddress)
VALUES        (@TeamID,@Email)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = Email;
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = TeamID;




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

        [Route("/PostDelTeamEmail")]
        [HttpPost]
        public List<MessagePut> PostDelTeamEmail(string Email, string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM TeamsEmail
WHERE        (teamID = @TeamID) AND (EmailAddress = @Email)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = Email;
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = TeamID;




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

        [Route("/PostAddCategory")]
        [HttpPost]
        public List<MessagePut> PostAddCategory(mod_Categorys mod_Categorys)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Cetegorys
                         (Name)
VALUES        (@NAme)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@NAme", SqlDbType.NVarChar).Value = mod_Categorys.CategoryName;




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

        [Route("/PostUpdateCategory")]
        [HttpPost]
        public List<MessagePut> PostUpdateCategory(string CategoryName, mod_Categorys mod_Categorys)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
UPDATE       Cetegorys
SET                Name = @NAme
WHERE        (Name = @OldNAme)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@NAme", SqlDbType.NVarChar).Value = mod_Categorys.CategoryName;
                cmd.Parameters.Add("@OldNAme", SqlDbType.NVarChar).Value = CategoryName;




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

        [Route("/PostDelCategory")]
        [HttpPost]
        public List<MessagePut> PostDelCategory(mod_Categorys mod_Categorys)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM Cetegorys
WHERE        (Name = @Name)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = mod_Categorys.CategoryName;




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

        [Route("/PostUpdateMyTemp")]
        [HttpPost]
        public List<MessagePut> PostUpdateMyTemp(MyTemp _MyTemp)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       MsgTemplates
SET                Name = @Name, Msg = @Template, Category = @Category
WHERE        (Line = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _MyTemp.id;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _MyTemp.Name;
                cmd.Parameters.Add("@Template", SqlDbType.NVarChar).Value = _MyTemp.Template;
                if(_MyTemp.Template != null )
                {
                    cmd.Parameters.Add("@Category", SqlDbType.NVarChar).Value = _MyTemp.Category;
                }
                else { cmd.Parameters.Add("@Category", SqlDbType.NVarChar).Value = ""; }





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

        [Route("/PostAddMyTemp")]
        [HttpPost]
        public List<MessagePut> PostAddMyTemp(string UserName)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO MsgTemplates
                         (Line, Name, Msg, UserName)
VALUES        (@Line, @Name, 'New Template', @Username)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MessageID = _db.Get_NextNoCF("Templates", "T", 6);
                cmd.Parameters.Add("@Line", SqlDbType.NVarChar).Value = MessageID;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = MessageID;
                cmd.Parameters.Add("@Username", SqlDbType.NVarChar).Value = UserName;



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

        [Route("/PostDeleteMyTemp")]
        [HttpPost]
        public List<MessagePut> PostDeleteMyTemp(MyTemp _MyTemp)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM MsgTemplates
WHERE        (Line = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _MyTemp.id;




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

        [Route("/PostCloseConversation")]
        [HttpPost]
        public List<MessagePut> PostCloseConversation(string _ConvID, string User)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       Conversations
SET                Status = 'Close', ClosedBy = @User, DateClosed = GETDATE()
WHERE        (ConversationID = @ConversationID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = _ConvID;
                cmd.Parameters.Add("@User", SqlDbType.NVarChar).Value = User;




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

        [Route("/PostUpdateProfile")]
        [HttpPost]
        public List<MessagePut> PostUpdateProfile(Profile _Client)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (_Client.Password == null)
            {
                ssql =
    @"UPDATE       PWords
SET                 Email = @Email, CellNo = @CellNo
WHERE        (PName = @Name)";
            }
            else
            {
                ssql =
    @"UPDATE       PWords
SET                PWord = @Password, Email = @Email, CellNo = @CellNo
WHERE        (PName = @Name)";
            }


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _Client.Name;
                if (_Client.Password != null)
                {
                    cmd.Parameters.Add("@Password", SqlDbType.NVarChar).Value = _Client.Password;
                }
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = _Client.Email;
                cmd.Parameters.Add("@CellNo", SqlDbType.NVarChar).Value = _Client.CellNo;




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

        [Route("/GetWebDealers")]
        [HttpGet]
        public async Task<List<WebDealers>> GetWebDealers(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"select [8] as [Code], [2] as [Store Name], [3] as [Telephone No], [4] as Email, [6] as [Owner surname]
into #r1
from
(
  select [entry_id], [meta_value],[meta_key]
  from [dbo].[Web_Dealers]
) d
pivot
(
  MAX([meta_value])
  for [meta_key] in ([8], [2], [3], [4], [5], [6], [7])
) piv
order by [8]

select * from #r1
Where ([Store Name] like '%" + Search + @"%') Or ([Code] like '%" + Search + @"%') 

drop table #r1

";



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

            cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();
            List<WebDealers> userListList = new List<WebDealers>();
            WebDealers userList = new WebDealers();
            List<WebDealer> _WhatsAppMessage = new List<WebDealer>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    WebDealer users = new WebDealer();
                    users.Code = dt.Rows[i]["Code"].ToString();
                    users.StoreName = dt.Rows[i]["Store Name"].ToString();
                    users.TelNo = dt.Rows[i]["Telephone No"].ToString();
                    users.Email = dt.Rows[i]["Email"].ToString();
                    users.Owner = dt.Rows[i]["Owner surname"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.WebDealer = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetWebDealerEntryCode")]
        [HttpPost]
        public async Task<string> GetWebDealerEntryCode(WebDealer _webdealer)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        entry_id, meta_key, meta_value
into #r1
FROM            Web_Dealers
WHERE        (meta_key = '8') AND (meta_value = @Code) OR
                         (meta_key = '2') AND (meta_value = @StoreName)OR
                         (meta_key = '3') AND (meta_value = @Tel)OR
                         (meta_key = '4') AND (meta_value = @Email)OR
                         (meta_key = '6') AND (meta_value = @Owner)


select entry_id, count(meta_key) as total
from #r1
group by entry_id
having count(meta_key) = 5

drop Table #r1";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Code", SqlDbType.NVarChar).Value = _webdealer.Code;
                cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar).Value = _webdealer.StoreName;
                cmd.Parameters.Add("@Tel", SqlDbType.NVarChar).Value = _webdealer.TelNo;
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = _webdealer.Email;
                cmd.Parameters.Add("@Owner", SqlDbType.NVarChar).Value = _webdealer.Owner;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }



            return dt.Rows[0][0].ToString();



        }

        [Route("/GetWebDealer")]
        [HttpPost]
        public async Task<WebDealer> GetWebDealer(string EntityCode)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"select [8] as [Code], [2] as [Store Name], [3] as [Telephone No], [4] as Email, [6] as [Owner surname]
into #r1
from
(
  select [entry_id], [meta_value],[meta_key]
  from [dbo].[Web_Dealers]
Where [entry_id] = @Entitycode
) d
pivot
(
  MAX([meta_value])
  for [meta_key] in ([8], [2], [3], [4], [5], [6], [7])
) piv
order by [8]

select * from #r1

drop table #r1";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Entitycode", SqlDbType.NVarChar).Value = EntityCode;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }


            WebDealer _wd = new WebDealer();
            _wd.Code = dt.Rows[0][0].ToString();
            _wd.StoreName = dt.Rows[0][1].ToString();
            _wd.TelNo = dt.Rows[0][2].ToString();
            _wd.Email = dt.Rows[0][3].ToString();
            _wd.Owner = dt.Rows[0][4].ToString();
            return _wd;



        }


        [Route("/PostUpdateWebDealer")]
        [HttpPost]
        public async Task<List<MessagePut>> PostUpdateWebDealer(WebDealer _Wd)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql = @"UPDATE       Web_Dealers
SET                meta_value = @Code
WHERE        (entry_id = @Entry) AND (meta_key = '8');

UPDATE       Web_Dealers
SET                meta_value = @StoreName
WHERE        (entry_id = @Entry) AND (meta_key = '2');

UPDATE       Web_Dealers
SET                meta_value = @Tel
WHERE        (entry_id = @Entry) AND (meta_key = '3');

UPDATE       Web_Dealers
SET                meta_value = @Email
WHERE        (entry_id = @Entry) AND (meta_key = '4');

UPDATE       Web_Dealers
SET                meta_value = @Owner
WHERE        (entry_id = @Entry) AND (meta_key = '6');";



            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Entry", SqlDbType.NVarChar).Value = _Wd.Entry_ID;
                cmd.Parameters.Add("@Code", SqlDbType.NVarChar).Value = _Wd.Code;
                cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar).Value = _Wd.StoreName;
                cmd.Parameters.Add("@Tel", SqlDbType.NVarChar).Value = _Wd.TelNo;
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = _Wd.Email;
                cmd.Parameters.Add("@Owner", SqlDbType.NVarChar).Value = _Wd.Owner;




                try
                {
                    cmd.ExecuteNonQuery();
                    DataRow row = await _cF.GetDealerEmail("UpdateDealer");
                    string subject = row[1].ToString();
                    string body = row[2].ToString();
                    subject = subject.Replace("{Owner}", _Wd.Owner);
                    subject = subject.Replace("{Code}", _Wd.Code);
                    body = body.Replace("{Owner}", _Wd.Owner);
                    body = body.Replace("{Code}", _Wd.Code);
                    string Storename = _Wd.StoreName.Replace(" ", "%20");
                    body = body.Replace("{StoreName}", _Wd.StoreName);
                    string Email = _Wd.Email.Replace("@", "%40");
                    body = body.Replace("{Email}", _Wd.Email);
                    body = body.Replace("{Tel}", _Wd.TelNo);
                    bool v = _cF.AddEmailDealer(subject, body, _Wd.Email);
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

        [Route("/PostAddWebDealer")]
        [HttpPost]
        public async Task<string> PostAddWebDealer(WebDealer _Wd)
        {

            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();
            _Wd.Entry_ID = await _cF.CheckNextEntryID();

            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql = @"INSERT INTO Web_Dealers
                         (meta_value, form_ID, entry_id, meta_key)
VALUES        (@Code, 3,@EntryID, '8');

INSERT INTO Web_Dealers
                         (meta_value, form_ID, entry_id, meta_key)
VALUES        (@StoreName, 3,@EntryID, '2');


INSERT INTO Web_Dealers
                         (meta_value, form_ID, entry_id, meta_key)
VALUES        (@Tel, 3,@EntryID, '3');


INSERT INTO Web_Dealers
                         (meta_value, form_ID, entry_id, meta_key)
VALUES        (@Email, 3,@EntryID, '4');


INSERT INTO Web_Dealers
                         (meta_value, form_ID, entry_id, meta_key)
VALUES        (@Owner, 3,@EntryID, '6');";



            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@EntryID", SqlDbType.NVarChar).Value = _Wd.Entry_ID;
                cmd.Parameters.Add("@Code", SqlDbType.NVarChar).Value = _Wd.Code;
                cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar).Value = _Wd.StoreName;
                cmd.Parameters.Add("@Tel", SqlDbType.NVarChar).Value = _Wd.TelNo;
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = _Wd.Email;
                cmd.Parameters.Add("@Owner", SqlDbType.NVarChar).Value = _Wd.Owner;




                try
                {
                    cmd.ExecuteNonQuery();
                   DataRow row = await _cF.GetDealerEmail("NewDealer");
                    string subject = row[1].ToString();
                    string body = row[2].ToString();
                    subject = subject.Replace("{Owner}", _Wd.Owner);
                    subject = subject.Replace("{Code}", _Wd.Code);
                    body = body.Replace("{Owner}", _Wd.Owner);
                    body = body.Replace("{Code}", _Wd.Code);
                    string Storename = _Wd.StoreName.Replace(" ", "%20");
                    body = body.Replace("{StoreName}", _Wd.StoreName); 
                    string Email = _Wd.Email.Replace("@", "%40");
                    body = body.Replace("{Email}", _Wd.Email);
                    body = body.Replace("{Tel}", _Wd.TelNo);
                    bool v = _cF.AddEmailDealer(subject, body, _Wd.Email);
                    return _Wd.Entry_ID;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return "";

                }

            }

        }




        [Route("/GetUsers")]
        [HttpGet]
        public async Task<List<mod_Users>> GetUsers(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        ID, PName, PWord, Email, Teams, Role, MailBoxUsername, MailBoxPassword, ChallenorSystemUsername, PBXUserToUsername, UserGroup, WhatsAppLink, approvertype, CrCtrlr
FROM            PWords
Where (PName  LIKE '%" + Search + @"%') AND (Platform IS NULL OR Platform <> 'HeroHub')";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                dt.Clear();
                da.Fill(dt);


            }

            List<mod_Users> userListList = new List<mod_Users>();
            mod_Users userList = new mod_Users();
            List<mod_User> _WhatsAppMessage = new List<mod_User>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {

                    mod_User users = new mod_User();
                    users.AccountID = dt.Rows[i]["ID"].ToString();
                    users.Email = dt.Rows[i]["Email"].ToString();
                    users.Password = "";
                    users.Name = dt.Rows[i]["PName"].ToString();
                    users.Role = dt.Rows[i]["Role"].ToString();
                    users.MailboxUsername = dt.Rows[i]["MailBoxUsername"].ToString();
                    users.MailBoxPassword = dt.Rows[i]["MailBoxPassword"].ToString();
                    users.ChallenorSystemUsername = dt.Rows[i]["ChallenorSystemUsername"].ToString();
                    users.PBXUserToUsername = dt.Rows[i]["PBXUserToUsername"].ToString();
                    users.UserGroup = dt.Rows[i]["UserGroup"].ToString();
                    users.WhatsAppLink = dt.Rows[i]["WhatsAppLink"].ToString();
                    users.approverType = dt.Rows[i]["approverType"].ToString();
                    users.CrCtrlr = dt.Rows[i]["CrCtrlr"].ToString();

                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.User = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetRolls")]
        [HttpGet]
        public async Task<List<Templates>> GetRolls()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        RoleName
FROM            RoleAccess";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                dt.Clear();
                da.Fill(dt);


            }

            List<Templates> userListList = new List<Templates>();

            foreach (DataRow dr in dt.Rows)
            {
                Templates Role = new Templates();
                Role.Name = dr[0].ToString();
                Role.Msg = dr[0].ToString();
                userListList.Add(Role);
            }

            return userListList;



        }

        [Route("/PostNewAccount")]
        [HttpPut]
        public async Task<MessagePut> PostNewUser()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO PWords
                         (ID, PName, PWord, Role)
VALUES        (@AccountID, @PName, @Password, 'Manager')";
            SqlDataAdapter da = new SqlDataAdapter();

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string AccountID = _db.Get_NextNo("Users", "U", 6);
                //service_Orders service_Orders = new service_Orders();
                cmd.Parameters.Add("@AccountID", SqlDbType.NVarChar).Value = AccountID;
                cmd.Parameters.Add("@Password", SqlDbType.NVarChar).Value = "F97223DDDF692DFD903332BBEC69D407";
                cmd.Parameters.Add("@PName", SqlDbType.NVarChar).Value = "NewUser";

                MessagePut _msP = new MessagePut();

                try
                {
                    cmd.ExecuteNonQuery();
                    _msP.success = true;
                    return _msP;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    _msP.success = true;
                    return _msP;
                }

            }
        }

        [Route("/PostUpdateUser")]
        [HttpPost]
        public MessagePut PostUpdateUser(mod_User _account)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
         @"UPDATE       PWords
SET                PName = @PName, Role = @Role, Email = @EMail, MailBoxUsername = @MailBoxUsername, MailBoxPassword = @MailBoxPassword, ChallenorSystemUsername = @ChallenorSystemUsername, PBXUserToUsername = @PBXUserToUsername, UserGroup = @UserGroup, WhatsAppLink = @WhatsAppLink, approvertype = @approvertype, CrCtrlr = @CrCtrlr
WHERE        (ID = @AccountID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@EMail", SqlDbType.NVarChar).Value = _account.Email;
                cmd.Parameters.Add("@PName", SqlDbType.NVarChar).Value = _account.Name;
                cmd.Parameters.Add("@Role", SqlDbType.NVarChar).Value = _account.Role;
                cmd.Parameters.Add("@AccountID", SqlDbType.NVarChar).Value = _account.AccountID;
                cmd.Parameters.Add("@MailBoxUsername", SqlDbType.NVarChar).Value = _account.MailboxUsername;
                cmd.Parameters.Add("@MailBoxPassword", SqlDbType.NVarChar).Value = _account.MailBoxPassword;
                cmd.Parameters.Add("@ChallenorSystemUsername", SqlDbType.NVarChar).Value = _account.ChallenorSystemUsername;
                cmd.Parameters.Add("@PBXUserToUsername", SqlDbType.NVarChar).Value = _account.PBXUserToUsername;

                cmd.Parameters.Add("@UserGroup", SqlDbType.NVarChar).Value = _account.UserGroup;
                cmd.Parameters.Add("@WhatsAppLink", SqlDbType.NVarChar).Value = object.ReferenceEquals(_account.WhatsAppLink, null) ? DBNull.Value : _account.WhatsAppLink;
                cmd.Parameters.Add("@approvertype", SqlDbType.NVarChar).Value = object.ReferenceEquals(_account.approverType, null) ? DBNull.Value : _account.approverType;
                cmd.Parameters.Add("@CrCtrlr", SqlDbType.NVarChar).Value = object.ReferenceEquals(_account.CrCtrlr, null) ? DBNull.Value : _account.CrCtrlr;

                try
                {
                    cmd.ExecuteNonQuery();

                    MessagePut _msg = new MessagePut();
                    _msg.success = true;
                    return _msg;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    MessagePut _msg = new MessagePut();
                    _msg.success = false;
                    return _msg;
                }

            }

        }

        [Route("/PostResetUser")]
        [HttpPost]
        public MessagePut PostResetUser(string AccountID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
         @"UPDATE       PWords
SET                PWord = @Password
WHERE        (ID = @AccountID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Password", SqlDbType.NVarChar).Value = "F97223DDDF692DFD903332BBEC69D407";

                cmd.Parameters.Add("@AccountID", SqlDbType.NVarChar).Value = AccountID;
               



                try
                {
                    cmd.ExecuteNonQuery();

                    MessagePut _msg = new MessagePut();
                    _msg.success = true;
                    return _msg;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    MessagePut _msg = new MessagePut();
                    _msg.success = false;
                    return _msg;
                }

            }

        }

        [Route("/PostDeleteUser")]
        [HttpPost]
        public MessagePut PostDeleteUser(mod_User _account)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
         @"DELETE FROM       PWords
WHERE        (ID = @AccountID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@AccountID", SqlDbType.NVarChar).Value = _account.AccountID;



                try
                {
                    cmd.ExecuteNonQuery();

                    MessagePut _msg = new MessagePut();
                    _msg.success = true;
                    return _msg;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    MessagePut _msg = new MessagePut();
                    _msg.success = false;
                    return _msg;
                }

            }

        }

        [Route("/PostPConversationDone")]
        [HttpPut]
        public async Task<MessagePut> PostPConversationDone(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       WhatsAppMsges_Meta
SET                PcDone = 'True'
WHERE        (Outgoing = 'Yes') AND (ToNumber = @CellNo)";
            SqlDataAdapter da = new SqlDataAdapter();

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                //service_Orders service_Orders = new service_Orders();
                cmd.Parameters.Add("@CellNo", SqlDbType.NVarChar).Value = CellNo;

                MessagePut _msP = new MessagePut();

                try
                {
                    cmd.ExecuteNonQuery();
                    _msP.success = true;
                    return _msP;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    _msP.success = true;
                    return _msP;
                }

            }
        }




        [Route("/GetGroups")]
        [HttpGet]
        public async Task<List<mod_Groups>> GetGroups(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        WhatsAppMsges.Message as LastMsg, WhatsAppMsges.ToNumber, LastGroupMessage.Chat_ID
INTO              [#l1]
FROM            WhatsAppMsges INNER JOIN
                         LastGroupMessage ON WhatsAppMsges.Chat_ID = LastGroupMessage.Chat_ID AND WhatsAppMsges.MessageID = LastGroupMessage.MessageID


SELECT        Groups.name, Groups.timestamp, WhatsAppMsges.Message, WhatsAppMsges.ToNumber, CASE WHEN WhatsAppMsges.Message IS NULL THEN 0 WHEN GroupRead.ReadDate IS NULL THEN 1 ELSE 0 END AS Readmsg, 
                         Groups.id AS Chat_ID, Groups.Avatar, WhatsAppMsges.DateSend
INTO              [#r1]
FROM            Groups INNER JOIN
                         GroupParticipants ON Groups.id = GroupParticipants.GroupID LEFT OUTER JOIN
                         WhatsAppMsges ON Groups.id = WhatsAppMsges.Chat_ID LEFT OUTER JOIN
                         GroupRead ON WhatsAppMsges.WhatsAppID = GroupRead.WhatsAppID
WHERE        (Groups.Deleted = 'false')

select #r1.Chat_ID, name, MAX(DateSend) as timestamp, SUM(Readmsg) as UnRead, #l1.LastMsg, #l1.ToNumber, #r1.Avatar as Avatar
from #r1 LEFT OUTER JOIN 
	#l1 on #r1.Chat_ID = #l1.Chat_ID
group by name, #l1.LastMsg, #l1.ToNumber,#r1.Chat_ID, #r1.Avatar
order by MAX(DateSend) Desc

drop table #r1, #l1 ";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                dt.Clear();
                da.Fill(dt);


            }

            List<mod_Groups> userListList = new List<mod_Groups>();
            mod_Groups userList = new mod_Groups();
            List<mod_Group> _WhatsAppMessage = new List<mod_Group>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string ShortMsg = dt.Rows[i]["LastMsg"].ToString();
                    if (ShortMsg.Length > 25)
                    {
                        ShortMsg = ShortMsg.Substring(0, 25);
                    }
                    mod_Group users = new mod_Group();
                    users.Chat_ID = dt.Rows[i]["Chat_ID"].ToString();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();
                    users.MessageShort = ShortMsg;
                    users.LastMsgFrom = dt.Rows[i]["ToNumber"].ToString();
                    users.UnRead = Convert.ToInt32(dt.Rows[i]["UnRead"].ToString());
                    users.DateReceipt = dt.Rows[i]["timestamp"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Group = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetGroupsSend")]
        [HttpGet]
        public async Task<List<mod_Groups>> GetGroupsSend(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        WhatsAppMsges.Message as LastMsg, WhatsAppMsges.ToNumber, LastGroupMessage.Chat_ID
INTO              [#l1]
FROM            WhatsAppMsges INNER JOIN
                         LastGroupMessage ON WhatsAppMsges.Chat_ID = LastGroupMessage.Chat_ID AND WhatsAppMsges.MessageID = LastGroupMessage.MessageID


SELECT        Groups.name, Groups.timestamp, WhatsAppMsges.Message, WhatsAppMsges.ToNumber, 
CASE When WhatsAppMsges.Message IS NULL Then 0
WHEN GroupRead.ReadDate IS NULL THEN 1 ELSE 0 END AS Readmsg, Groups.ID as Chat_ID, Groups.Avatar, WhatsAppMsges.DateSend, Groups.Category
INTO              [#r1]
FROM            Groups LEFT OUTER JOIN
                         WhatsAppMsges ON Groups.id = WhatsAppMsges.Chat_ID LEFT OUTER JOIN
                         GroupRead ON WhatsAppMsges.WhatsAppID = GroupRead.WhatsAppID
						 Where Groups.Deleted = 'false'

select #r1.Chat_ID, name, MAX(DateSend) as timestamp, SUM(Readmsg) as UnRead, #l1.LastMsg, #l1.ToNumber, #r1.Avatar as Avatar, Category
from #r1 LEFT OUTER JOIN 
	#l1 on #r1.Chat_ID = #l1.Chat_ID
group by name, #l1.LastMsg, #l1.ToNumber,#r1.Chat_ID, #r1.Avatar, Category
having (Category like '%" + Search + "%') OR (name like '%" + Search + @"%')
order by Category desc, name

drop table #r1, #l1 ";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                dt.Clear();
                da.Fill(dt);


            }

            List<mod_Groups> userListList = new List<mod_Groups>();
            mod_Groups userList = new mod_Groups();
            List<mod_Group> _WhatsAppMessage = new List<mod_Group>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string ShortMsg = dt.Rows[i]["LastMsg"].ToString();
                    if (ShortMsg.Length > 25)
                    {
                        ShortMsg = ShortMsg.Substring(0, 25);
                    }
                    mod_Group users = new mod_Group();
                    users.Chat_ID = dt.Rows[i]["Chat_ID"].ToString();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();
                    users.MessageShort = ShortMsg;
                    users.LastMsgFrom = dt.Rows[i]["ToNumber"].ToString();
                    users.UnRead = Convert.ToInt32(dt.Rows[i]["UnRead"].ToString());
                    users.DateReceipt = dt.Rows[i]["timestamp"].ToString();
                    users.Category = dt.Rows[i]["Category"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Group = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetGroupMsges")]
        [HttpGet]
        public async Task<List<GroupMsges>> GetGroupMsges(string GroupID, string UserName)
        {
            try
            {


                clsDatabase _db = new clsDatabase();
                SqlCommand cmd = new SqlCommand();
                DataSet ds = new DataSet();
                DataTable dt = new DataTable();
                string ssql = "";

                ssql =
                    @"SELECT   WhatsAppMsges.Chat_ID,     WhatsAppMsges.ToNumber, case when WhatsAppMsges.msgType = 'image' then 'Image'
		When WhatsAppMsges.msgType = 'document' then 'Document:' + WhatsAppMsges.File_Name
		when WhatsAppMsges.msgType = 'text' then WhatsAppMsges.Message end as Message, WhatsAppMsges.DateSend, WhatsAppMsges.InOut,
		case When InOut = 'IN' then ''
when NOT(DateRead is NULL) AND InOut = 'OUT'  then 'Read' 
	When NOT(DateDelivred is NULL) then 'Delivered' Else 'Send' end as Status, case when InOut = 'IN' then 'Client' else SendBy end As SendBy, WhatsAppMsges.WhatsAppID, case when InOut = 'IN' then 'C' else SUBSTRING(SendBy, 1, 2) END as Avatar,
	WhatsAppMsges.MsgType, WhatsAppMsges.FileName as Url, 
	case when WhatsAppMsges.msgType = 'image' then ''
		When WhatsAppMsges.msgType = 'document' then 'https://smswizard.challenorfinance.co.za/images/icons/pdf.png'
		when WhatsAppMsges.msgType = 'text' then '' end as icon, WhatsAppMsges.File_Name, WhatsAppMsges.From_Name,  WhatsAppMsges.Captune
FROM            WhatsAppMsges INNER JOIN
                         Groups ON WhatsAppMsges.Chat_ID = Groups.id LEFT OUTER JOIN
                         GroupRead ON WhatsAppMsges.WhatsAppID = GroupRead.WhatsAppID
WHERE        (Groups.ID = '" + GroupID + @"')
order by WhatsAppMsges.DateSend";

                SqlDataAdapter da = new SqlDataAdapter();
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    connection.Open();
                    cmd.Connection = connection;
                    cmd.CommandText = ssql;
                    da.SelectCommand = cmd;
                    da.Fill(ds);

                    dt = ds.Tables[0];
                }



                List<GroupMsges> userList = new List<GroupMsges>();
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    GroupMsges users = new GroupMsges();
                    users.GroupID = dt.Rows[i]["Chat_ID"].ToString();
                    users.CellNumber = dt.Rows[i]["ToNumber"].ToString();
                    users.Message = dt.Rows[i]["Message"].ToString();
                    users.DateSend = dt.Rows[i]["DateSend"].ToString();
                    users.InOut = dt.Rows[i]["InOut"].ToString();
                    users.Status = dt.Rows[i]["Status"].ToString();
                    users.WhatsAppID = dt.Rows[i]["WhatsAppID"].ToString();
                    users.Name = dt.Rows[i]["SendBy"].ToString();
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();

                    users.Url = dt.Rows[i]["Url"].ToString();
                    users.icon = dt.Rows[i]["icon"].ToString();
                    users.MsgType = dt.Rows[i]["MsgType"].ToString();
                    if (dt.Rows[i]["InOut"].ToString() == "OUT")
                    {
                        users.Pic = "pic01";
                    }
                    else
                    {
                        users.Pic = "";
                    }

                    users.Id = dt.Rows[i]["WhatsAppID"].ToString();
                    users.File_Name = dt.Rows[i]["File_Name"].ToString();
                    users.From_Name = dt.Rows[i]["From_Name"].ToString();
                    users.Captune = dt.Rows[i]["Captune"].ToString();
                    userList.Add(users);


                }
                cls_ChalenoreFinance _cls_EvolveCloud = new cls_ChalenoreFinance();
                await _cls_EvolveCloud.MarkReadGroup(dt.Rows[0]["Chat_ID"].ToString(), UserName);
                //await cls_ChalenoreFinance.MarkReadUser(ConversationID, UserName);
                return userList;
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog(ex.Message);
                return null;
            }

        }

        [Route("/GetGroupsParticipations")]
        [HttpGet]
        public async Task<List<mod_GroupsParticipants>> GetGroupsParticipations(Int32 Page, Int32 perPage, string GroupID, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        GroupParticipants.GroupID, GroupParticipants.id, GroupParticipants.rank, ClientWhatsApp.About, ClientWhatsApp.Name, ClientWhatsApp.Avatar
FROM            GroupParticipants LEFT OUTER JOIN
                         ClientWhatsApp ON GroupParticipants.id = ClientWhatsApp.CellNo
WHERE        (GroupParticipants.GroupID = @GroupID) ";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@GroupID", SqlDbType.NVarChar).Value = GroupID;
                da.SelectCommand = cmd;
                dt.Clear();
                da.Fill(dt);


            }

            List<mod_GroupsParticipants> userListList = new List<mod_GroupsParticipants>();
            mod_GroupsParticipants userList = new mod_GroupsParticipants();
            List<mod_GroupsParticipant> _WhatsAppMessage = new List<mod_GroupsParticipant>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {

                    mod_GroupsParticipant users = new mod_GroupsParticipant();
                    users.GroupID = dt.Rows[i]["GroupID"].ToString();
                    users.ID = dt.Rows[i]["Id"].ToString();
                    users.Rank = dt.Rows[i]["Rank"].ToString();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.About = dt.Rows[i]["About"].ToString();
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();

                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Group = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetGroupsManage")]
        [HttpGet]
        public async Task<List<mod_Groups>> GetGroupsManage(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        WhatsAppMsges.Message as LastMsg, WhatsAppMsges.ToNumber, LastGroupMessage.Chat_ID
INTO              [#l1]
FROM            WhatsAppMsges INNER JOIN
                         LastGroupMessage ON WhatsAppMsges.Chat_ID = LastGroupMessage.Chat_ID AND WhatsAppMsges.MessageID = LastGroupMessage.MessageID


SELECT        Groups.name, Groups.timestamp, WhatsAppMsges.Message, WhatsAppMsges.ToNumber, CASE WHEN WhatsAppMsges.Message IS NULL THEN 0 WHEN GroupRead.ReadDate IS NULL THEN 1 ELSE 0 END AS Readmsg, 
                         Groups.id AS Chat_ID, Groups.Avatar, WhatsAppMsges.DateSend, Groups.Category, Groups.Deleted
INTO              [#r1]
FROM            Groups INNER JOIN
                         GroupParticipants ON Groups.id = GroupParticipants.GroupID LEFT OUTER JOIN
                         WhatsAppMsges ON Groups.id = WhatsAppMsges.Chat_ID LEFT OUTER JOIN
                         GroupRead ON WhatsAppMsges.WhatsAppID = GroupRead.WhatsAppID
						 

select #r1.Chat_ID, name, MAX(DateSend) as timestamp, SUM(Readmsg) as UnRead, #l1.LastMsg, #l1.ToNumber, #r1.Avatar as Avatar, Category, Deleted
from #r1 LEFT OUTER JOIN 
	#l1 on #r1.Chat_ID = #l1.Chat_ID
group by name, #l1.LastMsg, #l1.ToNumber,#r1.Chat_ID, #r1.Avatar, Category, Deleted
having (Category like '%" + Search + "%') OR (name like '%" + Search + @"%')
order by Category desc, name

drop table #r1, #l1 ";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                dt.Clear();
                da.Fill(dt);


            }

            List<mod_Groups> userListList = new List<mod_Groups>();
            mod_Groups userList = new mod_Groups();
            List<mod_Group> _WhatsAppMessage = new List<mod_Group>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string ShortMsg = dt.Rows[i]["LastMsg"].ToString();
                    if (ShortMsg.Length > 25)
                    {
                        ShortMsg = ShortMsg.Substring(0, 25);
                    }
                    mod_Group users = new mod_Group();
                    users.Chat_ID = dt.Rows[i]["Chat_ID"].ToString();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.Avatar = dt.Rows[i]["Avatar"].ToString();
                    users.MessageShort = ShortMsg;
                    users.LastMsgFrom = dt.Rows[i]["ToNumber"].ToString();
                    users.UnRead = Convert.ToInt32(dt.Rows[i]["UnRead"].ToString());
                    users.DateReceipt = dt.Rows[i]["timestamp"].ToString();
                    users.Category = dt.Rows[i]["Category"].ToString();
                    users.Delete = dt.Rows[i]["Deleted"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Group = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/PostDeleteWebDealer")]
        [HttpPost]
        public List<MessagePut> PostDeleteWebDealer(string EntryCode)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM Web_Dealers
WHERE  (entry_id = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = EntryCode;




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


        [Route("/GetMailingLists")]
        [HttpGet]
        public async Task<MailingLists> GetMailingLists(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT Name, Subject, EmailMsg, WhatsAppMsg, WordDocName as WordDoc, FromAddress, PDFName, MetaTemplate, MetaParameters, SMSTemplate, SMSParameters, FromUserName, FromPassword
FROM     MailingListTemplates
WHERE  (Name LIKE '%" + Search +"%')";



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

            cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();
            MailingLists userListList = new MailingLists();
            MailingLists userList = new MailingLists();
            List<MailingList> _WhatsAppMessage = new List<MailingList>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    MailingList users = new MailingList();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.Subject = dt.Rows[i]["Subject"].ToString();
                    users.EMailMsg = dt.Rows[i]["EMailMsg"].ToString();
                    users.WhatsAppMsg = dt.Rows[i]["WhatsAppMsg"].ToString();
                    users.WordDoc = dt.Rows[i]["WordDoc"].ToString();
                    users.FromAddress = dt.Rows[i]["FromAddress"].ToString();
                    users.PDFName = dt.Rows[i]["PDFName"].ToString();
                    users.MetaParameters = dt.Rows[i]["MetaParameters"].ToString();
                    users.MetaTemplate = dt.Rows[i]["MetaTemplate"].ToString();
                    users.SMSTemplate = dt.Rows[i]["SMSTemplate"].ToString();
                    users.SMSParameters = dt.Rows[i]["SMSParameters"].ToString();
                    users.FromUserName = dt.Rows[i]["FromUserName"].ToString();
                    users.FromPassword = dt.Rows[i]["FromPassword"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.MailingList = _WhatsAppMessage;
            userList.perPage = perPage;

            

            return userList;



        }

        [Route("/PostNewMalingList")]
        [HttpPost]
        public async Task<MessagePut> PostNewMalingList(MailingList NewMailingList)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO MailingListTemplates
                         (Name, Subject, EmailMsg, WhatsAppMsg, FromAddress, PDFName, MetaTemplate, MetaParameters,SMSTemplate, SMSParameters)
VALUES   (@Name,@Subject,@EmailMsg,@WhatsAppMsg, @FromAddress, @PDFName, @MetaTemplate, @MetaParameters, @SMSTemplate, @SMSParameters)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = NewMailingList.Name;
                if(NewMailingList.Subject == null)
                {
                    cmd.Parameters.Add("@Subject", SqlDbType.NVarChar).Value = DBNull.Value;}
                else {
                    cmd.Parameters.Add("@Subject", SqlDbType.NVarChar).Value = NewMailingList.Subject;}
                if(NewMailingList.EMailMsg == null){
                    cmd.Parameters.Add("@EmailMsg", SqlDbType.NVarChar).Value = DBNull.Value;}
                else {
                    cmd.Parameters.Add("@EmailMsg", SqlDbType.NVarChar).Value = NewMailingList.EMailMsg;
                }
                if(NewMailingList.WhatsAppMsg == null)
                {
                    cmd.Parameters.Add("@WhatsAppMsg", SqlDbType.NVarChar).Value = DBNull.Value;}
                else {
                    cmd.Parameters.Add("@WhatsAppMsg", SqlDbType.NVarChar).Value = NewMailingList.WhatsAppMsg;
                }
                if(NewMailingList.FromAddress == null)
                {
                    cmd.Parameters.Add("@FromAddress", SqlDbType.NVarChar).Value = DBNull.Value;}
                else {
                    cmd.Parameters.Add("@FromAddress", SqlDbType.NVarChar).Value = NewMailingList.FromAddress;
                }
                if (NewMailingList.PDFName == null)
                {
                    cmd.Parameters.Add("@PDFName", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@PDFName", SqlDbType.NVarChar).Value = NewMailingList.PDFName;
                }
                if (NewMailingList.MetaTemplate == null)
                {
                    cmd.Parameters.Add("@MetaTemplate", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@MetaTemplate", SqlDbType.NVarChar).Value = NewMailingList.MetaTemplate;
                }
                if (NewMailingList.MetaParameters == null)
                {
                    cmd.Parameters.Add("@MetaParameters", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@MetaParameters", SqlDbType.NVarChar).Value = NewMailingList.MetaParameters;
                }
                if (NewMailingList.SMSTemplate == null)
                {
                    cmd.Parameters.Add("@SMSTemplate", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@SMSTemplate", SqlDbType.NVarChar).Value = NewMailingList.SMSTemplate;
                }
                if (NewMailingList.SMSParameters == null)
                {
                    cmd.Parameters.Add("@SMSParameters", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@SMSParameters", SqlDbType.NVarChar).Value = NewMailingList.SMSParameters;
                }

                try
                {
                    cmd.ExecuteNonQuery();
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = true;
                    return _MessagePut;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = false;
                    return _MessagePut;
                }

            }


        }

        [Route("/PostUpdateMalingList")]
        [HttpPost]
        public async Task<MessagePut> PostUpdateMalingList(MailingList NewMailingList)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       MailingListTemplates
SET                Subject = @Subject, EmailMsg = @EmailMsg, WhatsAppMsg = @WhatsAppMsg, FromAddress = @FromAddress, PDFName = @PDFName, MetaTemplate = @MetaTemplate, MetaParameters = @MetaParameters, 
                         SMSTemplate = @SMSTemplate, SMSParameters = @SMSParameters, FromUserName = @FromUserName, FromPassword = @FromPassword
WHERE        (Name = @Name)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = NewMailingList.Name;
                cmd.Parameters.Add("@Subject", SqlDbType.NVarChar).Value = NewMailingList.Subject;
                cmd.Parameters.Add("@EmailMsg", SqlDbType.NVarChar).Value = NewMailingList.EMailMsg;
                cmd.Parameters.Add("@WhatsAppMsg", SqlDbType.NVarChar).Value = NewMailingList.WhatsAppMsg;
                cmd.Parameters.Add("@FromAddress", SqlDbType.NVarChar).Value = NewMailingList.FromAddress;
                cmd.Parameters.Add("@FromUserName", SqlDbType.NVarChar).Value = NewMailingList.FromUserName;
                cmd.Parameters.Add("@FromPassword", SqlDbType.NVarChar).Value = NewMailingList.FromPassword;
                cmd.Parameters.Add("@PDFName", SqlDbType.NVarChar).Value = NewMailingList.PDFName;
                if (NewMailingList.MetaTemplate == null)
                {
                    cmd.Parameters.Add("@MetaTemplate", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@MetaTemplate", SqlDbType.NVarChar).Value = NewMailingList.MetaTemplate;
                }
                if (NewMailingList.MetaParameters == null)
                {
                    cmd.Parameters.Add("@MetaParameters", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@MetaParameters", SqlDbType.NVarChar).Value = NewMailingList.MetaParameters;
                }
                if (NewMailingList.SMSTemplate == null)
                {
                    cmd.Parameters.Add("@SMSTemplate", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@SMSTemplate", SqlDbType.NVarChar).Value = NewMailingList.SMSTemplate;
                }
                if (NewMailingList.SMSParameters == null)
                {
                    cmd.Parameters.Add("@SMSParameters", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@SMSParameters", SqlDbType.NVarChar).Value = NewMailingList.SMSParameters;
                }

                try
                {
                    cmd.ExecuteNonQuery();
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = true;
                    return _MessagePut;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = false;
                    return _MessagePut;
                }

            }


        }

        [Route("/PostUpdateMalingListDoc")]
        [HttpPost]
        public async Task<MessagePut> PostUpdateMalingListDoc(MailingList NewMailingList)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE  MailingListTemplates
SET              WordDocName = @DocName
WHERE     (Name = @Name)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = NewMailingList.Name;
                cmd.Parameters.Add("@DocName", SqlDbType.NVarChar).Value = NewMailingList.WordDoc;


                try
                {
                    cmd.ExecuteNonQuery();
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = true;
                    return _MessagePut;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = false;
                    return _MessagePut;
                }

            }


        }

        [Route("/GetMailingList")]
        [HttpGet]
        public async Task<MailingList> GetMailingList(string Name)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT Name, Subject, EmailMsg, WhatsAppMsg, WordDocName as WordDoc, FromAddress, PDFName, MetaTemplate, MetaParameters, SMSTemplate, SMSParameters, FromUserName, FromPassword
FROM     MailingListTemplates
WHERE  (Name LIKE '%" + Name + "%')";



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

            cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();
           
                    MailingList users = new MailingList();
                    users.Name = dt.Rows[0]["Name"].ToString();
                    users.Subject = dt.Rows[0]["Subject"].ToString();
                    users.EMailMsg = dt.Rows[0]["EMailMsg"].ToString();
                    users.WhatsAppMsg = dt.Rows[0]["WhatsAppMsg"].ToString();
                    users.WordDoc = dt.Rows[0]["WordDoc"].ToString();
                    users.FromAddress = dt.Rows[0]["FromAddress"].ToString();
            users.PDFName = dt.Rows[0]["PDFName"].ToString();
            users.MetaTemplate = dt.Rows[0]["MetaTemplate"].ToString();
            users.MetaParameters = dt.Rows[0]["MetaParameters"].ToString();
            users.SMSTemplate = dt.Rows[0]["SMSTemplate"].ToString();
            users.SMSParameters = dt.Rows[0]["SMSParameters"].ToString();
            users.FromUserName = dt.Rows[0]["FromUserName"].ToString();
            users.FromPassword = dt.Rows[0]["FromPassword"].ToString();






            return users;



        }


        [Route("/PostUpdateGeneralTemp")]
        [HttpPost]
        public List<MessagePut> PostUpdateGeneralTemp(MyTemp _MyTemp)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       MsgTemplates
SET                Name = @Name, Msg = @Template, Category = @Category
WHERE        (Line = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _MyTemp.id;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _MyTemp.Name;
                cmd.Parameters.Add("@Template", SqlDbType.NVarChar).Value = _MyTemp.Template;
                if (_MyTemp.Template != null)
                {
                    cmd.Parameters.Add("@Category", SqlDbType.NVarChar).Value = _MyTemp.Category;
                }
                else { cmd.Parameters.Add("@Category", SqlDbType.NVarChar).Value = ""; }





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

        [Route("/PostAddGeneralTemp")]
        [HttpPost]
        public List<MessagePut> PostAddGeneralTemp(string UserName)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO MsgTemplates
                         (Line, Name, Msg, UserName)
VALUES        (@Line, @Name, 'New Template', @Username)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MessageID = _db.Get_NextNoCF("Templates", "T", 6);
                cmd.Parameters.Add("@Line", SqlDbType.NVarChar).Value = MessageID;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = MessageID;
                cmd.Parameters.Add("@Username", SqlDbType.NVarChar).Value = "";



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

        [Route("/PostDeleteGeneralTemp")]
        [HttpPost]
        public List<MessagePut> PostDeleteGeneralTemp(MyTemp _MyTemp)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM MsgTemplates
WHERE        (Line = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _MyTemp.id;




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

        [HttpPost]
        [Route("/MigrateLegacyEmployers")]
        public async Task<IActionResult> MigrateLegacyEmployers()
        {
            clsDatabase _db = new clsDatabase();
            string connectionString = _db.ConnectionString();

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Step 1: Clear existing data in the target tables safely in correct foreign key order
                        using (var clearCmd = new SqlCommand(@"
                            DELETE FROM App_BranchHRContacts;
                            DELETE FROM App_EmployerBranches;
                            DELETE FROM App_Employers;
                            DBCC CHECKIDENT ('App_BranchHRContacts', RESEED, 0);
                            DBCC CHECKIDENT ('App_EmployerBranches', RESEED, 0);
                            DBCC CHECKIDENT ('App_Employers', RESEED, 0);", connection, transaction))
                        {
                            await clearCmd.ExecuteNonQueryAsync();
                        }

                        // Step 2: Retrieve all legacy data
                        var legacyRecords = new List<LegacyEmployerRecord>();
                        using (var selectCmd = new SqlCommand(@"
                            SELECT [Contract], [Req_Code], [Surname], [Job], [Employer], 
                                   [Add1], [Add2], [Add3], [Add4], [Pcode], 
                                   [Tel_No_Used], [Email], [Spoke_to], [Designation], [Spvsr_Name] 
                            FROM [dbo].[Emplyers]", connection, transaction))
                        {
                            using (SqlDataReader reader = await selectCmd.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    legacyRecords.Add(new LegacyEmployerRecord
                                    {
                                        Contract = reader.GetInt32(0),
                                        ReqCode = reader.GetInt32(1),
                                        Surname = reader.GetString(2),
                                        Job = reader.GetString(3),
                                        Employer = reader.GetString(4),
                                        Add1 = reader.IsDBNull(5) ? null : reader.GetString(5),
                                        Add2 = reader.IsDBNull(6) ? null : reader.GetString(6),
                                        Add3 = reader.IsDBNull(7) ? null : reader.GetString(7),
                                        Add4 = reader.IsDBNull(8) ? null : reader.GetString(8),
                                        Pcode = reader.IsDBNull(9) ? null : reader.GetString(9),
                                        TelNoUsed = reader.IsDBNull(10) ? null : reader.GetString(10),
                                        Email = reader.IsDBNull(11) ? null : reader.GetString(11),
                                        SpokeTo = reader.IsDBNull(12) ? null : reader.GetString(12),
                                        Designation = reader.IsDBNull(13) ? null : reader.GetString(13),
                                        SpvsrName = reader.IsDBNull(14) ? null : reader.GetString(14)
                                    });
                                }
                            }
                        }

                        if (!legacyRecords.Any())
                        {
                            return BadRequest(new { Success = false, Message = "No legacy employer records were found to migrate." });
                        }

                        // Step 3: Group the flat records by Employer Name (case-insensitive) to extract unique Employers
                        var groupedEmployers = legacyRecords
                            .Where(r => !string.IsNullOrWhiteSpace(r.Employer))
                            .GroupBy(r => r.Employer.Trim(), StringComparer.OrdinalIgnoreCase);

                        int employersMigrated = 0;
                        int branchesMigrated = 0;
                        int contactsMigrated = 0;

                        foreach (var group in groupedEmployers)
                        {
                            var firstRow = group.First();
                            string companyName = group.Key;
                            string? headOfficePhone = firstRow.TelNoUsed?.Trim();
                            string? headOfficeEmail = firstRow.Email?.Trim();

                            // Insert unique Employer
                            int employerId;
                            using (var insertEmpCmd = new SqlCommand(@"
                                INSERT INTO App_Employers (CompanyName, HeadOfficePhone, HeadOfficeEmail, CreatedDate, IsActive)
                                OUTPUT INSERTED.EmployerID
                                VALUES (@CompanyName, @HeadOfficePhone, @HeadOfficeEmail, GETDATE(), 1)", connection, transaction))
                            {
                                insertEmpCmd.Parameters.Add("@CompanyName", SqlDbType.NVarChar, 255).Value = companyName;
                                insertEmpCmd.Parameters.Add("@HeadOfficePhone", SqlDbType.NVarChar, 50).Value = (object)headOfficePhone ?? DBNull.Value;
                                insertEmpCmd.Parameters.Add("@HeadOfficeEmail", SqlDbType.NVarChar, 150).Value = (object)headOfficeEmail ?? DBNull.Value;

                                employerId = (int)await insertEmpCmd.ExecuteScalarAsync();
                            }
                            employersMigrated++;

                            // Map and insert corresponding Branches under this Employer
                            foreach (var row in group)
                            {
                                var addressLine1 = string.Join(" ", new[] { row.Add1, row.Add2 }
                                    .Where(s => !string.IsNullOrWhiteSpace(s)))
                                    .Trim();

                                var branchCity = row.Add3?.Trim();
                                var branchName = !string.IsNullOrWhiteSpace(branchCity) 
                                    ? $"{branchCity} Branch" 
                                    : (!string.IsNullOrWhiteSpace(row.Add1) ? $"{row.Add1.Trim()} Branch" : "Main Branch");

                                int branchId;
                                using (var insertBranchCmd = new SqlCommand(@"
                                    INSERT INTO App_EmployerBranches (
                                        EmployerID, BranchName, AmplifinEmployerCode, 
                                        Address_Line1, Address_City, Address_PostalCode, Address_Province, 
                                        GeneralBranchPhone, GeneralBranchEmail,
                                        HR_ContactName, HR_ContactEmail, HR_ContactPhone
                                    )
                                    OUTPUT INSERTED.BranchID
                                    VALUES (
                                        @EmployerID, @BranchName, @AmplifinEmployerCode, 
                                        @Address_Line1, @Address_City, @Address_PostalCode, @Address_Province, 
                                        @GeneralBranchPhone, @GeneralBranchEmail,
                                        @HR_ContactName, @HR_ContactEmail, @HR_ContactPhone
                                    )", connection, transaction))
                                {
                                    insertBranchCmd.Parameters.Add("@EmployerID", SqlDbType.Int).Value = employerId;
                                    insertBranchCmd.Parameters.Add("@BranchName", SqlDbType.NVarChar, 255).Value = branchName;
                                    insertBranchCmd.Parameters.Add("@AmplifinEmployerCode", SqlDbType.NVarChar, 50).Value = row.ReqCode.ToString();
                                    insertBranchCmd.Parameters.Add("@Address_Line1", SqlDbType.NVarChar, 255).Value = string.IsNullOrWhiteSpace(addressLine1) ? DBNull.Value : (object)addressLine1;
                                    insertBranchCmd.Parameters.Add("@Address_City", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(branchCity) ? DBNull.Value : (object)branchCity;
                                    insertBranchCmd.Parameters.Add("@Address_PostalCode", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(row.Pcode) ? DBNull.Value : (object)row.Pcode.Trim();
                                    insertBranchCmd.Parameters.Add("@Address_Province", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(row.Add4) ? DBNull.Value : (object)row.Add4.Trim();
                                    insertBranchCmd.Parameters.Add("@GeneralBranchPhone", SqlDbType.NVarChar, 50).Value = string.IsNullOrWhiteSpace(row.TelNoUsed) ? DBNull.Value : (object)row.TelNoUsed.Trim();
                                    insertBranchCmd.Parameters.Add("@GeneralBranchEmail", SqlDbType.NVarChar, 150).Value = string.IsNullOrWhiteSpace(row.Email) ? DBNull.Value : (object)row.Email.Trim();
                                    insertBranchCmd.Parameters.Add("@HR_ContactName", SqlDbType.NVarChar, 150).Value = string.IsNullOrWhiteSpace(row.SpokeTo) ? DBNull.Value : (object)row.SpokeTo.Trim();
                                    insertBranchCmd.Parameters.Add("@HR_ContactEmail", SqlDbType.NVarChar, 150).Value = string.IsNullOrWhiteSpace(row.Email) ? DBNull.Value : (object)row.Email.Trim();
                                    insertBranchCmd.Parameters.Add("@HR_ContactPhone", SqlDbType.NVarChar, 50).Value = string.IsNullOrWhiteSpace(row.TelNoUsed) ? DBNull.Value : (object)row.TelNoUsed.Trim();

                                    branchId = (int)await insertBranchCmd.ExecuteScalarAsync();
                                }
                                branchesMigrated++;

                                // Map HR Contacts linked to this branch
                                var contactsToInsert = new List<(string Name, string? JobTitle, string? Email, string? Phone, bool IsPrimary)>();

                                // Contact 1: SpokeTo (Primary)
                                if (!string.IsNullOrWhiteSpace(row.SpokeTo))
                                {
                                    contactsToInsert.Add((
                                        row.SpokeTo.Trim(), 
                                        row.Designation?.Trim() ?? "HR Representative", 
                                        row.Email?.Trim(), 
                                        row.TelNoUsed?.Trim(), 
                                        true
                                    ));
                                }

                                // Contact 2: Surname / Job (Secondary)
                                if (!string.IsNullOrWhiteSpace(row.Surname) && 
                                    !row.Surname.Equals(row.SpokeTo, StringComparison.OrdinalIgnoreCase))
                                {
                                    contactsToInsert.Add((
                                        row.Surname.Trim(), 
                                        row.Job?.Trim() ?? "Employee", 
                                        row.Email?.Trim(), 
                                        row.TelNoUsed?.Trim(), 
                                        contactsToInsert.Count == 0 // Primary if SpokeTo wasn't present
                                    ));
                                }

                                // Contact 3: SpvsrName (Supervisor)
                                if (!string.IsNullOrWhiteSpace(row.SpvsrName) && 
                                    !row.SpvsrName.Equals(row.SpokeTo, StringComparison.OrdinalIgnoreCase) &&
                                    !row.SpvsrName.Equals(row.Surname, StringComparison.OrdinalIgnoreCase))
                                {
                                    contactsToInsert.Add((
                                        row.SpvsrName.Trim(), 
                                        "Supervisor", 
                                        null, 
                                        null, 
                                        false
                                    ));
                                }

                                foreach (var contact in contactsToInsert)
                                {
                                    using (var insertContactCmd = new SqlCommand(@"
                                        INSERT INTO App_BranchHRContacts (BranchID, FullName, JobTitle, EmailAddress, PhoneNumber, IsPrimary)
                                        VALUES (@BranchID, @FullName, @JobTitle, @EmailAddress, @PhoneNumber, @IsPrimary)", connection, transaction))
                                    {
                                        insertContactCmd.Parameters.Add("@BranchID", SqlDbType.Int).Value = branchId;
                                        insertContactCmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = contact.Name;
                                        insertContactCmd.Parameters.Add("@JobTitle", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(contact.JobTitle) ? DBNull.Value : (object)contact.JobTitle;
                                        insertContactCmd.Parameters.Add("@EmailAddress", SqlDbType.NVarChar, 150).Value = string.IsNullOrWhiteSpace(contact.Email) ? DBNull.Value : (object)contact.Email;
                                        insertContactCmd.Parameters.Add("@PhoneNumber", SqlDbType.NVarChar, 50).Value = string.IsNullOrWhiteSpace(contact.Phone) ? DBNull.Value : (object)contact.Phone;
                                        insertContactCmd.Parameters.Add("@IsPrimary", SqlDbType.Bit).Value = contact.IsPrimary;

                                        await insertContactCmd.ExecuteNonQueryAsync();
                                    }
                                    contactsMigrated++;
                                }
                            }
                        }

                        // Commit transaction
                        transaction.Commit();

                        return Ok(new 
                        { 
                            Success = true, 
                            Message = $"Successfully migrated {employersMigrated} employers, {branchesMigrated} branches, and {contactsMigrated} HR contacts."
                        });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        _db.WriteToEventLog($"Migration Error: {ex.Message}");
                        return StatusCode(500, new 
                        { 
                            Success = false, 
                            Message = "An error occurred during data migration.", 
                            Error = ex.Message 
                        });
                    }
                }
            }
        }

        private class LegacyEmployerRecord
        {
            public int Contract { get; set; }
            public int ReqCode { get; set; }
            public string Surname { get; set; } = string.Empty;
            public string Job { get; set; } = string.Empty;
            public string Employer { get; set; } = string.Empty;
            public string? Add1 { get; set; }
            public string? Add2 { get; set; }
            public string? Add3 { get; set; }
            public string? Add4 { get; set; }
            public string? Pcode { get; set; }
            public string? TelNoUsed { get; set; }
            public string? Email { get; set; }
            public string? SpokeTo { get; set; }
            public string? Designation { get; set; }
            public string? SpvsrName { get; set; }
        }

    }
}
