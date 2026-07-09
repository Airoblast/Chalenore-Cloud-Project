namespace SMSWizard_Cloud.Components.Model
{
    public class BatchItems
    {
        public string BatchNo { get; set; }
        public decimal Account_No { get; set; }
        public string? Name { get; set; }
        public string? Postal_Address_1 { get; set; }
        public string? Postal_Address_2 { get; set; }
        public string? Postal_Address_3 { get; set; }
        public string? Postal_Address_4 { get; set; }
        public decimal Postal_Code { get; set; }
        public decimal Overdue { get; set; }
        public DateTime First_Payment { get; set; }
        public DateTime Last_Payment { get; set; }
        public string? Creditor_Name { get; set; }
        public string? Item_Desc { get; set; }
        public decimal Acc_Type { get; set; }
        public decimal Branch { get; set; }
        public decimal Bank_Account_No { get; set; }
        public decimal DOM { get; set; }
        public decimal Monthly_Install { get; set; }
        public decimal Current_Balance { get; set; }
        public decimal Total_Due { get; set; }
        public string? Credit_Controller { get; set; }
        public string? First_Names { get; set; }
        public string? Surname { get; set; }
        public decimal SA_ID_No { get; set; }
        public decimal Empl_No { get; set; }
        public string? Work_Address { get; set; }
        public string? Column26 { get; set; }
        public string? Column27 { get; set; }
        public string? Column28 { get; set; }
        public string? Column29 { get; set; }
        public string? Column30 { get; set; }
        public string? Street_Address { get; set; }
        public string? Column32 { get; set; }
        public string? Column33 { get; set; }
        public string? Column34 { get; set; }
        public string? Column35 { get; set; }
        public decimal Cellphone { get; set; }
        public decimal Home_Tel { get; set; }
        public decimal Work_Tel { get; set; }
        public string? WhatsApp_No { get; set; }
        public string? Employer { get; set; }
        public decimal Imperica_Score { get; set; }
        public DateTime Imperica { get; set; }
        public decimal Auth_No { get; set; }
        public string? G_ood_B_ad { get; set; }
        public DateTime Date_of_Birth { get; set; }
        public decimal EasyPayNo { get; set; }
        public string? Supplier_Type { get; set; }
        public string? Language { get; set; }
        public string? Email { get; set; }
        public string? Status { get; set; }
        public string? LetterDate { get; set; }
    }

    public class BatchHeader
    {
        public string BatchNo { get; set; }
        public DateTime Date {get;set;}
	    public string Template { get; set; }
        public string TemplateMeta { get; set; }
        public string TemplateSMS { get; set; }
    }

    public class Batch
    {
        public string BatchNo { get; set; }
        public DateTime Date { get; set; }
        public string Template { get; set; }
        public int NumberOfMessages { get; set; }
        public int SendMessages { get; set; }

    }
    public class BatchItemDto
    {
        public string BatchNo { get; set; }
        public DateTime BatchDate { get; set; }
        public string AccountNo { get; set; } // Renamed from [Account No] for C# naming conventions
        public string Name { get; set; }
        public decimal Overdue { get; set; }
        public DateTime? FirstPaymentDate { get; set; } // Renamed and made nullable
        public DateTime? LastPaymentDate { get; set; }  // Renamed and made nullable
        public string ItemDesc { get; set; }            // Renamed
        public decimal MonthlyInstall { get; set; }     // Renamed
        public decimal CurrentBalance { get; set; }     // Renamed
        public decimal TotalDue { get; set; }           // Renamed
        public string SAIDNo { get; set; }              // Renamed
        public string Cellphone { get; set; }
        public string HomeTel { get; set; }             // Renamed
        public string WorkTel { get; set; }             // Renamed
        public string WhatsAppNo { get; set; }          // Renamed
        public string Email { get; set; }
        public string Status { get; set; }
        public string? LetterDate { get; set; }       // Renamed and made nullable
    }

    public class BatchItemStatDto
    {
        public string BatchNo { get; set; }
        public decimal Qty { get; set; }
        public string Status { get; set; }
    }
}
