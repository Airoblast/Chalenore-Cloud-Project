using HeroHubBlazor.Components.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace HeroHubBlazor.Components.Scripts
{
    public class cls_Globals
    {
        private IEnumerable<Claim> claims = Enumerable.Empty<Claim>();
        public string CalculateMD5Hash(string input)
        {
            // To calculate MD5 hash from an input string
            MD5 md5 = MD5.Create();
            byte[] inputBytes = Encoding.ASCII.GetBytes(input);

            byte[] hash = md5.ComputeHash(inputBytes);

            // convert byte array to hex string
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < hash.Length; i++)
            {
                //to make hex string use lower case instead of uppercase add parameter "X2"
                sb.Append(hash[i].ToString("X2"));
            }
            return sb.ToString();
        }
        public async Task<string> getLogedinClaim(AuthenticationStateProvider authStateProvider, string Claim)
        {
            var stats = await authStateProvider.GetAuthenticationStateAsync();
            var user = stats.User;

            if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
            {
                return null;
            }

            // Try exact match first
            var claimValue = user.FindFirst(c => c.Type == Claim)?.Value;
            if (claimValue != null) return claimValue;

            // Try matching by suffix (e.g. "Name" will match "http://.../name")
            claimValue = user.FindFirst(c => c.Type.Split('/').Last().Equals(Claim, StringComparison.OrdinalIgnoreCase))?.Value;
            return claimValue;
        }
    }

    public class clsGlobalVar
    {
        public static int Min;
        public static int Max;
        public static int Count;
        public static bool CloseDialog;
        public static string? ReportJson;
        public static string SelectedMenu = "Home";
    }
}
