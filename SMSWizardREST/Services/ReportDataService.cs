using Dapper;
using DataBase;
using Microsoft.Data.SqlClient;
using SMSWizardREST.Interfaces;
using SharedModels.Model;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SMSWizardREST.Services
{
    public class ReportDataService : IReportDataService
    {
        private readonly IConfiguration _configuration;

        public ReportDataService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<ReportConfig?> GetReportConfigAsync(string reportName)
        {
            clsDatabase _db = new clsDatabase();
            string sql = "SELECT * FROM Reports WHERE ReportName = @ReportName";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                return await connection.QueryFirstOrDefaultAsync<ReportConfig>(sql, new { ReportName = reportName });
            }
        }

        public async Task<IEnumerable<object>> GetReportDataAsync(ReportQueryParameters p)
        {
            var config = await GetReportConfigAsync(p.ReportName);
            if (config == null || string.IsNullOrEmpty(config.ReportQuery))
            {
                return Enumerable.Empty<object>();
            }

            string query = config.ReportQuery;
            var parameters = new DynamicParameters();
            parameters.Add("@Par1", p.Par1);
            parameters.Add("@Par2", p.Par2);
            parameters.Add("@Par3", p.Par3);
            parameters.Add("@Par4", p.Par4);
            parameters.Add("@Par5", p.Par5);
            parameters.Add("@Par6", p.Par6);
            parameters.Add("@Par7", p.Par7);
            parameters.Add("@Par8", p.Par8);
            parameters.Add("@Par9", p.Par9);
            parameters.Add("@Par10", p.Par10);

            clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                return await connection.QueryAsync<object>(query, parameters);
            }
        }
    }
}
