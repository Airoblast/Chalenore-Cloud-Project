
using DataBase;
using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using SharedModels.DTO.Experian;
using SMSWizardREST.DTO;
using SMSWizardREST.DTO.Experian;
using SMSWizardREST.Interfaces.Experian;
using System;
using System.Data;
using System.Xml.Serialization;
using static SMSWizardREST.DTO.SoapResponseDTOs;


namespace SMSWizardREST.Services.Experian
{
    public class ExperianService : IExperianService
    {
       
        private readonly IConfiguration configuration;

        public ExperianService( IConfiguration _configuration)
        {
            
            configuration = _configuration;

        }







        public async Task<NS_FullCreditReport> GetSavedCreditReport(string ApplicationID)
        {
            string CC_ENQUIRY_ID = await getCC_Enquiry_ID(ApplicationID);
            FullCreditRecordHandler _FulleCrdit = new FullCreditRecordHandler();
            return _FulleCrdit.Retrieve(CC_ENQUIRY_ID);
        }

        public async Task<NS_FullCreditReport> GetFullSavedCreditENQUIRYReport(string CC_ENQUIRY_ID)
        {
            // string CC_ENQUIRY_ID = await getCC_Enquiry_ID(ApplicationID);
            FullCreditRecordHandler _FulleCrdit = new FullCreditRecordHandler();
            return _FulleCrdit.Retrieve(CC_ENQUIRY_ID);
        }

        private async Task<string>getCC_Enquiry_ID(string ApplicationID) 
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        CC_ENQUIRY_ID, ApplicationID
FROM            CreditReport
WHERE        (ApplicationID = @ApplicationID)
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.Parameters.Add("@ApplicationID", SqlDbType.Int).Value = ApplicationID;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }
            return dt.Rows[0][0].ToString();

        }

        public async Task<List<CreditReportHeaderDto>> GetCreditReportHistoryAsync(string applicationId)
        {
            var reports = new List<CreditReportHeaderDto>();
            clsDatabase _db = new clsDatabase();

            // We select the ID and Date to show the user which one to pick
            string ssql = @"SELECT CC_ENQUIRY_ID, ApplicationID, DateCreated 
                    FROM CreditReport 
                    WHERE ApplicationID = @ApplicationID 
                    ORDER BY DateCreated DESC";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (SqlCommand cmd = new SqlCommand(ssql, connection))
                {
                    cmd.Parameters.Add("@ApplicationID", SqlDbType.Int).Value = applicationId;
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            reports.Add(new CreditReportHeaderDto
                            {
                                EnquiryId = reader["CC_ENQUIRY_ID"].ToString(),
                                ApplicationId = reader["ApplicationID"].ToString(),
                                DatePulled = Convert.ToDateTime(reader["DateCreated"])
                            });
                        }
                    }
                }
            }
            return reports;
        }

    }
}
