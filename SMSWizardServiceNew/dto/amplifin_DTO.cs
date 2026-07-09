using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.dto
{
    public class amplifin_DTO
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
            public string version { get; set; } = "1.0.0";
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
            public DateTime start_dt { get; set; } = DateTime.Now.AddDays(-3);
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
    }
}
