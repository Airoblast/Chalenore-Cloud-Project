using SMSWizardREST.Model;

namespace SMSWizardREST.Interfaces
{
    public interface IAccountService
    {
        Task<LoginResponceModel> GetLoginJwtAsync(AccountsLogin _account);
      
        Task<LoginResponceModel> RefreshJtwAsync(string RefreshToken);
        public void SetTokeninsideCookie(LoginResponceModel loginResponce, HttpContext context);
    }
}
