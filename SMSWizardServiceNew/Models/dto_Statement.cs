using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.Models
{
    public class dto_Statement
    {
        // Column A
        public string Excl { get; set; } // Assuming string, adjust if boolean/enum
                                         // Column B
        public string Cellphone { get; set; }
        // Column C
        public string WhatsApp { get; set; }
        // Column D
        public string Email { get; set; }
        // Column E
        public string Initials { get; set; }
        // Column F
        public string Forename1 { get; set; } // Renamed from "Forename 1" for C# property naming conventions
                                              // Column G
        public string Surname { get; set; }
        // Column H
        public string PostalAddress1 { get; set; } // Renamed from "Postal Address 1"
                                                   // Column I
        public string PostalAddress2 { get; set; } // Renamed from "Postal Address 2"
                                                   // Column J
        public string PostalAddress3 { get; set; } // Renamed from "Postal Address 3"
                                                   // Column K
        public string PostalAddress4 { get; set; } // Renamed from "Postal Address 4"
                                                   // Column L
        public string PostalCode { get; set; }
        // Column M
        public DateTime StartDate { get; set; }
        // Column N
        public DateTime EndDate { get; set; }
        // Column O
        public string AccountNo { get; set; } // Renamed from "Account No"
                                              // Column P
        public int TermsInMonths { get; set; } // Renamed from "Terms in Months"
                                               // Column Q
        public decimal OpeningBalance { get; set; }
        // Column R
        public decimal ClosingBalance { get; set; }
        // Column S
        public decimal Days120 { get; set; } // Renamed from "120 Days"
                                             // Column T
        public decimal Days90 { get; set; }  // Renamed from "90 Days"
                                             // Column U
        public decimal Days60 { get; set; }  // Renamed from "60 Days"
                                             // Column V
        public decimal Days30 { get; set; }  // Renamed from "30 Days"
                                             // Column W
        public decimal CurrentTotal { get; set; }
        // Column X
        public decimal OutstBal { get; set; } // Renamed from "Outst_Bal"
                                              // Column Y
        public decimal Instlm { get; set; }
        // Column Z
        public decimal TotalArrear { get; set; } // Renamed from "Total_arrear"
                                                 // Column AA
        public string UTDMsg1 { get; set; } // Renamed from "UTD_Msg_1"
                                            // Column AB
        public string UTDMsg2 { get; set; } // Renamed from "UTD_Msg_2"
                                            // Column AC
        public string ARRMsg1 { get; set; } // Renamed from "ARR_Msg_1"
                                            // Column AD
        public string ARRMsg2 { get; set; } // Renamed from "ARR_Msg_2"
                                            // Column AE
        public string DBCR { get; set; } // Renamed from "DB/CR"
                                         // Column AF
        public DateTime TranDate { get; set; }
        // Column AG
        public string Reference { get; set; }
        // Column AH
        public string Description { get; set; }
        // Column AI
        public decimal Value { get; set; }
    }
}
