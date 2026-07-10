using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Dapper;
using SharedModels.Model;
using HeroHubRest.Classes;

namespace HeroHubRest.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class MonthEndDatesController : ControllerBase
    {
        private readonly clsDatabase _db;

        public MonthEndDatesController(clsDatabase db)
        {
            _db = db;
        }

        [HttpGet("current")]
        public async Task<ActionResult<MonthEndDates>> GetCurrentMonthEndDates()
        {
            var today = DateTime.Today;

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var sql = @"
                    SELECT TOP 1 [ID], [MonthName], [ShortCode], [DateFrom], [EndDate]
                    FROM [dbo].[MonthEndDates]
                    WHERE @today >= [DateFrom] AND @today <= [EndDate]";

                var current = await connection.QueryFirstOrDefaultAsync<MonthEndDates>(sql, new { today });
                if (current == null)
                {
                    // Fallback: get the latest entry by EndDate
                    var fallbackSql = @"
                        SELECT TOP 1 [ID], [MonthName], [ShortCode], [DateFrom], [EndDate]
                        FROM [dbo].[MonthEndDates]
                        ORDER BY [EndDate] DESC";
                    current = await connection.QueryFirstOrDefaultAsync<MonthEndDates>(fallbackSql);
                }

                if (current == null)
                {
                    return NotFound("No month end dates found.");
                }

                return Ok(current);
            }
        }
    }
}
