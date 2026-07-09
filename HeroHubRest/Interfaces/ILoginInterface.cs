using SharedModels.Model;

namespace HeroHubRest.Interfaces
{
    public interface ILoginInterface
    {
        Task<LoginResponceModel> GetLoginJwtAsync(AccountsLogin _account);

        Task<LoginResponceModel> RefreshJtwAsync(string RefreshToken);
        public void SetTokeninsideCookie(LoginResponceModel loginResponce, HttpContext context);
    }
}
