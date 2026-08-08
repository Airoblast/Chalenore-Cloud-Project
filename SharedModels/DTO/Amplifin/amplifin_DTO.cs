using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Amplifin
{
    public class AmplifinBaseRequest
    {
        public string guid { get; set; }
        public string org_cd { get; set; }
        public string branch_cd { get; set; }
    }

    public class OpenSessionRequest
    {
        public string uid { get; set; }
        public string pwd { get; set; }
        public string machine { get; set; } = "Evolve";
        public string user_if { get; set; } = "allps-ws";
        public string integrator { get; set; } = "Challenor"; // Update this
        public string product { get; set; } = "HeroHub";
        public string version { get; set; } = "1.0.0.1";
    }

    public class OpenSessionResponse
    {
        public string guid { get; set; }
        public string reply_cd { get; set; }
        public string reply_str { get; set; }
        public string org { get; set; }
        public string branch { get; set; }
        // Add other config fields if needed
    }

    public class AddEmployerRequest : AmplifinBaseRequest
    {
        public string employer_cd { get; set; }
        public string employer_desc { get; set; }
        public string tel_no { get; set; }
    }

    public class AddClientRequest : AmplifinBaseRequest
    {
        public string client_no { get; set; }
        public string id_no { get; set; }
        public string first_name { get; set; }
        public string surname { get; set; }
        public string employer_cd { get; set; }
        public string cell_tel_no { get; set; }
        public string email_address { get; set; }
    }

    public class CreateMandateRequest : AmplifinBaseRequest
    {
        public string machine { get; set; } = "API-Server";
        public string client_no { get; set; }
        public string loan_ref_no { get; set; }
        public string first_dt { get; set; } // YYYYMMDD
        public string date_adj { get; set; } = "4"; // 1=After Sunday/Holiday
        public string frequency { get; set; } = "2"; // 2=Monthly
        public string track_cd { get; set; } = "3"; // None/Default
        public string collection_day { get; set; } // Day of month
        public string total_amt { get; set; } // Cents
        public string inst_amt { get; set; } // Cents
        public string max_inst_amt { get; set; } // Cents
        public string status { get; set; } = "1"; // Active
        public string account_type { get; set; } // 0=Savings, 1=Cheque
        public string bank_acc_no { get; set; }
        public string bank_branch_cd { get; set; }
        public string pmt_stream { get; set; } = "ACOL"; // Authenticated Collections
        public string mode { get; set; } = "Online"; // For DebiCheck
        public string allow_any_cell_no { get; set; } = "T";
        public string allow_tracking { get; set; } = "T";
        public string allow_date_chg { get; set; } = "T";
        public string allow_scheduling { get; set; } = "T";
        public string UserID { get; set; }
        //public string? wait_response { get; set; }
    }

    public class CreateMandateResponse
    {
        public string reply_cd { get; set; }
        public string reply_str { get; set; }
        public string record_id { get; set; } // Important: The Mandate ID
    }

    public class GetNextReplyRequest : AmplifinBaseRequest
    {
        // public string type { get; set; } // Optional filter
         public string rsp_count { get; set; } = "20";
       // public DateTime start_dt { get; set; } = DateTime.Now.AddDays(-5);
    }

    public class GetNextReplyResponseOLd
    {
        public List<AmplifinReplyItem> GetNextReply { get; set; }
    }

    public class AmplifinReplyItem
    {
        public string reply_cd { get; set; }
        public string reply_str { get; set; }
        public string response_type { get; set; } // 555 = ACOL Creation Auth
        public string response_cd { get; set; }
        public string response_msg { get; set; }
        public string record_id { get; set; }
        public string loan_ref_no { get; set; }
        public string auth_type { get; set; } // Realtime, etc.
    }

    public class AmplifinBaseResponse
    {
        public string reply_cd { get; set; }
        public string reply_str { get; set; }
    }

    public class GetNextReply_Old
    {
        //public string rsp_count { get; set; }
        public DateTime start_dt { get; set; }
        public string guid { get; set; }
        public string org_cd { get; set; }
        public string branch_cd { get; set; }
        public string response_type { get; set; }
        public string record_id { get; set; }
        public string response_dt { get; set; }
        public string response_cd { get; set; }
        public string response_msg { get; set; }
        public string seq { get; set; }
        public string user_id { get; set; }
        public string payment_strm { get; set; }
        public string loan_ref_no { get; set; }
        public string client_no { get; set; }
        public string bank_branch_cd { get; set; }
        public string bank_acc_no { get; set; }
        public string bank_acc_type { get; set; }
        public string bank_cd { get; set; }
        public string bank_desc { get; set; }
        public string captured_acc_no { get; set; }
        public string status { get; set; }
        public string reply_cd { get; set; }
        public string reply_str { get; set; }
    }

    public class Responses
    {
        public List<GetNextReply> GetNextReply { get; set; }

    }

    public class Response
    {
        public GetNextReply GetNextReply { get; set; }
    }

    public class GetNextReplyResponses
    {
        public Responses responses { get; set; }
    }

    public class GetNextReplyResponse
    {
        public Response responses { get; set; }
    }

    public class GetNextReply
    {
        public string rsp_count { get; set; }
        public string guid { get; set; }
        public string org_cd { get; set; }
        public string branch_cd { get; set; }
        public string response_type { get; set; }
        public string record_id { get; set; }
        public string inst_num { get; set; }
        public string response_dt { get; set; }
        public string response_cd { get; set; }
        public string response_msg { get; set; }
        public string seq { get; set; }
        public string user_id { get; set; }
        public string amount { get; set; }
        public string ifee_amt { get; set; }
        public string trn_fee { get; set; }
        public string loan_ref_no { get; set; }
        public string auth_type { get; set; }
        public string reply_cd { get; set; }
        public string reply_str { get; set; }
    }

    public class AmplifinApplicationEditDto
    {
        public long ApplicationID { get; set; }
        // Client Details
        public string Firstname1 { get; set; }
        public string Surname { get; set; }
        public string Id_number { get; set; }
        public string Phone_cell { get; set; }
        public string CustomerEmail { get; set; }

        // Employer Details (Needed for Amplifin Client Link)
        public string EmployerName { get; set; }

        // Banking Details (Needed for Mandate)
        public string BankName { get; set; }
        public string Branch { get; set; } // Branch Code
        public decimal? AccountNo { get; set; }
        public string AccountType { get; set; } // "Cheque", "Savings", etc.
    }

    public class GetInstalmentRequest : AmplifinBaseRequest
    {
        public string record_id { get; set; }
        public string inst_num { get; set; }
    }

    public class GetInstalmentResponse : AmplifinBaseResponse
    {
        public string inst_dt { get; set; }      // CCYYMMDD
        public string tracking_cd { get; set; }
        public string status { get; set; }       // ACTIVE, SUSPENDED, etc.
        public string amount { get; set; }       // In cents
        public string ifee_inst_amt { get; set; }
        public string pmt_stream { get; set; }
        public string disputable { get; set; }
    }

    public class GetMandateRequest : AmplifinBaseRequest
    {
        public string record_id { get; set; }
        // Optional: can search by ref if record_id is unknown
        public string contract_ref { get; set; }
        public string restart { get; set; } = "F"; // "T" or "F"
    }

    public class GetMandateResponse : AmplifinBaseResponse
    {
        public string record_id { get; set; }
        public string loan_ref_no { get; set; }
        public string status { get; set; } // ACTIVE, PENDING, CANCELLED etc.
        public string client_no { get; set; }
        public string create_dt { get; set; } // CCYYMMDD
        public string first_dt { get; set; }
        public string date_adj { get; set; }
        public string pmt_cycle { get; set; }
        public string prom_type { get; set; } // Mandate Type (ACOL, EFT...)
        public string value { get; set; } // Total value in cents
        public string instalment { get; set; } // Max value single inst in cents
        public string track_cd { get; set; }
        public string first_amt { get; set; }
        public string max_inst_amt { get; set; }
        public string collection_day { get; set; }
        public string allow_tracking { get; set; }
        public string allow_date_chg { get; set; }
        public string allow_max_inst { get; set; }
        public string mac { get; set; }
        public string last_auth_method { get; set; }
    }

    public class AmplifinMandateDto
    {
        public int ID { get; set; }
        public long ApplicationID { get; set; }
        public string ClientNo { get; set; }
        public string FirstName { get; set; }
        public string Surname { get; set; }
        public string IDNumber { get; set; }
        public string LoanRefNo { get; set; }
        public string RecordID { get; set; }
        public decimal InstalmentAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime FirstDate { get; set; }
        public int Frequency { get; set; }
        public string BankBranchCode { get; set; }
        public string BankAccountNo { get; set; }
        public int AccountType { get; set; }
        public string Status { get; set; }
        public string AuthenticationStatus { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? LastUpdated { get; set; }
        public string AmplifinReplyCode { get; set; }
        public string AmplifinReplyString { get; set; }
        // Additional useful fields from the table
        public string MandateType { get; set; }
        public string TrackingCode { get; set; }
        public string LastAuthMethod { get; set; }
    }

    // --- NEW: Amplifin Installment DTO ---
    public class AmplifinInstallmentDto
    {
        public int ID { get; set; }
        public string RecordID { get; set; }
        public int InstalmentNumber { get; set; }
        public DateTime? ActionDate { get; set; }
        public decimal? Amount { get; set; }
        public string Status { get; set; }
        public string TrackingCode { get; set; }
        public string PaymentStream { get; set; }
        public string Disputable { get; set; }
        public DateTime? LastUpdated { get; set; }
    }

    public class TrackingManifestDto
    {
        public string RecordID { get; set; }
        public string ClientNo { get; set; }
        public string LoanRefNo { get; set; }
        public decimal? InstalmentAmount { get; set; }
        public decimal? TotalAmount { get; set; }
        public DateTime? FirstDate { get; set; }
        public string MandateStatus { get; set; }
        public string InstallmentStatus { get; set; } // Mapped from Expr1
        public int? InstalmentNumber { get; set; }
        public DateTime? ActionDate { get; set; }

        // Data table fields
        public string Name { get; set; }
        public string FullFirstName { get; set; }
        public string Surname { get; set; }
        public string IDNumber { get; set; } // Mapped from ID_No
        public string Cell { get; set; }
        public string TelHome { get; set; } // Mapped from Tel_Home
        public string TelWork { get; set; } // Mapped from Tel_Work
        public string Acc { get; set; }
        public string? CrCtrlr { get; set; }
    }

    public class IncompleteInstallmentDto
    {
        public string RecordID { get; set; }
        public string ClientNo { get; set; }
        public string LoanRefNo { get; set; }
        public decimal? InstalmentAmount { get; set; }
        public decimal? TotalAmount { get; set; }
        public DateTime? FirstDate { get; set; }
        public string MandateStatus { get; set; }
        public string InstallmentStatus { get; set; }
        public int? InstalmentNumber { get; set; }
        public DateTime? ActionDate { get; set; }

        // Client Data
        public string Name { get; set; }
        public string FullFirstName { get; set; }
        public string Surname { get; set; }
        public string IDNumber { get; set; }
        public string Cell { get; set; }
        public string TelHome { get; set; }
        public string TelWork { get; set; }
        public string Acc { get; set; }
        public string? CrCtrlr { get; set; }
    }

    public class FailedDebitDto
    {
        public string RecordID { get; set; }
        public string FullFirstName { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string Cell { get; set; }
        public string TelHome { get; set; }
        public string Email { get; set; }
        public string Acc { get; set; }
        public decimal InstalmentAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime? ActionDate { get; set; }
    }

    public class MailingList
    {
        public string Name { get; set; }
        public string Subject { get; set; }
        public string EMailMsg { get; set; }
        public string WhatsAppMsg { get; set; }
        public string WordDoc { get; set; }
        public string FromAddress { get; set; }
        public string PDFName { get; set; }
        public string MetaTemplate { get; set; }
        public string MetaParameters { get; set; }
        public string SMSTemplate { get; set; }
        public string SMSParameters { get; set; }
        public string Signature { get; set; }
        public string FromUserName { get; set; }
        public string FromPassword { get; set; }

    }
    public class Templates
    {
        public string Name { get; set; }
        public string Msg { get; set; }
    }
    public class mod_TemplateParameters
    {
        public string Id { get; set; }
        public string Description { get; set; }
        public string Type { get; set; }
    }

    public class GetEmployerRequest
    {
        public string guid { get; set; }
        public string org_cd { get; set; }
        public string branch_cd { get; set; }
        public string employer_cd { get; set; } // Optional, leave empty to iterate
        public string Restart { get; set; }     // "T" to start over, "F" for next
    }

    public class GetEmployerResponse
    {
        public string reply_cd { get; set; }
        public string reply_str { get; set; }
        public string employer_cd { get; set; }
        public string employer_desc { get; set; }
        public string tel_no { get; set; }
    }

    public class EmployerLookupDto
    {
        public int Id { get; set; }
        public string EmployerCode { get; set; }
        public string EmployerDesc { get; set; }
    }

    public class Amplifinresult
    {
        public string? machine { get; set; }
        public string? client_no { get; set; }
        public string? loan_ref_no { get; set; }
        public string? first_dt { get; set; }
        public string? date_adj { get; set; }
        public string? frequency { get; set; }
        public string? track_cd { get; set; }
        public string? collection_day { get; set; }
        public string? total_amt { get; set; }
        public string? inst_amt { get; set; }
        public string? max_inst_amt { get; set; }
        public string? status { get; set; }
        public string? account_type { get; set; }
        public string? bank_acc_no { get; set; }
        public string? bank_branch_cd { get; set; }
        public string? pmt_stream { get; set; }
        public string? mode { get; set; }
        public string? allow_any_cell_no { get; set; }
        public string? allow_tracking { get; set; }
        public string? allow_date_chg { get; set; }
        public string? guid { get; set; }
        public string? org_cd { get; set; }
        public string? branch_cd { get; set; }
        public string? record_id { get; set; }
        public string? reply_cd { get; set; }
        public string? reply_str { get; set; }
    }

    public class CancelMandateRequest : AmplifinBaseRequest
    {
        public string record_id { get; set; }
        public string cancel_auth_req { get; set; } = "F";
        public string mode { get; set; } = "Online";
    }

    public class ExtractedInstalment
    {
        public string record_id { get; set; }
        public string instalment_number { get; set; }
        public string tracking_code { get; set; }
    }

    public class ExtractedInstalmentList
    {
        public List<ExtractedInstalment> instalments { get; set; }
    }

    public class TrackingUpdateResult
    {
        public string record_id { get; set; }
        public string instalment_number { get; set; }
        public string original_tracking { get; set; }
        public bool success { get; set; }
        public string message { get; set; }
    }

    public class BulkTrackingUpdateResponse
    {
        public int total_processed { get; set; }
        public int successful_updates { get; set; }
        public int failed_updates { get; set; }
        public List<TrackingUpdateResult> results { get; set; }
    }
}
