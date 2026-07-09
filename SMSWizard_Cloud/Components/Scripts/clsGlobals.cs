using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Hosting;
using SMSWizard_Cloud.Components.Authentication;
using SMSWizard_Cloud.Components.Model;
using System;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace SMSWizard_Cloud.Components.Scripts
{
    public class clsGlobals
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
        public async Task<string> getLogedinUserRoll(AuthenticationStateProvider authStateProvider)
        {
            string EMail;
            string Role;
            var customAuthStateProvider = (CustomAuthenticationStateProvider)authStateProvider;
            // var userSession = userSessionStorageResult.Success ? userSessionStorageResult.Value : null;
            var stats = await customAuthStateProvider.GetAuthenticationStateAsync();
            var user = stats.User;
            claims = user.Claims;
            return user.FindFirst(c => c.Type == ClaimTypes.Role)?.Value;
            //return user.FindFirst(c => c.Type == ClaimTypes.Name)?.Value;
        }
        public async Task<string> getLogedinUserEmail(AuthenticationStateProvider authStateProvider)
        {
            string EMail;
            string Role;
            var customAuthStateProvider = (CustomAuthenticationStateProvider)authStateProvider;
            // var userSession = userSessionStorageResult.Success ? userSessionStorageResult.Value : null;
            var stats = await customAuthStateProvider.GetAuthenticationStateAsync();
            var user = stats.User;
            claims = user.Claims;
            // Role = user.FindFirst(c => c.Type == ClaimTypes.Role)?.Value;
            return user.FindFirst(c => c.Type == ClaimTypes.Name)?.Value;
        }

        public DateTime UnixTimeStampToDateTime(double unixTimeStamp)
        {
            // Unix timestamp is seconds past epoch
            DateTime dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
            dateTime = dateTime.AddSeconds(unixTimeStamp).ToLocalTime();
            return dateTime;
        }
    }
}
