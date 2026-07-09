using HeroHubRest.Classes;
using HeroHubRest.Interfaces;
using System.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using SharedModels.Model;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;


namespace HeroHubRest.Services
{
    public class LoginService : ILoginInterface
    {
        private readonly IConfiguration _configuration;
        private readonly clsDatabase _db;
        public LoginService(IConfiguration configuration, clsDatabase db)
        {
            _configuration = configuration;
            _db = db;
        }


        public async Task<LoginResponceModel> GetLoginJwtAsync(AccountsLogin _account)
        {
            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql = @"SELECT       ID, PName, PWord, Email, Role
FROM            PWords
WHERE        (Email = @Email OR CellNo = @Email) AND (PWord = @Password) AND (Platform = 'HeroHub')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Parameters.AddWithValue("@Email", _account.Email);
                cmd.Parameters.AddWithValue("@Password", _account.Password);
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            if (dt.Rows.Count == 0)
            {
                SharedModels.Classes.SystemEventLogger.Log(
                    "AUTH_FAILED",
                    "User Login Failed",
                    "HeroHubRest",
                    user: _account?.Email,
                    details: "Invalid credentials for HeroHub login attempt.");
                return null;
            }


            var token = GenerateJwtToken(dt.Rows[0]["Email"].ToString(), dt.Rows[0]["PName"].ToString(), dt.Rows[0]["Role"].ToString(), dt.Rows[0]["ID"].ToString(), isRefreshToken: false);
            var refreshToken = GenerateJwtToken(dt.Rows[0]["Email"].ToString(), dt.Rows[0]["PName"].ToString(), dt.Rows[0]["Role"].ToString(), dt.Rows[0]["ID"].ToString(), isRefreshToken: true);

            await UpdateRefresh(dt.Rows[0]["ID"].ToString(), refreshToken);

            SharedModels.Classes.SystemEventLogger.Log(
                "AUTH_LOGIN",
                "User Login",
                "HeroHubRest",
                user: dt.Rows[0]["Email"].ToString());


            return new LoginResponceModel { RefreshToken = refreshToken, Token = token, TokenExpired = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds() };

        }

        public async Task<LoginResponceModel> RefreshJtwAsync(string RefreshToken)
        {
            // 1. Find the user by the provided refresh token
            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = @"
SELECT ID, PName, Email, Role
FROM PWords
WHERE RefreshToken = @RefreshToken AND Platform = 'HeroHub'";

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

            // 2. Generate a new access token and a new refresh token (token rotation)
            var newAccessToken = GenerateJwtToken(userRow["Email"].ToString(), userRow["PName"].ToString(), userRow["Role"].ToString(), userRow["ID"].ToString(), isRefreshToken: false);
            var newRefreshToken = GenerateJwtToken(userRow["Email"].ToString(), userRow["PName"].ToString(), userRow["Role"].ToString(), userRow["ID"].ToString(), isRefreshToken: true);

            // 3. Update the database with the new refresh token
            await UpdateRefresh(userRow["ID"].ToString(), newRefreshToken);

            // 4. Return the new tokens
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

        public string GenerateJwtToken(string Username, string Name, string Roll, string UserID, bool isRefreshToken)
        {
            var claims = new[]
            {
                 new Claim(ClaimTypes.Name, Username),
                new Claim(ClaimTypes.Role, Roll),
                new Claim("UserID", UserID),
                new Claim("AvatarURL", ""),
                new Claim("Name", Name)
            };
            string secret = _configuration.GetValue<string>($"Jwt:{(isRefreshToken ? "RefreshTokenSecret" : "Secret")}");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: "HeroHubAPI",
                audience: "HeroHubUsers",
                claims: claims,
                expires: DateTime.UtcNow.AddHours(isRefreshToken ? 8 : 1),
                signingCredentials: creds
                );
            return new JwtSecurityTokenHandler().WriteToken(token);


        }


        public async Task UpdateRefresh(string ID, string RToken)
        {
            //clsDatabase _db = new clsDatabase();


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
