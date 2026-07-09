namespace SMSWizardREST.Model
{
    public class Accounts
    {
        public string PName { get; set; }
        public string? PWord { get; set; }
        public string? Email { get; set; }
        public string? Role { get; set; }
    }

    public class RoleAccess
    {
        public string Role { get; set; }
        public bool? SAdmin { get; set; }
        public bool? Admin { get; set; }
        public bool? Reports { get; set; }
        public bool? ClientEdit { get; set; }
        public bool? InBound { get; set; }
        public bool? Template { get; set; }
        public bool? QuickMsg { get; set; }
        public bool? BulkMsg { get; set; }
        public bool? Mobileadvert { get; set; }
        public bool? CreateAuto { get; set; }
        public bool? OpenApp { get; set; }
        public bool? QuickBal { get; set; }
        public bool? ViewClient { get; set; }
        public bool? ViewEmploye { get; set; }
        public bool? WhatsApp { get; set; }
        public bool? Conversation { get; set; }
        public bool? Teams { get; set; }
        public bool? Chatbot { get; set; }
        public bool? FailedStatements { get; set; }
    }

    public class WebDealers
    {
        public List<WebDealer> WebDealer { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class WebDealer
    {
        public string Code { get; set; }
        public string StoreName { get; set; }
        public string TelNo { get; set; }
        public string Email { get; set; }
        public string Owner { get; set; }
        public string? Entry_ID { get; set; }

    }


    public class MailingLists
    {
        public List<MailingList> MailingList { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class MailingList
    {
        public string Name { get; set; }
        public string? Subject { get; set; }
        public string? EMailMsg { get; set; }
        public string? WhatsAppMsg { get; set; }
        public string? WordDoc { get; set; }
        public string? FromAddress { get; set; }
        public string? PDFName { get; set; }
        public string? MetaTemplate { get; set; }
        public string? MetaParameters { get; set; }
        public string? SMSTemplate { get; set; }
        public string? SMSParameters { get; set; }
        public string? FromUserName { get; set; }
        public string? FromPassword { get; set; }

    }
}
