using DataBase;
using System.Data.SqlClient;
using System.Data;

namespace SMSWizardREST.Classes
{
    public class cls_Reports
    {
        public string GetReportQuery(string ReportName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        ReportName, ReportQuery, Reportfile
FROM            Reports
WHERE        (ReportName = @ReportName)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ReportName", SqlDbType.NVarChar).Value = ReportName;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            if (dt.Rows.Count > 0)
            {
                return dt.Rows[0][1].ToString();
            }
            else
            {
                return "";
            }
        }

    }
}
