using HeroHubRest.Classes;
using System.Data.SqlClient;
using System.Data;

namespace HeroHubRest.Classes
{
    public class cls_Reports
    {
        private readonly clsDatabase _db;
        public cls_Reports(clsDatabase db)
        {
            _db = db;
        }

        public string GetReportQuery(string ReportName)
        {
            SqlCommand cmd = new SqlCommand();
            DataTable dt = new DataTable();
            string ssql = @"SELECT ReportName, ReportQuery, Reportfile FROM Reports WHERE (ReportName = @ReportName)";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ReportName", SqlDbType.NVarChar).Value = ReportName;
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }

            if (dt.Rows.Count > 0)
            {
                return dt.Rows[0]["ReportQuery"].ToString();
            }
            return "";
        }
    }
}

