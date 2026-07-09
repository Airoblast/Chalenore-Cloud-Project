using DataBase;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.Model;
using System.Data.SqlClient;
using System.Data;
using SMSWizardREST.Classes;
using Microsoft.AspNetCore.Authorization;
using System.Linq;

namespace SMSWizardREST.Controllers
{
    [Authorize]
    [Route("[controller]")]
    [ApiController]
    public class Reports : ControllerBase
    {
        [Route("/GetSharedReportData")]
        [HttpPost]
        public List<SharedReportData> GetSharedReportData(SharedReport_Name _Parameters)
        {
            clsDatabase _db = new clsDatabase();
            cls_Reports _Reports = new cls_Reports();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql = _Reports.GetReportQuery(_Parameters.ReportName);
            ssql = ssql.Replace("#v1", _Parameters.Text1);
            ssql = ssql.Replace("#v2", _Parameters.Text2);
            ssql = ssql.Replace("#d1", _Parameters.Date1);
            ssql = ssql.Replace("#d2", _Parameters.Date2);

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



            List<SharedReportData> userList = new List<SharedReportData>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                SharedReportData users = new SharedReportData();
                try
                {
                    users.f1 = dt.Rows[i]["f1"].ToString();
                }
                catch {}
                try
                {
                    users.f2 = dt.Rows[i]["f2"].ToString();
                }
                catch { }
                try
                {
                    users.f3 = dt.Rows[i]["f3"].ToString();
                }
                catch { }
                try
                {
                    users.f4 = dt.Rows[i]["f4"].ToString();
                }
                catch { }
                try
                {
                    users.f5 = dt.Rows[i]["f5"].ToString();
                }
                catch { }
                try
                {
                    users.f6 = dt.Rows[i]["f6"].ToString();
                }
                catch { }
                try
                {
                    users.f7 = dt.Rows[i]["f7"].ToString();
                }
                catch { }
                try
                {
                    users.f8 = dt.Rows[i]["f8"].ToString();
                }
                catch { }
                try
                {
                    users.f9 = dt.Rows[i]["f9"].ToString();
                }
                catch { }
                try
                {
                    users.f10 = dt.Rows[i]["f10"].ToString();
                }
                catch { }


                userList.Add(users);

                
            }
            return userList;

        }

        [Route("/GetDynamicReports")]
        [HttpGet]
        public async Task<List<SharedReport_Name>> GetDynamicReports()
        {
            clsDatabase _db = new clsDatabase();
            string ssql = "SELECT ReportName, V1, V2, D1, D2, reportfile, Parameters, ISNULL(IsExcel, 0) as IsExcel FROM Reports WHERE isWizard = 1  AND (NOT (Parameters IS NULL)) ";

            DataTable dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                SqlDataAdapter da = new SqlDataAdapter(ssql, connection);
                da.Fill(dt);
            }

            List<SharedReport_Name> reportList = new List<SharedReport_Name>();
            foreach (DataRow row in dt.Rows)
            {
                reportList.Add(new SharedReport_Name
                {
                    ReportName = row["ReportName"].ToString(),
                    ReportFile = row["reportfile"].ToString(),
                    Parameters = row["Parameters"].ToString(),
                    IsExcel = Convert.ToBoolean(row["IsExcel"])
                });
            }
            return reportList;
        }

        [Route("/GetReports")]
        [HttpGet]
        public async Task<List<SharedReportNames>> GetReports(Int32 Page, Int32 perPage,string UserID , string? Search)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            if(UserID == "Carel" || UserID == "Debbie" || UserID == "Vera")
            {
                ssql =
          @"SELECT        ReportName, V1, V2, D1, D2, reportfile
FROM            Reports
Where (ReportName Like '%" + Search + "%')";
            }
            else
            {
                ssql =
          @"SELECT        ReportName, V1, V2, D1, D2, reportfile
FROM            Reports
Where (V1 = 'true')";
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


            List<SharedReportNames> userListList = new List<SharedReportNames>();
            SharedReportNames userList = new SharedReportNames();
            List<SharedReport_Name> _WhatsAppMessage = new List<SharedReport_Name>();
            Int32 recordstart = Page * perPage;
            for (int i = recordstart; i < perPage + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    SharedReport_Name users = new SharedReport_Name();
                    users.ReportName = dt.Rows[i]["ReportName"].ToString();
                    users.Text1 = dt.Rows[i]["V1"].ToString();
                    users.Text2 = dt.Rows[i]["V2"].ToString();
                    users.Date1 = dt.Rows[i]["D1"].ToString();
                    users.Date2 = dt.Rows[i]["D2"].ToString();
                    users.ReportFile = dt.Rows[i]["Reportfile"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / perPage);
            userList.page = Page;
            userList.ReportName = _WhatsAppMessage;
            userList.perPage = perPage;

            userListList.Add(userList);

            return userListList;



        }

        [Route("/GetReportsNew")]
        [HttpGet]
        public async Task<List<SharedReport_Name>> GetReportsNew( string UserID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            if (UserID == "Carel" || UserID == "Debbie" || UserID == "Vera")
            {
                ssql =
          @"SELECT        ReportName, V1, V2, D1, D2, reportfile
FROM            Reports";
            }
            else
            {
                ssql =
          @"SELECT        ReportName, V1, V2, D1, D2, reportfile
FROM            Reports
Where (V1 = 'true')";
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


 
            List<SharedReport_Name> _WhatsAppMessage = new List<SharedReport_Name>();

            foreach (DataRow dr in dt.Rows) {

                try
                {
                    string Shortmsg;
                    SharedReport_Name users = new SharedReport_Name();
                    users.ReportName = dr["ReportName"].ToString();
                    users.Text1 = dr["V1"].ToString();
                    users.Text2 = dr["V2"].ToString();
                    users.Date1 = dr["D1"].ToString();
                    users.Date2 = dr["D2"].ToString();
                    users.ReportFile = dr["Reportfile"].ToString();


                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }
            }
               





            
           

            return _WhatsAppMessage;



        }

    }
}
