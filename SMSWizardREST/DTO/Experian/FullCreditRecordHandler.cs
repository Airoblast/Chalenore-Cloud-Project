using DataBase;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Linq;
using System.Collections.Generic;
using SharedModels.DTO.Experian;

namespace SMSWizardREST.DTO.Experian
{
    public static class DataReaderExtension
    {
        private static string ToFormattedString(object value)
        {
            if (value == null)
            {
                return null;
            }

            if (value is DateTime dt)
            {
                return dt.TimeOfDay == TimeSpan.Zero ? dt.ToString("yyyy-MM-dd") : dt.ToString("yyyy-MM-dd HH:mm:ss");
            }

            return value.ToString();
        }

        public static string ToNullableString(this SqlDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                if (reader.IsDBNull(ordinal))
                {
                    return null;
                }
                return ToFormattedString(reader.GetValue(ordinal));
            }
            catch (IndexOutOfRangeException)
            {
                Console.WriteLine($"Warning: Column '{columnName}' not found in SqlDataReader.");
                return null;
            }
        }
    }

    public class FullCreditRecordHandler
    {
        private readonly clsDatabase _db;

        public FullCreditRecordHandler()
        {
            _db = new clsDatabase();
        }

       
        private void PopulateReportMetaData(NS_FullCreditReport report)
        {
            string ssql = @"SELECT TOP 1 ApplicationID, DateCreated, UserID FROM CreditReport WHERE CC_ENQUIRY_ID = @enquiryId";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                using (SqlCommand cmd = new SqlCommand(ssql, connection))
                {
                    // Pass as long to ensure matching if the DB column is numeric
                    if (long.TryParse(report.CC_ENQUIRY_ID, out long idAsLong))
                    {
                        cmd.Parameters.Add("@enquiryId", SqlDbType.BigInt).Value = idAsLong;
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@enquiryId", report.CC_ENQUIRY_ID);
                    }

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            report.ApplicationID = reader.ToNullableString("ApplicationID") ?? "";
                            report.RequestedBy = reader.ToNullableString("UserID") ?? "System";
                            var dateVal = reader["DateCreated"];
                            if (dateVal != null && dateVal != DBNull.Value)
                            {
                                if (dateVal is DateTime dt)
                                {
                                    report.DatePulled = dt.ToString("yyyy-MM-dd HH:mm:ss");
                                }
                                else
                                {
                                    report.DatePulled = dateVal.ToString();
                                }
                            }
                        }
                    }
                }
            }
        }

        public NS_FullCreditReport Retrieve(string enquiryId)
        {
            if (string.IsNullOrEmpty(enquiryId)) return null;

            NS_FullCreditReport report = new NS_FullCreditReport { CC_ENQUIRY_ID = enquiryId, CC_RESULTS = new CCRESULTS() };
            PopulateReportMetaData(report);
            
            
            CCRESULTS results = report.CC_RESULTS;

            results.EnqCC_SRCHCRITERIA = new List<EnqCCSRCHCRITERIon>();
            results.EnqCC_DMATCHES = new List<EnqCCDMATCH>();
            results.EnqCC_CompuSCORE = new List<EnqCCCompuSCORE>();
            results.EnqCC_CPA_ACCOUNTS = new List<EnqCCCPAACCOUNT>();
            results.EnqCC_NLR_ACCOUNTS = new List<EnqCCNLRACCOUNT>();
            results.EnqCC_ADDRESS = new List<EnqCCADDRESS>();
            results.EnqCC_EMPLOYER = new List<EnqCCEMPLOYER>();
            results.EnqCC_TELEPHONE = new List<EnqCCTELEPHONE>();
            results.EnqCC_PREVENQ = new List<EnqCCPREVENQ>();
            results.NLR_SUMMARY = new NLRSUMMARY { Summary = new Summary() };
            results.EnqCC_Warnings = new List<EnqCCWarning>(); // Initialize the list
            results.EnqCC_ADVERSE = new List<EnqCCADVERSE>();
            results.EnqCC_PUBLIC_DEFAULTS = new List<EnqCCPUBLICDEFAULT>();


            string sql = GetReportRetrievalSQL();

            try
            {
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    connection.Open();
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 60;
                        if (long.TryParse(enquiryId, out long idAsLong))
                        {
                            command.Parameters.Add("@enquiryId", SqlDbType.BigInt).Value = idAsLong;
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        }

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read()) results.EnqCC_SRCHCRITERIA.Add(MapSearchCriteria(reader));

                            // Fallback for DatePulled if missing in CreditReport table
                            if (string.IsNullOrEmpty(report.DatePulled))
                            {
                                report.DatePulled = results.EnqCC_SRCHCRITERIA.FirstOrDefault()?.ENQ_DATE;
                            }

                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_CPA_ACCOUNTS.Add(MapCPAAccount(reader));
                            }

                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_CompuSCORE.Add(MapCompuScore(reader));
                            }

                            if (reader.NextResult() && reader.Read()) results.NLR_SUMMARY.Summary = MapReportSummary(reader);

                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_ADDRESS.Add(MapAddress(reader));
                            }

                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_EMPLOYER.Add(MapEmployer(reader));
                            }

                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_TELEPHONE.Add(MapTelephone(reader));
                            }

                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_PREVENQ.Add(MapPreviousEnquiry(reader));
                            }

                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_NLR_ACCOUNTS.Add(MapNLRAccount(reader));
                            }
                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_Warnings.Add(MapWarning(reader));
                            }
                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_DMATCHES.Add(MapDMatch(reader));
                            }
                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_ADVERSE.Add(MapAdverseAccount(reader));
                            }
                            if (reader.NextResult())
                            {
                                while (reader.Read()) results.EnqCC_PUBLIC_DEFAULTS.Add(MapPublicDefault(reader));
                            }
                        }
                    }
                }
                return report;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving report {enquiryId}: {ex.Message}");
                return null;
            }
        }

        private string GetReportRetrievalSQL()
        {
            string sql = "";

            sql += @"
            SELECT CRIT_IDNUMBER, CRIT_NAME, CRIT_SURNAME, ENQ_CNT_NAME, ENQ_DATE, DOB, GENDER, 
                   ADDRESS, LOAN_AMOUNT, NET_INCOME, ENQUIRY_PURPOSE, HOMETEL, WORK_TEL, CRIT_CELL_NUM, PASSPORT_FLAG
            FROM SearchCriteria 
            WHERE CC_ENQUIRY_ID = @enquiryId;
            ";

            sql += @"
            SELECT SUBSCRIBER_CODE, SUBSCRIBER_NAME, ACCOUNT_NO, SUB_ACCOUNT_NO, ACCOUNT_TYPE_DESC, OPEN_DATE, LAST_PAYMENT_DATE, 
                   CURRENT_BAL, INSTALMENT_AMOUNT, ARREARS_PERIOD, STATUS_CODE, STATUS_CODE_DESC, PAYMENT_HISTORY_STATUS, PAYMENT_HISTORY, OVERDUE_AMOUNT,
                   OPEN_BAL, TERMS, BRANCH_CODE, DEFERRED_PAYMENT_DATE, DATE_LAST_UPDATED, STATUS_DATE, 
                   LOAN_REASON_CODE, OWNERSHIP_TYPE, JOINT_LOAN_PARTICIPANTS, ACCOUNT_SOLD_TO_THIRD_PARTY, MONTH_END_DATE
            FROM CPA_Accounts 
            WHERE CC_ENQUIRY_ID = @enquiryId 
            ORDER BY OPEN_DATE DESC;
            ";

            sql += @"
            SELECT SCORE_TYPE, SCORE, RISK_TYPE, DECLINE_R_1, DECLINE_R_2, DECLINE_R_3, DECLINE_R_4, DECLINE_R_5, VERSION
            FROM CompuScores 
            WHERE CC_ENQUIRY_ID = @enquiryId;
            ";

            sql += @"
            SELECT CCA_WorstMonthsArrears, CCA_ActiveAccounts, CCA_BalanceExposure, CCA_MonthlyInstallment, CCA_ClosedAccounts, 
                   AdverseAccounts, RevolvingAccounts, InstalmentAccounts, HighestJudgement,
                   CCA_12M_Enquiries_by_client, CCA_12M_Positive_loans, CCA_12M_Highest_months_in_arrears
            FROM ReportSummary 
            WHERE CC_ENQUIRY_ID = @enquiryId;
            ";

            sql += @"
            SELECT ADDRESS_TYPE, LINE_1, LINE_2, LINE_3, LINE_4, POSTAL_CODE, ADDR_DATE_CREATED
            FROM Addresses 
            WHERE CC_ENQUIRY_ID = @enquiryId 
            ORDER BY ADDR_DATE_CREATED DESC;
            ";

            sql += @"
            SELECT EMP_NAME, EMP_DATE, OCCUPATION, EMP_TYPE, SALARY_FREQ, PAYSLIP_REF, EMPLOYEE_NO, DATE_CREATED
            FROM Employers 
            WHERE CC_ENQUIRY_ID = @enquiryId 
            ORDER BY EMP_DATE DESC;
            ";

            sql += @"
            SELECT TEL_NUMBER_TYPE, TEL_NUMBER, DATE_CREATED, TEL_DATE_CREATED
            FROM Telephones 
            WHERE CC_ENQUIRY_ID = @enquiryId 
            ORDER BY DATE_CREATED DESC;
            ";

            sql += @"
            SELECT ENQUIRY_DATE, BRANCH_NAME, CONTACT_PERSON, TELEPHONE_NUMBER
            FROM PreviousEnquiries 
            WHERE CC_ENQUIRY_ID = @enquiryId 
            ORDER BY ENQUIRY_DATE DESC;
            ";

            sql += @"
            SELECT SUBSCRIBER_CODE, SUBSCRIBER_NAME, ACCOUNT_NO, SUB_ACCOUNT_NO, ACCOUNT_TYPE_DESC, OPEN_DATE, LAST_PAYMENT_DATE, 
                   CURRENT_BAL, INSTALMENT_AMOUNT, ARREARS_PERIOD, STATUS_CODE, STATUS_CODE_DESC, PAYMENT_HISTORY_STATUS, PAYMENT_HISTORY, OVERDUE_AMOUNT, MONTH_END_DATE,
                   OPEN_BAL, TERMS, BRANCH_CODE, DEFERRED_PAYMENT_DATE, DATE_LAST_UPDATED, STATUS_DATE, 
                   LOAN_REASON_CODE, OWNERSHIP_TYPE, OWNERSHIP_TYPE_DESC, JOINT_LOAN_PARTICIPANTS, ACCOUNT_SOLD_TO_THIRD_PARTY
            FROM NLR_Accounts 
            WHERE CC_ENQUIRY_ID = @enquiryId 
            ORDER BY OPEN_DATE DESC;
            ";
            // SELECT 10: Warnings
            sql += @"
                SELECT REASON_CODE, REASON_DESC
                FROM Warnings 
                WHERE CC_ENQUIRY_ID = @enquiryId;
                ";

            sql += @"
                SELECT TOP (1000) [DMATCH_ID]
                      ,[CC_ENQUIRY_ID]
                      ,[ID_NUMBER]
                      ,[COUNTRY_CODE]
                      ,[NAME]
                      ,[SURNAME]
                      ,[STATUS]
                      ,[DECEASED_DATE]
                      ,[DATE_CREATED]
                  FROM [dbo].[DMATCHES]
                  where CC_ENQUIRY_ID =  @enquiryId;
                ";
            sql += @"
        SELECT 
            SUBSCRIBER_NAME, SUBSCRIBER_CODE, ACCOUNT_NO, ACCOUNT_TYPE_DESC, 
            ADVERSE_DATE, ADVERSE_CODE_DESC, CURRENT_BAL, OVERDUE_AMOUNT, 
            ARREARS_PERIOD, DATE_CREATED
        FROM AdverseAccounts 
        WHERE CC_ENQUIRY_ID = @enquiryId;
    ";

            sql += @"
        SELECT 
            FK_SUBSCR_CODE, BRANCH_NAME, ACCOUNT_REF_NUMBER, DEFAULT_AMOUNT, 
            DEFAULT_DATE, LEGAL_ACTION_CODE, LEGAL_ACTION_DESC, DATE_CREATED
        FROM PublicDefaults 
        WHERE CC_ENQUIRY_ID = @enquiryId;
    ";

            return sql;
        }

        private EnqCCSRCHCRITERIon MapSearchCriteria(SqlDataReader reader)
        {
            return new EnqCCSRCHCRITERIon
            {
                CRIT_IDNUMBER = reader["CRIT_IDNUMBER"].ToString(),
                CRIT_NAME = reader["CRIT_NAME"].ToString(),
                CRIT_SURNAME = reader["CRIT_SURNAME"].ToString(),
                ENQ_CNT_NAME = reader["ENQ_CNT_NAME"].ToString(),
                ENQ_DATE = reader.ToNullableString("ENQ_DATE"),
                DOB = reader.ToNullableString("DOB"),
                GENDER = reader["GENDER"].ToString(),
                ADDRESS = reader["ADDRESS"].ToString(),
                LOAN_AMOUNT = reader.ToNullableString("LOAN_AMOUNT"),
                NET_INCOME = reader.ToNullableString("NET_INCOME"),
                ENQUIRY_PURPOSE = reader["ENQUIRY_PURPOSE"].ToString(),
                HOMETEL = reader["HOMETEL"].ToString(),
                WORK_TEL = reader["WORK_TEL"].ToString(),
                CRIT_CELL_NUM = reader["CRIT_CELL_NUM"].ToString(),
                PASSPORT_FLAG = reader["PASSPORT_FLAG"].ToString(),
            };
        }

        private EnqCCADVERSE MapAdverseAccount(SqlDataReader reader)
        {
            return new EnqCCADVERSE
            {
                SUBSCRIBER_NAME = reader["SUBSCRIBER_NAME"].ToString(),
                SUBSCRIBER_CODE = reader["SUBSCRIBER_CODE"].ToString(),
                ACCOUNT_NO = reader["ACCOUNT_NO"].ToString(),
                ACCOUNT_TYPE_DESC = reader["ACCOUNT_TYPE_DESC"].ToString(),
                ADVERSE_DATE = reader.ToNullableString("ADVERSE_DATE"),
                ADVERSE_CODE_DESC = reader["ADVERSE_CODE_DESC"].ToString(),
                CURRENT_BAL = reader.ToNullableString("CURRENT_BAL"),
                OVERDUE_AMOUNT = reader.ToNullableString("OVERDUE_AMOUNT"),
                ARREARS_PERIOD = reader.ToNullableString("ARREARS_PERIOD"),
                DATE_CREATED = reader.ToNullableString("DATE_CREATED")
            };
        }

        private EnqCCPUBLICDEFAULT MapPublicDefault(SqlDataReader reader)
        {
            return new EnqCCPUBLICDEFAULT
            {
                FK_SUBSCR_CODE = reader["FK_SUBSCR_CODE"].ToString(),
                BRANCH_NAME = reader["BRANCH_NAME"].ToString(),
                ACCOUNT_REF_NUMBER = reader["ACCOUNT_REF_NUMBER"].ToString(),
                DEFAULT_AMOUNT = reader.ToNullableString("DEFAULT_AMOUNT"),
                DEFAULT_DATE = reader.ToNullableString("DEFAULT_DATE"),
                LEGAL_ACTION_CODE = reader["LEGAL_ACTION_CODE"].ToString(),
                LEGAL_ACTION_DESC = reader["LEGAL_ACTION_DESC"].ToString(),
                DATE_CREATED = reader.ToNullableString("DATE_CREATED")
            };
        }

        private EnqCCDMATCH MapDMatch(SqlDataReader reader)
        {
            return new EnqCCDMATCH
            {
                ID_NUMBER = reader["ID_NUMBER"].ToString(),
                COUNTRY_CODE = reader["COUNTRY_CODE"].ToString(),
                NAME = reader["NAME"].ToString(),
                SURNAME = reader["SURNAME"].ToString(),
                STATUS = reader["STATUS"].ToString(),
                DECEASED_DATE = reader.ToNullableString("DECEASED_DATE")
            };
        }

        private EnqCCWarning MapWarning(SqlDataReader reader)
        {
            return new EnqCCWarning
            {
                REASON_CODE = reader["REASON_CODE"].ToString(),
                REASON_DESC = reader["REASON_DESC"].ToString()
            };
        }

        private EnqCCCPAACCOUNT MapCPAAccount(SqlDataReader reader)
        {
            return new EnqCCCPAACCOUNT
            {
                SUBSCRIBER_CODE = reader["SUBSCRIBER_CODE"].ToString(),
                SUBSCRIBER_NAME = reader["SUBSCRIBER_NAME"].ToString(),
                BRANCH_CODE = reader["BRANCH_CODE"].ToString(),
                ACCOUNT_NO = reader["ACCOUNT_NO"].ToString(),
                SUB_ACCOUNT_NO = reader["SUB_ACCOUNT_NO"].ToString(),
                OWNERSHIP_TYPE = reader["OWNERSHIP_TYPE"].ToString(),
                REASON = reader["LOAN_REASON_CODE"].ToString(),
                ACCOUNT_TYPE_DESC = reader["ACCOUNT_TYPE_DESC"].ToString(),
                OPEN_DATE = reader.ToNullableString("OPEN_DATE"),
                DEFERRED_PAYMENT_DATE = reader.ToNullableString("DEFERRED_PAYMENT_DATE"),
                LAST_PAYMENT_DATE = reader.ToNullableString("LAST_PAYMENT_DATE"),
                OPEN_BAL = reader.ToNullableString("OPEN_BAL"),
                CURRENT_BAL = reader.ToNullableString("CURRENT_BAL"),
                OVERDUE_AMOUNT = reader.ToNullableString("OVERDUE_AMOUNT"),
                INSTALMENT_AMOUNT = reader.ToNullableString("INSTALMENT_AMOUNT"),
                ARREARS_PERIOD = reader.ToNullableString("ARREARS_PERIOD"),
                TERMS = reader.ToNullableString("TERMS"),
                STATUS_CODE = reader["STATUS_CODE"].ToString(),
                STATUS_CODE_DESC = reader["STATUS_CODE_DESC"].ToString(),
                STATUS_DATE = reader.ToNullableString("STATUS_DATE"),
                THIRD_PARTY_SOLD = reader["ACCOUNT_SOLD_TO_THIRD_PARTY"].ToString(),
                JOINT_LOAN_PARTICIPANTS = reader["JOINT_LOAN_PARTICIPANTS"].ToString(),
                PAYMENT_HISTORY = reader["PAYMENT_HISTORY"].ToString(),
                PAYMENT_HISTORY_STATUS = reader["PAYMENT_HISTORY_STATUS"].ToString(),
                MONTH_END_DATE = reader.ToNullableString("MONTH_END_DATE"),
                DATE_CREATED = reader.ToNullableString("DATE_LAST_UPDATED")
            };
        }

        private EnqCCNLRACCOUNT MapNLRAccount(SqlDataReader reader)
        {
            return new EnqCCNLRACCOUNT
            {
                SUBSCRIBER_CODE = reader["SUBSCRIBER_CODE"].ToString(),
                SUBSCRIBER_NAME = reader["SUBSCRIBER_NAME"].ToString(),
                BRANCH_CODE = reader["BRANCH_CODE"].ToString(),
                ACCOUNT_NO = reader["ACCOUNT_NO"].ToString(),
                SUB_ACCOUNT_NO = reader["SUB_ACCOUNT_NO"].ToString(),
                OWNERSHIP_TYPE = reader["OWNERSHIP_TYPE"].ToString(),
                OWNERSHIP_TYPE_DESC = reader["OWNERSHIP_TYPE_DESC"].ToString(),
                REASON = reader["LOAN_REASON_CODE"].ToString(),
                ACCOUNT_TYPE_DESC = reader["ACCOUNT_TYPE_DESC"].ToString(),
                OPEN_DATE = reader.ToNullableString("OPEN_DATE"),
                DEFERRED_PAYMENT_DATE = reader.ToNullableString("DEFERRED_PAYMENT_DATE"),
                LAST_PAYMENT_DATE = reader.ToNullableString("LAST_PAYMENT_DATE"),
                OPEN_BAL = reader.ToNullableString("OPEN_BAL"),
                CURRENT_BAL = reader.ToNullableString("CURRENT_BAL"),
                OVERDUE_AMOUNT = reader.ToNullableString("OVERDUE_AMOUNT"),
                INSTALMENT_AMOUNT = reader.ToNullableString("INSTALMENT_AMOUNT"),
                ARREARS_PERIOD = reader.ToNullableString("ARREARS_PERIOD"),
                TERMS = reader.ToNullableString("TERMS"),
                STATUS_CODE = reader["STATUS_CODE"].ToString(),
                STATUS_CODE_DESC = reader["STATUS_CODE_DESC"].ToString(),
                STATUS_DATE = reader.ToNullableString("STATUS_DATE"),
                THIRD_PARTY_SOLD = reader["ACCOUNT_SOLD_TO_THIRD_PARTY"].ToString(),
                JOINT_LOAN_PARTICIPANTS = reader["JOINT_LOAN_PARTICIPANTS"].ToString(),
                PAYMENT_HISTORY = reader["PAYMENT_HISTORY"].ToString(),
                PAYMENT_HISTORY_STATUS = reader["PAYMENT_HISTORY_STATUS"].ToString(),
                MONTH_END_DATE = reader.ToNullableString("MONTH_END_DATE"),
                DATE_CREATED = reader.ToNullableString("DATE_LAST_UPDATED")
            };
        }

        private EnqCCCompuSCORE MapCompuScore(SqlDataReader reader)
        {
            return new EnqCCCompuSCORE
            {
                SCORE_TYPE = reader["SCORE_TYPE"].ToString(),
                SCORE = reader.ToNullableString("SCORE"),
                RISK_TYPE = reader["RISK_TYPE"].ToString(),
                DECLINE_R_1 = reader["DECLINE_R_1"].ToString(),
                DECLINE_R_2 = reader["DECLINE_R_2"].ToString(),
                DECLINE_R_3 = reader["DECLINE_R_3"].ToString(),
                DECLINE_R_4 = reader["DECLINE_R_4"].ToString(),
                DECLINE_R_5 = reader["DECLINE_R_5"].ToString(),
                VERSION = reader["VERSION"].ToString(),
            };
        }

        private Summary MapReportSummary(SqlDataReader reader)
        {
            Summary summary = new Summary
            {
                CCA_WorstMonthsArrears = reader.ToNullableString("CCA_WorstMonthsArrears"),
                CCA_ActiveAccounts = reader.ToNullableString("CCA_ActiveAccounts"),
                CCA_BalanceExposure = reader.ToNullableString("CCA_BalanceExposure"),
                CCA_MonthlyInstallment = reader.ToNullableString("CCA_MonthlyInstallment"),
                CCA_ClosedAccounts = reader.ToNullableString("CCA_ClosedAccounts"),
                AdverseAccounts = reader.ToNullableString("AdverseAccounts"),
                RevolvingAccounts = reader.ToNullableString("RevolvingAccounts"),
                InstalmentAccounts = reader.ToNullableString("InstalmentAccounts"),
                HighestJudgement = reader.ToNullableString("HighestJudgement"),

                CCA_Past_12_Months = new CCAPast12Months
                {
                    Enquiries_by_client = reader.ToNullableString("CCA_12M_Enquiries_by_client"),
                    Positive_loans = reader.ToNullableString("CCA_12M_Positive_loans"),
                    Highest_months_in_arrears = reader.ToNullableString("CCA_12M_Highest_months_in_arrears")
                }
            };
            return summary;
        }

        private EnqCCADDRESS MapAddress(SqlDataReader reader)
        {
            return new EnqCCADDRESS
            {
                ADDRESS_TYPE = reader["ADDRESS_TYPE"].ToString(),
                LINE_1 = reader["LINE_1"].ToString(),
                LINE_2 = reader["LINE_2"].ToString(),
                LINE_3 = reader["LINE_3"].ToString(),
                LINE_4 = reader["LINE_4"].ToString(),
                POSTAL_CODE = reader["POSTAL_CODE"].ToString(),
                ADDR_DATE_CREATED = reader.ToNullableString("ADDR_DATE_CREATED")
            };
        }

        private EnqCCEMPLOYER MapEmployer(SqlDataReader reader)
        {
            return new EnqCCEMPLOYER
            {
                EMP_NAME = reader["EMP_NAME"].ToString(),
                EMP_DATE = reader.ToNullableString("EMP_DATE"),
                OCCUPATION = reader["OCCUPATION"].ToString(),
                EMP_TYPE = reader["EMP_TYPE"].ToString(),
                SALARY_FREQ = reader["SALARY_FREQ"].ToString(),
                PAYSLIP_REF = reader["PAYSLIP_REF"].ToString(),
                EMPLOYEE_NO = reader["EMPLOYEE_NO"].ToString(),
                DATE_CREATED = reader.ToNullableString("DATE_CREATED")
            };
        }

        private EnqCCTELEPHONE MapTelephone(SqlDataReader reader)
        {
            return new EnqCCTELEPHONE
            {
                TEL_NUMBER_TYPE = reader["TEL_NUMBER_TYPE"].ToString(),
                TEL_NUMBER = reader["TEL_NUMBER"].ToString(),
                DATE_CREATED = reader.ToNullableString("DATE_CREATED"),
                TEL_DATE_CREATED = reader.ToNullableString("TEL_DATE_CREATED")
            };
        }

        private EnqCCPREVENQ MapPreviousEnquiry(SqlDataReader reader)
        {
            return new EnqCCPREVENQ
            {
                ENQUIRY_DATE = reader.ToNullableString("ENQUIRY_DATE"),
                BRANCH_NAME = reader["BRANCH_NAME"].ToString(),
                CONTACT_PERSON = reader["CONTACT_PERSON"].ToString(),
                TELEPHONE_NUMBER = reader["TELEPHONE_NUMBER"].ToString()
            };
        }
    }
}