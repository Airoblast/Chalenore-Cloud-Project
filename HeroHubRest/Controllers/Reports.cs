using HeroHubRest.Classes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.Model;
using System.Data.SqlClient;
using System.Data;

using Microsoft.AspNetCore.Authorization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace HeroHubRest.Controllers
{
    [Authorize]
    [ApiController]
    public class Reports : ControllerBase
    {
        private readonly clsDatabase _db;
        public Reports(clsDatabase db)
        {
            _db = db;
        }

        [Route("/GetDynamicReports")]
        [HttpGet]
        public async Task<List<SharedReport_Name>> GetDynamicReports()
        {
            var roles = User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(c => c.Value).ToList();
            if (!roles.Any())
            {
                var roleClaim = User.FindFirst("role")?.Value;
                if (roleClaim != null) roles.Add(roleClaim);
            }

            if (!roles.Any())
            {
                return new List<SharedReport_Name>();
            }

            // Check if user is a SubRep or Partner
            string userId = User.FindFirst("UserID")?.Value;
            bool isSubRep = false;
            bool isPartner = roles.Contains("Partner", StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(userId))
            {
                string checkSubRepSql = "SELECT ISNULL(IsSubRep, 0), Role FROM PWords WHERE ID = @UserID";
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (SqlCommand cmd = new SqlCommand(checkSubRepSql, connection))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        await connection.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var val = reader.GetValue(0);
                                isSubRep = val != null && (val is bool b ? b : Convert.ToInt32(val) != 0);
                                var dbRole = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                                if (dbRole.Equals("Partner", StringComparison.OrdinalIgnoreCase))
                                {
                                    isPartner = true;
                                }
                            }
                        }
                    }
                }
            }

            if (isSubRep && roles.Contains("Rep"))
            {
                roles.Remove("Rep");
                if (!roles.Contains("SubRep")) roles.Add("SubRep");
            }
            if (isPartner && roles.Contains("Rep"))
            {
                roles.Remove("Rep");
                if (!roles.Contains("Partner")) roles.Add("Partner");
            }

            if (roles.Contains("SubRep") && !roles.Contains("Partner"))
            {
                roles.Add("Partner");
            }
            else if (roles.Contains("Partner") && !roles.Contains("SubRep"))
            {
                roles.Add("SubRep");
            }

            string rolesCsv = string.Join(",", roles.Select(r => $"'{r.Replace("'", "''")}'"));
            string ssql = $@"
                SELECT DISTINCT r.ReportName, r.V1, r.V2, r.D1, r.D2, r.reportfile, r.Parameters, ISNULL(r.isExcel, 0) as IsExcel 
                FROM Reports r
                INNER JOIN ReportRoles rr ON r.ReportID = rr.ReportID
                WHERE r.Parameters IS NOT NULL AND r.isHeroHub = 1 AND rr.Role IN ({rolesCsv})";
            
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
    }
}
