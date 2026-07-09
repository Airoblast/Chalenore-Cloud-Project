using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.Models
{
    public class LoginResponceModel
    {
        public string Token { get; set; }
        public long TokenExpired { get; set; }
        public string RefreshToken { get; set; }
    }

    public class AccountsLogin
    {
        public string Password { get; set; }
        public string Email { get; set; }
    }

    
}
