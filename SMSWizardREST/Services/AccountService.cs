using DataBase;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SMSWizardREST.Classes;
using SMSWizardREST.Interfaces;
using SMSWizardREST.Model;
using System.Data;
using System.Data.SqlClient;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using static SMSWizardREST.Model.Messages;

namespace SMSWizardREST.Services
{
    public class AccountService : IAccountService
    {
        private readonly IConfiguration _configuration;
        public AccountService( IConfiguration configuration)
        {
            _configuration = configuration;
        }
        public async Task<LoginResponceModel> GetLoginJwtAsync(AccountsLogin _account)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"

SELECT       ID, PName, PWord, Email, Role, case when approvertype is null then '' else approvertype end as approvertype
FROM            PWords
WHERE        (PName = '" + _account.Email + @"') AND (PWord = '" + _account.Password + @"')

";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            if (dt.Rows.Count == 0) { return null; }

           
            var token = GenerateJwtToken(dt.Rows[0]["PName"].ToString(), dt.Rows[0]["PName"].ToString(), dt.Rows[0]["Role"].ToString(), dt.Rows[0]["ID"].ToString(), isRefreshToken: false, dt.Rows[0]["approvertype"].ToString());
            var refreshToken = GenerateJwtToken(dt.Rows[0]["PName"].ToString(), dt.Rows[0]["PName"].ToString(), dt.Rows[0]["Role"].ToString(), dt.Rows[0]["ID"].ToString(), isRefreshToken: false, dt.Rows[0]["approvertype"].ToString());

            await UpdateRefresh(dt.Rows[0]["ID"].ToString(), refreshToken);


            return  new LoginResponceModel { RefreshToken = refreshToken, Token = token, TokenExpired = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds() };

        }

        public async Task<LoginResponceModel> RefreshJtwAsync(string RefreshToken)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = @"
SELECT ID, PName, Email, Role, case when approvertype is null then '' else approvertype end as approvertype
FROM PWords
WHERE RefreshToken = @RefreshToken";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.AddWithValue("@RefreshToken", RefreshToken);
                da.SelectCommand = cmd;
                da.Fill(ds);
                dt = ds.Tables[0];
            }

            if (dt.Rows.Count == 0)
            {
                return null; // Invalid or expired refresh token
            }

            var userRow = dt.Rows[0];

            // Generate a new access token and a new refresh token (token rotation)
            var newAccessToken = GenerateJwtToken(userRow["PName"].ToString(), userRow["PName"].ToString(), userRow["Role"].ToString(), userRow["ID"].ToString(), isRefreshToken: false, userRow["approvertype"].ToString());
            var newRefreshToken = GenerateJwtToken(userRow["PName"].ToString(), userRow["PName"].ToString(), userRow["Role"].ToString(), userRow["ID"].ToString(), isRefreshToken: true, userRow["approvertype"].ToString());

            // Update the database with the new refresh token
            await UpdateRefresh(userRow["ID"].ToString(), newRefreshToken);

            // Return the new tokens
            return new LoginResponceModel { RefreshToken = newRefreshToken, Token = newAccessToken, TokenExpired = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds() };
        }

        public void SetTokeninsideCookie(LoginResponceModel loginResponce, HttpContext context)
        {
            context.Response.Cookies.Append("accessToken", loginResponce.Token,
              new CookieOptions
              {
                  Expires = DateTimeOffset.UtcNow.AddMinutes(35),
                  HttpOnly = true,
                  IsEssential = true,
                  Secure = true,
                  SameSite = Microsoft.AspNetCore.Http.SameSiteMode.None // <-- ADD THIS

              });

            context.Response.Cookies.Append("refreshToken", loginResponce.RefreshToken,
               new CookieOptions
               {
                   Expires = DateTimeOffset.UtcNow.AddDays(7),
                   HttpOnly = true,
                   IsEssential = true,
                   Secure = true,
                   SameSite = Microsoft.AspNetCore.Http.SameSiteMode.None // <-- ADD THIS

               });
        }

        public string GenerateJwtToken( string Username, string Name, string Roll, string UserID, bool isRefreshToken, string approverType)
        {
            var claims = new[]
            {
                 new Claim(ClaimTypes.Name, Username),
                new Claim(ClaimTypes.Role, Roll),
                new Claim("UserID", UserID),
                new Claim("AvatarURL", ""),
                new Claim("Name", Name),
                new Claim("ApproverType", approverType)
            };
            string secret = _configuration.GetValue<string>($"Jwt:{(isRefreshToken ? "RefreshTokenSecret" : "Secret")}");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: "ChallenoreWizardAPI",
                audience: "ChallenoreWizardUsers",
                claims: claims,
                expires: DateTime.UtcNow.AddHours(isRefreshToken ? 8 : 1),
                signingCredentials: creds
                );
            return new JwtSecurityTokenHandler().WriteToken(token);


        }


        public async Task UpdateRefresh(string ID, string RToken)
        {
            clsDatabase _db = new clsDatabase();
            cls_ChalenoreFinance _cF = new cls_ChalenoreFinance();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       PWords
SET                RefreshToken = @RToken
WHERE        (ID = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = ID;
                cmd.Parameters.Add("@RToken", SqlDbType.NVarChar).Value = RToken;




                try
                {
                    cmd.ExecuteNonQuery();
                   
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                  
                }

            }
        }
    }
}
