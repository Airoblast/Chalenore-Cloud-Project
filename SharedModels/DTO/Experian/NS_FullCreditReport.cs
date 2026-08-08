using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Experian
{
   
        public class CCAPast12Months
        {
            public string Enquiries_by_client { get; set; }
            public string Enquiries_by_other { get; set; }
            public string Positive_loans { get; set; }
            public string Highest_months_in_arrears { get; set; }
        }

        public class CCAPast24Months
        {
            public string Enquiries_by_client { get; set; }
            public string Enquiries_by_other { get; set; }
            public string Positive_loans { get; set; }
            public string Highest_months_in_arrears { get; set; }
        }

        public class CCAPast36Months
        {
            public string Enquiries_by_client { get; set; }
            public string Enquiries_by_other { get; set; }
            public string Positive_loans { get; set; }
            public string Highest_months_in_arrears { get; set; }
        }

        public class CCRESULTS
        {
            public List<EnqCCENQCOUNT> EnqCC_ENQ_COUNTS { get; set; }
            public List<EnqCCADDRESS> EnqCC_ADDRESS { get; set; }
            public List<object> EnqCC_ADMINORD { get; set; }
            public List<object> EnqCC_COLLECTIONS { get; set; }
            public List<object> EnqCC_JUDGEMENTS { get; set; }
            public List<object> EnqCC_NOTICES { get; set; }
            public List<EnqCCDMATCH> EnqCC_DMATCHES { get; set; }
            public List<object> EnqCC_PMATCHES { get; set; }
            public List<EnqCCPREVENQ> EnqCC_PREVENQ { get; set; }
            public List<EnqCCTELEPHONE> EnqCC_TELEPHONE { get; set; }
            public List<EnqCCSRCHCRITERIon> EnqCC_SRCHCRITERIA { get; set; }
            public List<object> EnqCC_SRCHCRITERIA_CODIX { get; set; }
            public List<object> EnqCC_TRACE { get; set; }
            public List<EnqCCEMPLOYER> EnqCC_EMPLOYER { get; set; }
            public List<EnqCCACTIVITy> EnqCC_ACTIVITIES { get; set; }
            public EnqCCFraud EnqCC_Fraud { get; set; }
            public List<EnqCCCPAACCOUNT> EnqCC_CPA_ACCOUNTS { get; set; }
            public List<EnqCCNLRACCOUNT> EnqCC_NLR_ACCOUNTS { get; set; }
            public List<EnqCCWarning> EnqCC_Warnings { get; set; }
            public List<object> EnqCC_DEBT_RESTRUCT { get; set; }
            public List<EnqCCADVERSE> EnqCC_ADVERSE { get; set; }
            public List<EnqCCPUBLICDEFAULT> EnqCC_PUBLIC_DEFAULTS { get; set; }
            public List<EnqCCCompuSCORE> EnqCC_CompuSCORE { get; set; }
            public List<EnqCCSTAT> EnqCC_STATS { get; set; }
            public NLRSUMMARY NLR_SUMMARY { get; set; }
        }

        public class EnqCCACTIVITy
        {
            public string ENQUIRIES { get; set; }
            public string LOANS { get; set; }
            public string JUDGEMENTS { get; set; }
            public string NOTICES { get; set; }
            public string COLLECTIONS { get; set; }
            public string ADMINORDERS { get; set; }
            public string BALANCE { get; set; }
            public string INSTALLMENT { get; set; }
        }

    public class EnqCCADVERSE
    {
        public string SUBSCRIBER_CODE { get; set; }
        public string SUBSCRIBER_NAME { get; set; }
        public string ACCOUNT_NO { get; set; }
        public string ACCOUNT_TYPE_DESC { get; set; }
        public string OPEN_DATE { get; set; }
        public string LAST_PAYMENT_DATE { get; set; }
        public string CURRENT_BAL { get; set; }
        public string OVERDUE_AMOUNT { get; set; }
        public string INSTALMENT_AMOUNT { get; set; }
        public string ARREARS_PERIOD { get; set; }
        public string ADVERSE_CODE { get; set; }
        public string ADVERSE_CODE_DESC { get; set; } // e.g., "HANDED OVER"
        public string ADVERSE_DATE { get; set; }
        public string DATE_CREATED { get; set; }
    }

    public class EnqCCWarning
    {
        public string REASON_CODE { get; set; }
        public string REASON_DESC { get; set; }
    }

    public class EnqCCPUBLICDEFAULT
    {
        public string FK_SUBSCR_CODE { get; set; }
        public string BRANCH_NAME { get; set; }
        public string ACCOUNT_REF_NUMBER { get; set; }
        public string DEFAULT_AMOUNT { get; set; }
        public string DEFAULT_DATE { get; set; }
        public string LEGAL_ACTION_CODE { get; set; }
        public string LEGAL_ACTION_DESC { get; set; }
        public string DATE_CREATED { get; set; }
    }

    public class EnqCCADDRESS
        {
            public string ADDRESS_TYPE { get; set; }
            public string LINE_1 { get; set; }
            public string LINE_2 { get; set; }
            public string LINE_3 { get; set; }
            public string LINE_4 { get; set; }
            public string POSTAL_CODE { get; set; }
            public string DATE_CREATED { get; set; }
            public string ADDR_DATE_CREATED { get; set; }
        }

        public class EnqCCCompuSCORE
        {
            public string RISK_TYPE { get; set; }
            public string RISK_COLOUR_R { get; set; }
            public string RISK_COLOUR_G { get; set; }
            public string RISK_COLOUR_B { get; set; }
            public string SCORE { get; set; }
            public string DECLINE_R_1 { get; set; }
            public string DECLINE_R_2 { get; set; }
            public string DECLINE_R_3 { get; set; }
            public string DECLINE_R_4 { get; set; }
            public string DECLINE_R_5 { get; set; }
            public string THIN_FILE_INDICATOR { get; set; }
            public string VERSION { get; set; }
            public string SCORE_TYPE { get; set; }
        }
    public class EnqCCNLRACCOUNT
    {
        public string SUBSCRIBER_CODE { get; set; }
        public string SUBSCRIBER_NAME { get; set; }
        public string BRANCH_CODE { get; set; }
        public string ACCOUNT_NO { get; set; }
        public string SUB_ACCOUNT_NO { get; set; }
        public string OWNERSHIP_TYPE { get; set; }
        public string OWNERSHIP_TYPE_DESC { get; set; }
        public string REASON { get; set; }
        public string REASON_DESC { get; set; }
        public string PAYMENT_TYPE { get; set; }
        public string PAYMENT_TYPE_DESC { get; set; }
        public string ACCOUNT_TYPE { get; set; }
        public string ACCOUNT_TYPE_DESC { get; set; }
        public string OPEN_DATE { get; set; }
        public string DEFERRED_PAYMENT_DATE { get; set; }
        public string LAST_PAYMENT_DATE { get; set; }
        public string OPEN_BAL { get; set; }
        public string OPEN_BAL_IND { get; set; }
        public string CURRENT_BAL { get; set; }
        public string CURRENT_BAL_IND { get; set; }
        public string OVERDUE_AMOUNT { get; set; }
        public string OVERDUE_AMOUNT_IND { get; set; }
        public string INSTALMENT_AMOUNT { get; set; }
        public string ARREARS_PERIOD { get; set; }
        public string REPAYMENT_FREQ { get; set; }
        public string REPAYMENT_FREQ_DESC { get; set; }
        public string TERMS { get; set; }
        public string STATUS_CODE { get; set; }
        public string STATUS_CODE_DESC { get; set; }
        public string STATUS_DATE { get; set; }
        public string THIRD_PARTY_NAME { get; set; }
        public string THIRD_PARTY_SOLD { get; set; }
        public string THIRD_PARTY_SOLD_DESC { get; set; }
        public string JOINT_LOAN_PARTICIPANTS { get; set; }
        public string PAYMENT_HISTORY { get; set; }
        public string PAYMENT_HISTORY_STATUS { get; set; }
        public string MONTH_END_DATE { get; set; }
        public string DATE_CREATED { get; set; }
    }
    public class EnqCCCPAACCOUNT
        {
            public string SUBSCRIBER_CODE { get; set; }
            public string SUBSCRIBER_NAME { get; set; }
            public string BRANCH_CODE { get; set; }
            public string ACCOUNT_NO { get; set; }
            public string SUB_ACCOUNT_NO { get; set; }
            public string OWNERSHIP_TYPE { get; set; }
            public string OWNERSHIP_TYPE_DESC { get; set; }
            public string REASON { get; set; }
            public string REASON_DESC { get; set; }
            public string PAYMENT_TYPE { get; set; }
            public string PAYMENT_TYPE_DESC { get; set; }
            public string ACCOUNT_TYPE { get; set; }
            public string ACCOUNT_TYPE_DESC { get; set; }
            public string OPEN_DATE { get; set; }
            public string DEFERRED_PAYMENT_DATE { get; set; }
            public string LAST_PAYMENT_DATE { get; set; }
            public string OPEN_BAL { get; set; }
            public string OPEN_BAL_IND { get; set; }
            public string CURRENT_BAL { get; set; }
            public string CURRENT_BAL_IND { get; set; }
            public string OVERDUE_AMOUNT { get; set; }
            public string OVERDUE_AMOUNT_IND { get; set; }
            public string INSTALMENT_AMOUNT { get; set; }
            public string ARREARS_PERIOD { get; set; }
            public string REPAYMENT_FREQ { get; set; }
            public string REPAYMENT_FREQ_DESC { get; set; }
            public string TERMS { get; set; }
            public string STATUS_CODE { get; set; }
            public string STATUS_CODE_DESC { get; set; }
            public string STATUS_DATE { get; set; }
            public string THIRD_PARTY_NAME { get; set; }
            public string THIRD_PARTY_SOLD { get; set; }
            public string THIRD_PARTY_SOLD_DESC { get; set; }
            public string JOINT_LOAN_PARTICIPANTS { get; set; }
            public string PAYMENT_HISTORY { get; set; }
            public string PAYMENT_HISTORY_STATUS { get; set; }
            public string MONTH_END_DATE { get; set; }
            public string DATE_CREATED { get; set; }
        }

        public class EnqCCDMATCH
        {
            public string ID_NUMBER { get; set; }
            public string COUNTRY_CODE { get; set; }
            public string NAME { get; set; }
            public string SURNAME { get; set; }
            public string STATUS { get; set; }
            public string DECEASED_DATE { get; set; }
        }

        public class EnqCCEMPLOYER
        {
            public string EMP_NAME { get; set; }
            public string EMP_DATE { get; set; }
            public string OCCUPATION { get; set; }
            public string EMP_TYPE { get; set; }
            public string SALARY_FREQ { get; set; }
            public string PAYSLIP_REF { get; set; }
            public string EMPLOYEE_NO { get; set; }
            public string DATE_CREATED { get; set; }
        }

        public class EnqCCENQCOUNT
        {
            public string ADDR { get; set; }
            public string ADMORDS { get; set; }
            public string COLLECTIONS { get; set; }
            public string DMATCHES { get; set; }
            public string JUDGE { get; set; }
            public string NOTICES { get; set; }
            public string PMATCHES { get; set; }
            public string PREV_ENQ { get; set; }
            public string TPHONE { get; set; }
            public string EMPLOYERS { get; set; }
            public string FRAUDALERT { get; set; }
            public string CPACC { get; set; }
            public string NLRACC { get; set; }
            public string PUB_DEF { get; set; }
            public string DIRECTORS_CNT { get; set; }
            public string DEEDS_CNT { get; set; }
            public string BONDS_CNT { get; set; }
            public string CS_ADVERSE { get; set; }
        }

        public class EnqCCFraud
        {
            public List<object> EnqCC_Fraud_SUMM { get; set; }
        }

        public class EnqCCPREVENQ
        {
            public string ENQUIRY_DATE { get; set; }
            public string BRANCH_NAME { get; set; }
            public string CONTACT_PERSON { get; set; }
            public string TELEPHONE_NUMBER { get; set; }
        }

        public class EnqCCSRCHCRITERIon
        {
            public string CRIT_IDNUMBER { get; set; }
            public string CRIT_NAME { get; set; }
            public string CRIT_SURNAME { get; set; }
            public string ENQ_CNT_NAME { get; set; }
            public string ENQ_DATE { get; set; }
            public string DOB { get; set; }
            public string GENDER { get; set; }
            public string PASSPORT_FLAG { get; set; }
            public string ADDRESS { get; set; }
            public string LOAN_AMOUNT { get; set; }
            public string NET_INCOME { get; set; }
            public string ENQUIRY_PURPOSE { get; set; }
            public string HOMETEL { get; set; }
            public string WORK_TEL { get; set; }
            public string CRIT_CELL_NUM { get; set; }
        }

        public class EnqCCSTAT
        {
            public string CC_JUDGE_12_CNT { get; set; }
            public string CC_JUDGE_24_CNT { get; set; }
            public string CC_JUDGE_36_CNT { get; set; }
            public string CC_NOTICE_12_CNT { get; set; }
            public string CC_NOTICE_24_CNT { get; set; }
            public string CC_NOTICE_36_CNT { get; set; }
            public string CC_ADVERSE_12_CNT { get; set; }
            public string CC_ADVERSE_24_CNT { get; set; }
            public string CC_ADVERSE_36_CNT { get; set; }
            public string CC_EVO_ADVERSE_12_CNT { get; set; }
            public string CC_EVO_ADVERSE_24_CNT { get; set; }
            public string CC_EVO_ADVERSE_36_CNT { get; set; }
            public string CC_ADVERSE_TOT { get; set; }
        }

        public class EnqCCTELEPHONE
        {
            public string TEL_NUMBER_TYPE { get; set; }
            public string TEL_NUMBER { get; set; }
            public string DATE_CREATED { get; set; }
            public string TEL_DATE_CREATED { get; set; }
        }

        public class NLRPast12Months
        {
            public string Enquiries_by_client { get; set; }
            public string Enquiries_by_other { get; set; }
            public string Positive_loans { get; set; }
            public string Highest_months_in_arrears { get; set; }
        }

        public class NLRPast24Months
        {
            public string Enquiries_by_client { get; set; }
            public string Enquiries_by_other { get; set; }
            public string Positive_loans { get; set; }
            public string Highest_months_in_arrears { get; set; }
        }

        public class NLRPast36Months
        {
            public string Enquiries_by_client { get; set; }
            public string Enquiries_by_other { get; set; }
            public string Positive_loans { get; set; }
            public string Highest_months_in_arrears { get; set; }
        }

        public class NLRSUMMARY
        {
            public Summary Summary { get; set; }
        }

        public class NS_FullCreditReport
        {
            public CCRESULTS CC_RESULTS { get; set; }
            public string CC_ENQUIRY_ID { get; set; }
            public string ApplicationID { get; set; }
            public string DatePulled { get; set; }
            public string RequestedBy { get; set; }
        }

        public class Summary
        {
            public NLRPast12Months NLR_Past_12_Months { get; set; }
            public NLRPast24Months NLR_Past_24_Months { get; set; }
            public NLRPast36Months NLR_Past_36_Months { get; set; }
            public string NLR_WorstMonthsArrears { get; set; }
            public string NLR_ActiveAccounts { get; set; }
            public string NLR_BalanceExposure { get; set; }
            public string NLR_MonthlyInstallment { get; set; }
            public string NLR_CumulativeArrears { get; set; }
            public string NLR_ClosedAccounts { get; set; }
            public CCAPast12Months CCA_Past_12_Months { get; set; }
            public CCAPast24Months CCA_Past_24_Months { get; set; }
            public CCAPast36Months CCA_Past_36_Months { get; set; }
            public string CCA_WorstMonthsArrears { get; set; }
            public string CCA_ActiveAccounts { get; set; }
            public string CCA_BalanceExposure { get; set; }
            public string CCA_MonthlyInstallment { get; set; }
            public string CCA_CumulativeArrears { get; set; }
            public string CCA_ClosedAccounts { get; set; }
            public string AdverseAccounts { get; set; }
            public string RevolvingAccounts { get; set; }
            public string InstalmentAccounts { get; set; }
            public string OpenAccounts { get; set; }
            public string HighestJudgement { get; set; }
        }

        public class NS_Request
        {
            // ----------------------------------------------------
            // Standard SOAP Fields (mostly hardcoded/from config)
            // ----------------------------------------------------
            // The service implementation will pull Username/Password/Origin/Version from config, 
            // but including them here allows the DTO to be fully portable if needed.
            public string Version { get; set; } = "1.0"; // pVersion field, as per docs
            public string OriginVersion { get; set; } = "1"; // pOrigin_Version field

            // ----------------------------------------------------
            // Fields for pTransaction XML (User Input)
            // ----------------------------------------------------

            // Required Fields
            public string Identity_number { get; set; }
            public string Surname { get; set; }
            public string Forename { get; set; }
            public string Gender { get; set; } // M or F
            public string DateOfBirth { get; set; } // YYYYMMDD
            public string Address1 { get; set; }
            public string Address2 { get; set; }
            public string PostalCode { get; set; }
            public string Enq_Purpose { get; set; } = "12"; // Default to Credit Assessment

        // Optional/Conditional Fields
        public string Forename2 { get; set; } = string.Empty;
        public string Forename3 { get; set; } = string.Empty;
        public string? Address3 { get; set; } = string.Empty;
        public string Address4 { get; set; } = string.Empty;
        public string HomeTelCode { get; set; } = string.Empty;
        public string HomeTelNo { get; set; } = string.Empty;
        public string WorkTelCode { get; set; } = string.Empty;
        public string WorkTelNo { get; set; } = string.Empty;
        public string? CellTelNo { get; set; }

            // Hardcoded Data Flags (as requested and per documentation)
            public string CS_Data { get; set; } = "Y";
            public string CPA_Plus_NLR_Data { get; set; } = "Y";
            public string Deeds_Data { get; set; } = "N";
            public string Directors_Data { get; set; } = "N";
            public string Passport_flag { get; set; } = "N";
            public string ResultType { get; set; } = "JSON";
            public string RunCodix { get; set; } = "N";
            public string Adrs_Mandatory { get; set; } = "Y";
            public string Run_CompuScore { get; set; } = "Y";
            public string ClientConsent { get; set; } = "Y";
            public string ClientRef { get; set; } = ""; // Unique Client Reference
        }
}
