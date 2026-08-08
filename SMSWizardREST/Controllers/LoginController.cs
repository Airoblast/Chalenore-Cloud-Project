using DataBase;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SMSWizardREST.Interfaces;
using SMSWizardREST.Model;
using SharedModels.DTO;
using System.Data;
using System.Data.SqlClient;
using static SMSWizardREST.Model.Messages;

namespace SMSWizardREST.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class LoginController : ControllerBase
    {
       

        private readonly AppSettings _mySettings;
        private readonly IAccountService _accountService;
        public LoginController(IOptions<AppSettings> mySettings, IAccountService accountService)
        {
            _mySettings = mySettings.Value;
            _accountService = accountService;
        }

        [Route("/RefreshToken")]
        [HttpPost]
        public async Task<ActionResult<LoginResponceModel>> RefreshToken(RefreshTokenRequest refreshTokenRequest)
        {
            if (refreshTokenRequest is null || string.IsNullOrEmpty(refreshTokenRequest.RefreshToken))
            {
                return BadRequest();
            }

            var token = await _accountService.RefreshJtwAsync(refreshTokenRequest.RefreshToken);
            if (token == null)
            {
                return Unauthorized();
            }

            return Ok(token);
        }

        [Route("/LoginJwt")]
        [HttpPost]
        public async Task<ActionResult<LoginResponceModel>> GetLoginJwt(AccountsLogin _account)
        {
            var token = await _accountService.GetLoginJwtAsync(_account);
            if (token == null) { return null; }
            else
            {
                _accountService.SetTokeninsideCookie(token, HttpContext);
                return Ok(token);
            }
        }

        [Route("/Login")]
        [HttpGet]
        public IActionResult GetLogin(string Email, string Password)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
          
            ssql =
                @"

SELECT        PName, PWord, Email, Role
FROM            PWords
WHERE        (PName = '" + Email + @"') AND (PWord = '" + Password + @"')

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



            List<Accounts> userList = new List<Accounts>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Accounts users = new Accounts();
                users.PName = dt.Rows[i]["PName"].ToString();
                users.PWord = dt.Rows[i]["PWord"].ToString();
                users.Email = dt.Rows[i]["Email"].ToString();
                users.Role = dt.Rows[i]["Role"].ToString();
                userList.Add(users);

                return Ok(userList);
            }

            return BadRequest();

        }

        [Route("/GetCheckClientCell")]
        [HttpGet]
        public async Task<MessagePut> GetCheckClientCell(string Cell)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            MessagePut _MessagePut = new MessagePut();
            string ssql = "";

            if (Cell.Substring(0, 1) == "0")
            {
                try
                {
                    Cell = Cell.Substring(1, 9);
                }
                catch
                {
                    _MessagePut.success = false;
                    return _MessagePut;

                }

            }
            ssql =
           @"SELECT        ToNumber
FROM            WhatsAppMsges_Meta
WHERE        (ToNumber like '%" + Cell + @"%')";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            if (dt.Rows.Count > 0)
            {

                _MessagePut.success = true;
                return _MessagePut;

            }


            _MessagePut.success = false;
            return _MessagePut;

        }


    }
}
