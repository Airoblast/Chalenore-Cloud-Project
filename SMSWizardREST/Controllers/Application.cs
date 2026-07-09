using DataBase;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.Model;
using System.Data.SqlClient;
using System.Data;
using SMSWizardREST.Classes;
using static SMSWizardREST.Model.Messages;
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Reflection;
using System.IO;

namespace SMSWizardREST.Controllers
{
    [Route("/[controller]")]
    [ApiController]
    public class Application : ControllerBase
    {

        [Route("/GetApplicationAuth")]
        [HttpGet]
        public string GetApplicationAuth(string ApplicationID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
          
            ssql =
                @"SELECT        ApplicationDetails.ApplicationID, ApplicationDetails.Authno, ApplicationDetails.AuthGen, loanApplications_internal.phone_home_number, loanApplications_internal.phone_cell
FROM            ApplicationDetails INNER JOIN
                         loanApplications_internal ON ApplicationDetails.ApplicationID = loanApplications_internal.Ref_No
WHERE        (ApplicationDetails.ApplicationID = " + ApplicationID +")";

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

            if (dt.Rows.Count == 0)
            {
                return null;
            }
            else 
            {
                if(dt.Rows[0][1].ToString() == "")
                {
                    Random random = new Random();
                    int randomNumber = random.Next(100000, 999999);
                    _cf.UpdateAuthNo(ApplicationID, randomNumber.ToString());
                    //if (dt.Rows[0][3].ToString() == "")
                    //{
                        _cf.SendAuthNo(randomNumber.ToString(), dt.Rows[0][4].ToString());
                    //}
                    //else
                    //{
                    //    _cf.SendAuthNo(randomNumber.ToString(), dt.Rows[0][3].ToString());
                    //}
                 //   _cf.SendAuthNo(randomNumber.ToString(), "0824474251");
                    return randomNumber.ToString();
                }
                TimeSpan t = DateTime.Now -Convert.ToDateTime(dt.Rows[0][2].ToString());
                int min = t.Minutes;
                if (min > 10)
                {
                    Random random = new Random();
                    int randomNumber = random.Next(100000, 999999);
                    _cf.UpdateAuthNo(ApplicationID, randomNumber.ToString());
                    //if (dt.Rows[0][3].ToString() == "")
                    //{
                        _cf.SendAuthNo(randomNumber.ToString(), dt.Rows[0][4].ToString());
                    //}
                    //else
                    //{
                    //    _cf.SendAuthNo(randomNumber.ToString(), dt.Rows[0][3].ToString());
                    //}
                    
                   // _cf.SendAuthNo(randomNumber.ToString(), "0824474251");
                    return randomNumber.ToString();
                }
                return dt.Rows[0][1].ToString();
            }

           

            return null;

        }

        [Route("/GetApplicationGuid")]
        [HttpGet]
        public IActionResult GetApplicationGuid(string AccountID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
           _cf.UpdateAccGuid();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        Acc, Name, FirstInst, AccGuid
FROM            data
WHERE        (Acc = @AccID)
ORDER BY Acc";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@AccID", SqlDbType.NVarChar).Value = AccountID;

                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

           
                return Ok(dt.Rows[0][3].ToString());
           



            return null;

        }

        [Route("/GetApplicationInfo")]
        [HttpGet]
        public Mod_Application GetApplicationInfo(string ApplicationID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        ApplicationDetails.ApplicationID, loanApplications_internal.firstname1, loanApplications_internal.surname, ApplicationDetails.PrevAddress1, ApplicationDetails.PrevAddress2, ApplicationDetails.DebtReviewYes, 
                         ApplicationDetails.EmployerName, ApplicationDetails.EmployerAddress1, ApplicationDetails.EmployerAddress2, ApplicationDetails.EmployerClockNo, ApplicationDetails.EmployerOcupation, 
                         ApplicationDetails.EmployerNetSalery, ApplicationDetails.EmployerHowLong, ApplicationDetails.EmployerDepartment, ApplicationDetails.EmployerPayDate, ApplicationDetails.EmployerNameOfSupervisor, 
                         ApplicationDetails.EmployerHREmail, ApplicationDetails.SEmployerName1, ApplicationDetails.SEmployerAddress11, ApplicationDetails.SEmployerAddress21, ApplicationDetails.SEmployerClockNo1, 
                         ApplicationDetails.SEmployerOcupation1, ApplicationDetails.SEmployerNetSalery1, ApplicationDetails.SEmployerHowLong1, ApplicationDetails.SEmployerDepartment1, ApplicationDetails.SEmployerPayDate1, 
                         ApplicationDetails.SEmployerNameOfSupervisor1, ApplicationDetails.SEmployerHREmail1, ApplicationDetails.AdditionalIncome, ApplicationDetails.RelitiveName1, ApplicationDetails.RelitiveRelationship1, 
                         ApplicationDetails.RelitiveAddress11, ApplicationDetails.RelitiveAddress12, ApplicationDetails.RelitiveEmployer1, ApplicationDetails.RelitiveHome1, ApplicationDetails.RelitiveWork1, ApplicationDetails.RelitiveName2, 
                         ApplicationDetails.RelitiveRelationship2, ApplicationDetails.RelitiveAddress21, ApplicationDetails.RelitiveAddress22, ApplicationDetails.RelitiveEmployer2, ApplicationDetails.RelitiveHome2, ApplicationDetails.RelitiveWork2, 
                         ApplicationDetails.Description1, ApplicationDetails.Description2, ApplicationDetails.Description3, ApplicationDetails.Total1, ApplicationDetails.Total2, ApplicationDetails.Total3, ApplicationDetails.BankName, 
                         ApplicationDetails.Branch, ApplicationDetails.AccountNo, ApplicationDetails.AccountType, ApplicationDetails.MethodeOfPayment, ApplicationDetails.DebitOrderDate, ApplicationDetails.CustomerSig, 
                         ApplicationDetails.SpouseSig, ApplicationDetails.ConsSig, ApplicationDetails.DebitOrderAgree, ApplicationDetails.TandCAgree, ApplicationDetails.PreAgreement, ApplicationDetails.MarketingYes,
                         ApplicationDetails.DebtReviewNo,  ApplicationDetails.MarketingNo, ApplicationDetails.SalesPerson
FROM            ApplicationDetails INNER JOIN
                         IncomingMails ON ApplicationDetails.ApplicationID = IncomingMails.ApplicationNo INNER JOIN
                         loanApplications_internal ON IncomingMails.IDNo = loanApplications_internal.rsa_id
WHERE        (ApplicationDetails.ApplicationID = " + ApplicationID +")";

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

            if (dt.Rows.Count == 0)
            {
                return null;
            }
            else
            {
                Mod_Application _ap = new Mod_Application();
                _ap.ApplicationID = ApplicationID;
                _ap.Name = dt.Rows[0][1].ToString();
                _ap.Surname = dt.Rows[0][2].ToString();
                _ap.PrevAddress1 = dt.Rows[0][3].ToString();
                _ap.PrevAddress2 = dt.Rows[0][4].ToString();
                try
                {
                    _ap.DebtReview = dt.Rows[0][5].ToString();
                }
                catch { }
                _ap.EmployerName = dt.Rows[0][6].ToString();
                _ap.EmployerAddress1 = dt.Rows[0][7].ToString();
                _ap.EmployerAddress2 = dt.Rows[0][8].ToString();
                _ap.EmployerClockNo = dt.Rows[0][9].ToString();
                _ap.EmployerOcupation = dt.Rows[0][10].ToString();
                _ap.EmployerNetSalery = dt.Rows[0][11].ToString();
                _ap.EmployerHowLong = dt.Rows[0][12].ToString();
                _ap.EmployerDepartment = dt.Rows[0][13].ToString();
                _ap.EmployerPayDate = dt.Rows[0][14].ToString();
                _ap.EmployerNameOfSupervisor = dt.Rows[0][15].ToString();
                _ap.EmployerHREmail = dt.Rows[0][16].ToString();
                _ap.SEmployerName = dt.Rows[0][17].ToString();
                _ap.SEmployerAddress1 = dt.Rows[0][18].ToString();
                _ap.SEmployerAddress2 = dt.Rows[0][19].ToString();
                _ap.SEmployerClockNo = dt.Rows[0][20].ToString();
                _ap.SEmployerOcupation = dt.Rows[0][21].ToString();
                _ap.SEmployerNetSalery = dt.Rows[0][22].ToString();
                _ap.SEmployerHowLong = dt.Rows[0][23].ToString();
                _ap.SEmployerDepartment = dt.Rows[0][24].ToString();
                _ap.SEmployerPayDate = dt.Rows[0][25].ToString();
                _ap.SEmployerNameOfSupervisor = dt.Rows[0][26].ToString();
                _ap.SEmployerHREmail = dt.Rows[0][27].ToString();

                _ap.OtherIncome = dt.Rows[0][28].ToString();

                _ap.RelitiveName1 = dt.Rows[0][29].ToString();
                _ap.RelitiveRelationShip1 = dt.Rows[0][30].ToString();
                _ap.RelitiveAddress11 = dt.Rows[0][31].ToString();
                _ap.RelitiveAddress12 = dt.Rows[0][32].ToString();
                _ap.RelitiveEmployer1 = dt.Rows[0][33].ToString();
                _ap.RelitiveHome1 = dt.Rows[0][34].ToString();
                _ap.RelitiveWork1 = dt.Rows[0][35].ToString();
                _ap.RelitiveName2 = dt.Rows[0][36].ToString();
                _ap.RelitiveRelationShip2 = dt.Rows[0][37].ToString();
                _ap.RelitiveAddress21 = dt.Rows[0][38].ToString();
                _ap.RelitiveAddress22 = dt.Rows[0][39].ToString();
                _ap.RelitiveEmployer2 = dt.Rows[0][40].ToString();
                _ap.RelitiveHome2 = dt.Rows[0][41].ToString();
                _ap.RelitiveWork2 = dt.Rows[0][42].ToString();

                _ap.Description1 = dt.Rows[0][43].ToString();
                _ap.Description2 = dt.Rows[0][44].ToString();
                _ap.Description3 = dt.Rows[0][45].ToString();

                _ap.Total1 = dt.Rows[0][46].ToString();
                _ap.Total2 = dt.Rows[0][47].ToString();
                _ap.Total3 = dt.Rows[0][48].ToString();


                _ap.BankName = dt.Rows[0][49].ToString();
                _ap.Branch = dt.Rows[0][50].ToString();
                _ap.AccountNo = dt.Rows[0][51].ToString();
                _ap.AccountType = dt.Rows[0][52].ToString();
                _ap.MethodeOfPayment = dt.Rows[0][53].ToString();
                _ap.DebitOrderDate = dt.Rows[0][54].ToString();
                _ap.CustomerSig = dt.Rows[0][55].ToString();
                _ap.SpouseSig = dt.Rows[0][56].ToString();
                _ap.ConsultentSig = dt.Rows[0][57].ToString();
                try
                {
                    _ap.DebitOrderAgree = Convert.ToBoolean(dt.Rows[0][58].ToString());
                }
                catch { }
                try
                {
                    _ap.TandCAgree = Convert.ToBoolean(dt.Rows[0][59].ToString());
                }
                catch { }
                try
                {
                    _ap.PreAgreement = Convert.ToBoolean(dt.Rows[0][60].ToString());
                }
                catch { }
                try
                {
                    _ap.Marketing = dt.Rows[0][61].ToString();
                }
                catch { }

                _ap.SalesPerson = dt.Rows[0][64].ToString();
                //try
                //{
                //    _ap.DebtReviewNo = Convert.ToBoolean(dt.Rows[0][62].ToString());
                //}
                //catch { }
                //try
                //{
                //    _ap.MarketingNo = Convert.ToBoolean(dt.Rows[0][62].ToString());
                //}
                //catch { }

                return _ap;
            }



            return null;

        }

        [Route("/GetApplications")]
        [HttpGet]
        public async Task<List<Mod_Applications>> GetApplications(Int32 Page, Int32 perPage, string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT DISTINCT 
                         ApplicationDetails.ApplicationID, loanApplications_internal.firstname1, loanApplications_internal.surname, CASE WHEN ApplicationDetails.CustomerSig IS NULL THEN 'No' ELSE 'Yes' END AS CustomerSig, 
                         loanApplications_internal.phone_cell, ApplicationDetails.Authno as OTP, ApplicationDetails.CustomerSigDate, ApplicationDetails.SpouseSigDate, ApplicationDetails.ConsSigDate
FROM            ApplicationDetails INNER JOIN
                         IncomingMails ON ApplicationDetails.ApplicationID = IncomingMails.ApplicationNo INNER JOIN
                         loanApplications_internal ON IncomingMails.IDNo = loanApplications_internal.rsa_id AND ApplicationDetails.ApplicationID = loanApplications_internal.Ref_No
WHERE        (ApplicationDetails.ApplicationID  like '%" + Search +"%')";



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
            List<Mod_Applications> userListList = new List<Mod_Applications>();
            Mod_Applications userList = new Mod_Applications();
            List<Mod_Application> _WhatsAppMessage = new List<Mod_Application>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Mod_Application users = new Mod_Application();
                    users.ApplicationID = dt.Rows[i]["ApplicationID"].ToString();
                    users.Name = dt.Rows[i]["firstname1"].ToString();
                    users.Surname = dt.Rows[i]["surname"].ToString();
                    users.CustomerSig = dt.Rows[i]["CustomerSig"].ToString();
                    users.Description1 = dt.Rows[i]["OTP"].ToString();
                    users.Description2 = dt.Rows[i]["phone_cell"].ToString();
                    users.ConsultentSig = dt.Rows[i]["ConsSigDate"].ToString();
                    users.SpouseSig = dt.Rows[i]["SpouseSigDate"].ToString();
                    users.CustomerSig = dt.Rows[i]["CustomerSigDate"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList._Application = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetApplicationsNew")]
        [HttpGet]
        public async Task<ActionResult> GetApplicationsNew()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT DISTINCT 
                         ApplicationDetails.ApplicationID, loanApplications_internal.firstname1, loanApplications_internal.surname, CASE WHEN ApplicationDetails.CustomerSig IS NULL THEN 'No' ELSE 'Yes' END AS CustomerSig, 
                         loanApplications_internal.phone_cell, ApplicationDetails.Authno as OTP, ApplicationDetails.CustomerSigDate, ApplicationDetails.SpouseSigDate, ApplicationDetails.ConsSigDate
FROM            ApplicationDetails INNER JOIN
                         IncomingMails ON ApplicationDetails.ApplicationID = IncomingMails.ApplicationNo INNER JOIN
                         loanApplications_internal ON IncomingMails.IDNo = loanApplications_internal.rsa_id AND ApplicationDetails.ApplicationID = loanApplications_internal.Ref_No
ORDER BY ApplicationDetails.ApplicationID DESC";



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
            List<Mod_Applications> userListList = new List<Mod_Applications>();
            Mod_Applications userList = new Mod_Applications();
            List<Mod_Application> _WhatsAppMessage = new List<Mod_Application>();

            foreach (DataRow row in dt.Rows)
            {
                try
                {
                    string Shortmsg;
                    Mod_Application users = new Mod_Application();
                    users.ApplicationID = row["ApplicationID"].ToString();
                    users.Name = row["firstname1"].ToString();
                    users.Surname = row["surname"].ToString();
                    
                    users.Description1 = row["OTP"].ToString();
                    users.Description2 = row["phone_cell"].ToString();
                    users.ConsultentSig = row["ConsSigDate"].ToString();
                    users.SpouseSig = row["SpouseSigDate"].ToString();
                    users.CustomerSig = row["CustomerSigDate"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }


            return Ok(_WhatsAppMessage);



        }


        [Route("/GetApplicationsNewToProcess")]
        [HttpGet]
        public async Task<ActionResult> GetApplicationsNewToProcess()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT DISTINCT 
                         ApplicationDetails.ApplicationID, loanApplications_internal.firstname1, loanApplications_internal.surname, CASE WHEN ApplicationDetails.CustomerSig IS NULL THEN 'No' ELSE 'Yes' END AS CustomerSig, 
                         loanApplications_internal.phone_cell, ApplicationDetails.Authno as OTP, ApplicationDetails.CustomerSigDate, ApplicationDetails.SpouseSigDate, ApplicationDetails.ConsSigDate
FROM            ApplicationDetails INNER JOIN
                         IncomingMails ON ApplicationDetails.ApplicationID = IncomingMails.ApplicationNo INNER JOIN
                         loanApplications_internal ON IncomingMails.IDNo = loanApplications_internal.rsa_id AND ApplicationDetails.ApplicationID = loanApplications_internal.Ref_No
Where (Status is Null)
ORDER BY ApplicationDetails.ApplicationID DESC";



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
            List<Mod_Applications> userListList = new List<Mod_Applications>();
            Mod_Applications userList = new Mod_Applications();
            List<Mod_Application> _WhatsAppMessage = new List<Mod_Application>();

            foreach (DataRow row in dt.Rows)
            {
                try
                {
                    string Shortmsg;
                    Mod_Application users = new Mod_Application();
                    users.ApplicationID = row["ApplicationID"].ToString();
                    users.Name = row["firstname1"].ToString();
                    users.Surname = row["surname"].ToString();

                    users.Description1 = row["OTP"].ToString();
                    users.Description2 = row["phone_cell"].ToString();
                    users.ConsultentSig = row["ConsSigDate"].ToString();
                    users.SpouseSig = row["SpouseSigDate"].ToString();
                    users.CustomerSig = row["CustomerSigDate"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }


            return Ok(_WhatsAppMessage);



        }

        [Route("/GetApplicationFiles")]
        [HttpGet]
        public async Task<ActionResult> GetApplicationsFiles(string ApplicationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        ApplicationID, DocumentType, URL
FROM            ApplicationFiles
Where (ApplicationID = @ApplicationID)";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ApplicationID", SqlDbType.NVarChar).Value = ApplicationID;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            cls_ChalenoreFinance _ChalenoreFinance = new cls_ChalenoreFinance();

            List<mod_ApplicationFiles> _ApplicationFiles = new List<mod_ApplicationFiles>();

            foreach (DataRow row in dt.Rows)
            {
                try
                {
                    
                    mod_ApplicationFiles users = new mod_ApplicationFiles();
                    users.ApplicationID = row["ApplicationID"].ToString();
                    users.DocumentType = row["DocumentType"].ToString();
                    users.URL = row["URL"].ToString();

                    _ApplicationFiles.Add(users);
                }
                catch
                {

                }





            }


            return Ok(_ApplicationFiles);



        }

        [Route("/PostApplication")]
        [HttpPost]
        public async Task<MessagePut> postApplication(Mod_Application _ap)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       ApplicationDetails
SET                PrevAddress1 = @PrevAddress1, PrevAddress2 = @PrevAddress2, DebtReviewYes = @DebtReview, EmployerName = @EmployerName, EmployerAddress1 = @EmployerAddress1, EmployerAddress2 = @EmployerAddress2, 
                         EmployerClockNo = @EmployerClockNo, EmployerOcupation = @EmployerOcupation, EmployerNetSalery = @EmployerNetSalery, EmployerHowLong = @EmployerHowLong, EmployerDepartment = @EmployerDepartment, 
                         EmployerPayDate = @EmployerPayDate, EmployerNameOfSupervisor = @EmployerNameOfSupervisor, EmployerHREmail = @EmployerHREmail, SEmployerName1 = @SEmployerName, 
                         SEmployerAddress11 = @SEmployerAddress1, SEmployerAddress21 = @SEmployerAddress2, SEmployerClockNo1 = @SEmployerClockNo, SEmployerOcupation1 = @SEmployerOcupation, 
                         SEmployerNetSalery1 = @SEmployerNetSalery, SEmployerHowLong1 = @SEmployerHowLong, SEmployerDepartment1 = @SEmployerDepartment, SEmployerPayDate1 = @SEmployerPayDate, 
                         SEmployerNameOfSupervisor1 = @SEmployerNameOfSupervisor, SEmployerHREmail1 = @SEmployerHREmail, AdditionalIncome = @OtherIncome, RelitiveName1 = @RelitiveName1, 
                         RelitiveRelationship1 = @RelitiveRelationship1, RelitiveAddress11 = @RelitiveAddress11, RelitiveAddress12 = @RelitiveAddress12, RelitiveEmployer1 = @RelitiveEmployer1, RelitiveHome1 = @RelitiveHome1, 
                         RelitiveWork1 = @RelitiveWork1, RelitiveName2 = @RelitiveName2, RelitiveRelationship2 = @RelitiveRelationship2, RelitiveAddress21 = @RelitiveAddress21, RelitiveAddress22 = @RelitiveAddress22, 
                         RelitiveEmployer2 = @RelitiveEmployer2, RelitiveHome2 = @RelitiveHome2, RelitiveWork2 = @RelitiveWork2, Description1 = @Description1, Description2 = @Description2, Description3 = @Description3, Total1 = @Total1, 
                         Total2 = @Total2, Total3 = @Total3, BankName = @BankName, Branch = @Branch, AccountNo = @AccountNo, AccountType = @AccountType, MethodeOfPayment = @MethodeOfPayment, DebitOrderDate = @DebitOrderDate, 
                         DebitOrderAgree = @DebitOrderAgree, TandCAgree = @TandCAgree, PreAgreement = @PreAgreement, MarketingYes = @Marketing, SalesPerson = @SalesPerson, PopiYes = @Popi
WHERE        (ApplicationID = @ApplicationID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
                DataTable dtc = await _cf.getTableNames("ApplicationDetails");

               
                    foreach (PropertyInfo property in _ap.GetType().GetProperties())
                    {
                        var Key = property.Name;
                        var Value = property.GetValue(_ap, null);
                    if(Value == "" || Value == null)
                    {
                        cmd.Parameters.Add("@" + Key, SqlDbType.NVarChar).Value = DBNull.Value;
                    }
                    else
                    {
                        cmd.Parameters.Add("@" + Key, SqlDbType.NVarChar).Value = Value;
                    }
                    }
                





                try
                {
                    cmd.ExecuteNonQuery();
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = true;
                    //MessagePut _msg = new MessagePut();
                    //_msg.success = true;
                    //_MessagePut.Add(_msg);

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

        [Route("/postApplicationDone")]
        [HttpPost]
        public async Task<MessagePut> postApplicationDone(string ApplicationID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       ApplicationDetails
SET                Status = 'Done'
WHERE        (ApplicationID = @ApplicationID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
                DataTable dtc = await _cf.getTableNames("ApplicationDetails");


               
                        cmd.Parameters.Add("@ApplicationID", SqlDbType.NVarChar).Value = ApplicationID;
                    

                try
                {
                    cmd.ExecuteNonQuery();
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = true;
                    //MessagePut _msg = new MessagePut();
                    //_msg.success = true;
                    //_MessagePut.Add(_msg);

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

        [Route("/PostCellNoApplication")]
        [HttpPost]
        public async Task<MessagePut> PostCellNoApplication(Mod_Application _ap)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       loanApplications_internal
SET                phone_cell = @CellNo
FROM            ApplicationDetails INNER JOIN
                         IncomingMails ON ApplicationDetails.ApplicationID = IncomingMails.ApplicationNo INNER JOIN
                         loanApplications_internal ON IncomingMails.IDNo = loanApplications_internal.rsa_id AND ApplicationDetails.ApplicationID = loanApplications_internal.Ref_No
WHERE        (ApplicationDetails.ApplicationID = @ApplicationID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
                DataTable dtc = await _cf.getTableNames("ApplicationDetails");


               
                        cmd.Parameters.Add("@ApplicationID", SqlDbType.NVarChar).Value = _ap.ApplicationID;
                cmd.Parameters.Add("@CellNo", SqlDbType.NVarChar).Value = _ap.Description2;







                try
                {
                    cmd.ExecuteNonQuery();
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = true;
                    //MessagePut _msg = new MessagePut();
                    //_msg.success = true;
                    //_MessagePut.Add(_msg);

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

        [Route("/PostResendOTP")]
        [HttpPost]
        public async Task<MessagePut> PostResendOTP(Mod_Application _ap)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSend
                         (Cell, Msg, EMS, SendBy, SendAsSMS, Type)
VALUES        (@Cell,@Msg, 0, 'Authentication', 'True', 'text')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
                string CellNo = _ap.Description2;
                if (CellNo.StartsWith("27"))
                {

                }
                else
                {

                    if (CellNo.StartsWith("0"))
                    {
                        CellNo = CellNo.Substring(1, 9);
                    }
                    CellNo = "27" + CellNo;
                }


                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = CellNo;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = "Authentication ID: " + _ap.Description1;







                try
                {
                    cmd.ExecuteNonQuery();
                    MessagePut _MessagePut = new MessagePut();
                    _MessagePut.success = true;
                    //MessagePut _msg = new MessagePut();
                    //_msg.success = true;
                    //_MessagePut.Add(_msg);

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

        [Route("/PostFile")]
        [HttpPost]
        public async Task<MessagePut> PostFile(Fileupload _Team)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO ApplicationFiles
                         (ApplicationID, DocumentType, URL)
VALUES        (@ApplicationID,@DocType,@URL)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ApplicationID", SqlDbType.NVarChar).Value = _Team.ApplicationID;
                cmd.Parameters.Add("@DocType", SqlDbType.NVarChar).Value = _Team.DocumentType;
                cmd.Parameters.Add("@URL", SqlDbType.NVarChar).Value = _Team.URL;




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

        [Route("/PostSignature")]
        [HttpPost]
        public async Task<MessagePut> PostSignature(Signature _Sig)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if(_Sig.SignatureType == "Customer")
            {
                ssql =
    @"UPDATE       ApplicationDetails
SET                CustomerSig = @Sig, CustomerSigDate = GETDATE()
WHERE        (ApplicationID = @ApplicationID)";
            }
            if (_Sig.SignatureType == "Spouse")
            {
                ssql =
    @"UPDATE       ApplicationDetails
SET                SpouseSig = @Sig, SpouseSigDate = GETDATE()
WHERE        (ApplicationID = @ApplicationID)";
            }
            if (_Sig.SignatureType == "Consultant")
            {
                ssql =
    @"UPDATE       ApplicationDetails
SET                ConsSig = @Sig, ConsSigDate = GETDATE()
WHERE        (ApplicationID = @ApplicationID)";
            }

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ApplicationID", SqlDbType.NVarChar).Value = _Sig.ApplicationID;
                cmd.Parameters.Add("@Sig", SqlDbType.NVarChar).Value = _Sig.SignatureBase64;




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

        [Route("/PostResetSignature")]
        [HttpPost]
        public async Task<MessagePut> PostResetSignature(Signature _Sig)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (_Sig.SignatureType == "Customer")
            {
                ssql =
    @"UPDATE       ApplicationDetails
SET                CustomerSig = NULL, CustomerSigDate = NULL
WHERE        (ApplicationID = @ApplicationID)";
            }
            if (_Sig.SignatureType == "Spouse")
            {
                ssql =
    @"UPDATE       ApplicationDetails
SET                SpouseSig = NULL, SpouseSigDate = NULL
WHERE        (ApplicationID = @ApplicationID)";
            }
            if (_Sig.SignatureType == "Consultant")
            {
                ssql =
    @"UPDATE       ApplicationDetails
SET                ConsSig = NULL, ConsSigDate = NULL
WHERE        (ApplicationID = @ApplicationID)";
            }

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ApplicationID", SqlDbType.NVarChar).Value = _Sig.ApplicationID;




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

        [Route("/PostPreview")]
        [HttpPost]
        public async Task<MessagePut> PostPreview(ApplictionPreview _Sig)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
           
                ssql =
    @"INSERT INTO ApplicationPreview
                         (AccountID, DateTimeRequest)
VALUES        (@AccountID, GETDATE())";
            

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@AccountID", SqlDbType.NVarChar).Value = _Sig.ApplicationID;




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

        [Route("/GetUploadedfiles")]
        [HttpGet]
        public async Task<List<Fileuploads>> GetUploadedfiles(Int32 Page, Int32 perPage, string AccountNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT ApplicationFiles.ApplicationID, ApplicationFiles.DocumentType, ApplicationFiles.URL
FROM     ApplicationFiles INNER JOIN
                  ApplicationDetails ON ApplicationFiles.ApplicationID = cast(ApplicationDetails.ApplicationID as varchar)
WHERE  (ApplicationDetails.ApplicationGuid = @AccountNo)";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@AccountNo", SqlDbType.NVarChar).Value = AccountNo;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }


            List<Fileuploads> userListList = new List<Fileuploads>();
            Fileuploads userList = new Fileuploads();
            List<Fileupload> _WhatsAppMessage = new List<Fileupload>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Fileupload users = new Fileupload();
                    users.ApplicationID = dt.Rows[i]["ApplicationID"].ToString();
                    users.DocumentType = dt.Rows[i]["DocumentType"].ToString();
                    users.URL = dt.Rows[i]["URL"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Fileupload = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetUploadedfilesID")]
        [HttpGet]
        public async Task<List<Fileuploads>> GetUploadedfilesID(Int32 Page, Int32 perPage, string AccountNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT ApplicationFiles.ApplicationID, ApplicationFiles.DocumentType, ApplicationFiles.URL
FROM     ApplicationFiles INNER JOIN
                  ApplicationDetails ON ApplicationFiles.ApplicationID = cast(ApplicationDetails.ApplicationID as varchar)
WHERE  (ApplicationDetails.ApplicationID = @AccountNo)";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@AccountNo", SqlDbType.NVarChar).Value = AccountNo;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }


            List<Fileuploads> userListList = new List<Fileuploads>();
            Fileuploads userList = new Fileuploads();
            List<Fileupload> _WhatsAppMessage = new List<Fileupload>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    Fileupload users = new Fileupload();
                    users.ApplicationID = dt.Rows[i]["ApplicationID"].ToString();
                    users.DocumentType = dt.Rows[i]["DocumentType"].ToString();
                    users.URL = dt.Rows[i]["URL"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.Fileupload = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }


        /////////// New Encripted Application No in URL ////////////////
        ///

        [Route("/GetApplicationAuthGUID")]
        [HttpGet]
        public string GetApplicationAuthGUID(string ApplicationID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        ApplicationDetails.ApplicationID, ApplicationDetails.Authno, ApplicationDetails.AuthGen, loanApplications_internal.phone_home_number, loanApplications_internal.phone_cell
FROM            ApplicationDetails INNER JOIN
                         loanApplications_internal ON ApplicationDetails.ApplicationID = loanApplications_internal.Ref_No
WHERE        (ApplicationDetails.ApplicationGuid = '" + ApplicationID + "')";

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

            if (dt.Rows.Count == 0)
            {
                return null;
            }
            else
            {
                if (dt.Rows[0][1].ToString() == "")
                {
                    Random random = new Random();
                    int randomNumber = random.Next(100000, 999999);
                    _cf.UpdateAuthNo(dt.Rows[0][0].ToString(), randomNumber.ToString());
                    //if (dt.Rows[0][3].ToString() == "")
                    //{
                    _cf.SendAuthNo(randomNumber.ToString(), dt.Rows[0][4].ToString());
                    //}
                    //else
                    //{
                    //    _cf.SendAuthNo(randomNumber.ToString(), dt.Rows[0][3].ToString());
                    //}
                    //   _cf.SendAuthNo(randomNumber.ToString(), "0824474251");
                    return randomNumber.ToString();
                }
                TimeSpan t = DateTime.Now - Convert.ToDateTime(dt.Rows[0][2].ToString());
                int min = t.Minutes;
                if (min > 10)
                {
                    Random random = new Random();
                    int randomNumber = random.Next(100000, 999999);
                    _cf.UpdateAuthNo(dt.Rows[0][0].ToString(), randomNumber.ToString());
                    //if (dt.Rows[0][3].ToString() == "")
                    //{
                    _cf.SendAuthNo(randomNumber.ToString(), dt.Rows[0][4].ToString());
                    //}
                    //else
                    //{
                    //    _cf.SendAuthNo(randomNumber.ToString(), dt.Rows[0][3].ToString());
                    //}

                    // _cf.SendAuthNo(randomNumber.ToString(), "0824474251");
                    return randomNumber.ToString();
                }
                return dt.Rows[0][1].ToString();
            }



            return null;

        }

        [Route("/GetApplicationInfoGUID")]
        [HttpGet]
        public Mod_Application GetApplicationInfoGUID(string ApplicationID)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        ApplicationDetails.ApplicationID, loanApplications_internal.firstname1, loanApplications_internal.surname, ApplicationDetails.PrevAddress1, ApplicationDetails.PrevAddress2, ApplicationDetails.DebtReviewYes, 
                         ApplicationDetails.EmployerName, ApplicationDetails.EmployerAddress1, ApplicationDetails.EmployerAddress2, ApplicationDetails.EmployerClockNo, ApplicationDetails.EmployerOcupation, 
                         ApplicationDetails.EmployerNetSalery, ApplicationDetails.EmployerHowLong, ApplicationDetails.EmployerDepartment, ApplicationDetails.EmployerPayDate, ApplicationDetails.EmployerNameOfSupervisor, 
                         ApplicationDetails.EmployerHREmail, ApplicationDetails.SEmployerName1, ApplicationDetails.SEmployerAddress11, ApplicationDetails.SEmployerAddress21, ApplicationDetails.SEmployerClockNo1, 
                         ApplicationDetails.SEmployerOcupation1, ApplicationDetails.SEmployerNetSalery1, ApplicationDetails.SEmployerHowLong1, ApplicationDetails.SEmployerDepartment1, ApplicationDetails.SEmployerPayDate1, 
                         ApplicationDetails.SEmployerNameOfSupervisor1, ApplicationDetails.SEmployerHREmail1, ApplicationDetails.AdditionalIncome, ApplicationDetails.RelitiveName1, ApplicationDetails.RelitiveRelationship1, 
                         ApplicationDetails.RelitiveAddress11, ApplicationDetails.RelitiveAddress12, ApplicationDetails.RelitiveEmployer1, ApplicationDetails.RelitiveHome1, ApplicationDetails.RelitiveWork1, ApplicationDetails.RelitiveName2, 
                         ApplicationDetails.RelitiveRelationship2, ApplicationDetails.RelitiveAddress21, ApplicationDetails.RelitiveAddress22, ApplicationDetails.RelitiveEmployer2, ApplicationDetails.RelitiveHome2, ApplicationDetails.RelitiveWork2, 
                         ApplicationDetails.Description1, ApplicationDetails.Description2, ApplicationDetails.Description3, ApplicationDetails.Total1, ApplicationDetails.Total2, ApplicationDetails.Total3, ApplicationDetails.BankName, 
                         ApplicationDetails.Branch, ApplicationDetails.AccountNo, ApplicationDetails.AccountType, ApplicationDetails.MethodeOfPayment, ApplicationDetails.DebitOrderDate, ApplicationDetails.CustomerSig, 
                         ApplicationDetails.SpouseSig, ApplicationDetails.ConsSig, ApplicationDetails.DebitOrderAgree, ApplicationDetails.TandCAgree, ApplicationDetails.PreAgreement, ApplicationDetails.MarketingYes,
                         ApplicationDetails.DebtReviewNo,  ApplicationDetails.MarketingNo, ApplicationDetails.SalesPerson
FROM            ApplicationDetails INNER JOIN
                         IncomingMails ON ApplicationDetails.ApplicationID = IncomingMails.ApplicationNo INNER JOIN
                         loanApplications_internal ON IncomingMails.IDNo = loanApplications_internal.rsa_id
WHERE        (ApplicationDetails.ApplicationGuid = '" + ApplicationID + "')";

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

            if (dt.Rows.Count == 0)
            {
                return null;
            }
            else
            {
                Mod_Application _ap = new Mod_Application();
                _ap.ApplicationID = dt.Rows[0][0].ToString();
                _ap.Name = dt.Rows[0][1].ToString();
                _ap.Surname = dt.Rows[0][2].ToString();
                _ap.PrevAddress1 = dt.Rows[0][3].ToString();
                _ap.PrevAddress2 = dt.Rows[0][4].ToString();
                try
                {
                    _ap.DebtReview = dt.Rows[0][5].ToString();
                }
                catch { }
                _ap.EmployerName = dt.Rows[0][6].ToString();
                _ap.EmployerAddress1 = dt.Rows[0][7].ToString();
                _ap.EmployerAddress2 = dt.Rows[0][8].ToString();
                _ap.EmployerClockNo = dt.Rows[0][9].ToString();
                _ap.EmployerOcupation = dt.Rows[0][10].ToString();
                _ap.EmployerNetSalery = dt.Rows[0][11].ToString();
                _ap.EmployerHowLong = dt.Rows[0][12].ToString();
                _ap.EmployerDepartment = dt.Rows[0][13].ToString();
                _ap.EmployerPayDate = dt.Rows[0][14].ToString();
                _ap.EmployerNameOfSupervisor = dt.Rows[0][15].ToString();
                _ap.EmployerHREmail = dt.Rows[0][16].ToString();
                _ap.SEmployerName = dt.Rows[0][17].ToString();
                _ap.SEmployerAddress1 = dt.Rows[0][18].ToString();
                _ap.SEmployerAddress2 = dt.Rows[0][19].ToString();
                _ap.SEmployerClockNo = dt.Rows[0][20].ToString();
                _ap.SEmployerOcupation = dt.Rows[0][21].ToString();
                _ap.SEmployerNetSalery = dt.Rows[0][22].ToString();
                _ap.SEmployerHowLong = dt.Rows[0][23].ToString();
                _ap.SEmployerDepartment = dt.Rows[0][24].ToString();
                _ap.SEmployerPayDate = dt.Rows[0][25].ToString();
                _ap.SEmployerNameOfSupervisor = dt.Rows[0][26].ToString();
                _ap.SEmployerHREmail = dt.Rows[0][27].ToString();

                _ap.OtherIncome = dt.Rows[0][28].ToString();

                _ap.RelitiveName1 = dt.Rows[0][29].ToString();
                _ap.RelitiveRelationShip1 = dt.Rows[0][30].ToString();
                _ap.RelitiveAddress11 = dt.Rows[0][31].ToString();
                _ap.RelitiveAddress12 = dt.Rows[0][32].ToString();
                _ap.RelitiveEmployer1 = dt.Rows[0][33].ToString();
                _ap.RelitiveHome1 = dt.Rows[0][34].ToString();
                _ap.RelitiveWork1 = dt.Rows[0][35].ToString();
                _ap.RelitiveName2 = dt.Rows[0][36].ToString();
                _ap.RelitiveRelationShip2 = dt.Rows[0][37].ToString();
                _ap.RelitiveAddress21 = dt.Rows[0][38].ToString();
                _ap.RelitiveAddress22 = dt.Rows[0][39].ToString();
                _ap.RelitiveEmployer2 = dt.Rows[0][40].ToString();
                _ap.RelitiveHome2 = dt.Rows[0][41].ToString();
                _ap.RelitiveWork2 = dt.Rows[0][42].ToString();

                _ap.Description1 = dt.Rows[0][43].ToString();
                _ap.Description2 = dt.Rows[0][44].ToString();
                _ap.Description3 = dt.Rows[0][45].ToString();

                _ap.Total1 = dt.Rows[0][46].ToString();
                _ap.Total2 = dt.Rows[0][47].ToString();
                _ap.Total3 = dt.Rows[0][48].ToString();


                _ap.BankName = dt.Rows[0][49].ToString();
                _ap.Branch = dt.Rows[0][50].ToString();
                _ap.AccountNo = dt.Rows[0][51].ToString();
                _ap.AccountType = dt.Rows[0][52].ToString();
                _ap.MethodeOfPayment = dt.Rows[0][53].ToString();
                _ap.DebitOrderDate = dt.Rows[0][54].ToString();
                _ap.CustomerSig = dt.Rows[0][55].ToString();
                _ap.SpouseSig = dt.Rows[0][56].ToString();
                _ap.ConsultentSig = dt.Rows[0][57].ToString();
                try
                {
                    _ap.DebitOrderAgree = Convert.ToBoolean(dt.Rows[0][58].ToString());
                }
                catch { }
                try
                {
                    _ap.TandCAgree = Convert.ToBoolean(dt.Rows[0][59].ToString());
                }
                catch { }
                try
                {
                    _ap.PreAgreement = Convert.ToBoolean(dt.Rows[0][60].ToString());
                }
                catch { }
                try
                {
                    _ap.Marketing = dt.Rows[0][61].ToString();
                }
                catch { }

                _ap.SalesPerson = dt.Rows[0][64].ToString();
                //try
                //{
                //    _ap.DebtReviewNo = Convert.ToBoolean(dt.Rows[0][62].ToString());
                //}
                //catch { }
                //try
                //{
                //    _ap.MarketingNo = Convert.ToBoolean(dt.Rows[0][62].ToString());
                //}
                //catch { }

                return _ap;
            }



            return null;

        }


        [Route("/PostRating")]
        [HttpPost]
        public async Task<MessagePut> PostRating(ApplictionRating _Sig)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
@"INSERT INTO Ratings
                         (ApplicationGuid, Rating, Comment)
VALUES        (@AppGuid,@Rating,@Comment)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@AppGuid", SqlDbType.NVarChar).Value = _Sig.ApplicationID;
                cmd.Parameters.Add("@Rating", SqlDbType.NVarChar).Value = _Sig.Rating;
                cmd.Parameters.Add("@Comment", SqlDbType.NVarChar).Value = _Sig.Comment;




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


    }
}
