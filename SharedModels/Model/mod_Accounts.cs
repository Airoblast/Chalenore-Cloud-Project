using SharedModels.Modles;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.Model
{
    public class Login
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }
    public class UpdatePassword : BaseEntity
    {
        public string UserID { get; set; }
        public string Password { get; set; }
        public string EntityID { get; set; }


    }
    public class Success
    {
        public bool? success { get; set; }
    }
    public class NewAccount
    {
        public string? Email { get; set; }
        public string? Password { get; set; }
        public string? Guid { get; set; }
    }

    public class AccountsLogin
    {
        public string Password { get; set; }
        public string Email { get; set; }
        public string? Guid { get; set; }
    }
    public class UpdateRefreshToken : BaseEntity
    {
        public string UserID { get; set; }
        public string RefreshToken { get; set; }
        [Required]
        [StringLength(10)]
        public string EntityID { get; set; }


    }
    public class LoginResponceModel
    {
        public string Token { get; set; }
        public long? TokenExpired { get; set; }
        public string RefreshToken { get; set; }
    }
}
