using System.ComponentModel.DataAnnotations;

namespace SMSWizardREST.Model
{
    public class UpdateRefreshToken
    {
        public string UserID { get; set; }
        public string RefreshToken { get; set; }

    }

    public class LoginResponceModel
    {
        public string Token { get; set; }
        public long? TokenExpired { get; set; }
        public string RefreshToken { get; set; }
    }

    public class AccountsLogin
    {
        public string Password { get; set; }
        public string Email { get; set; }
    }
}
