namespace SMSWizard_Cloud.Components.Model
{
    public class Accounts
    {
        public string PName { get; set; }
        public string? PWord { get; set; }
        public string? Email { get; set; }
        public string? Role { get; set; }
    }
    public class AccountsLogin
    {
        public string Password { get; set; }
        public string Email { get; set; }
    }
    public class RoleAccess
    {
        public string Role { get; set; }
        public string SAdmin { get; set; }
        public string Admin { get; set; }
        public string Reports { get; set; }
        public string ClientEdit { get; set; }
        public string InBound { get; set; }
        public string Template { get; set; }
        public string QuickMsg { get; set; }
        public string BulkMsg { get; set; }
        public string Mobileadvert { get; set; }
        public string CreateAuto { get; set; }
        public string OpenApp { get; set; }
        public string QuickBal { get; set; }
        public string ViewClient { get; set; }
        public string ViewEmploye { get; set; }
        public string WhatsApp { get; set; }
        public string Conversation { get; set; }
        public string Teams { get; set; }
        public string Chatbot { get; set; }
        public string FailedStatements { get; set; }
    }

    public class UpdateRefreshToken
    {
        public string UserID { get; set; }
        public string RefreshToken { get; set; }



    }
   
}
