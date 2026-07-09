using HeroHubRest.Interfaces.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubRest.Controllers.Users
{
    [Route("[controller]")]
    [ApiController]
    public class RepMonitoringController : ControllerBase
    {
        private readonly IUsersInterface _usersService;

        public RepMonitoringController(IUsersInterface usersService)
        {
            _usersService = usersService;
        }

        [HttpGet("accounts/{repUserId}")]
        public async Task<ActionResult<List<RepMonitoringAccountDto>>> GetAssignedAccounts(string repUserId, [FromQuery] bool missingCommentsOnly = false)
        {
            try
            {
                var accounts = await _usersService.GetAssignedAccountsAsync(repUserId, missingCommentsOnly);
                return Ok(accounts);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching assigned accounts for rep {repUserId}: {ex.Message}");
                return StatusCode(500, "Internal server error.");
            }
        }

        [HttpGet("comments/{accountUserId}")]
        public async Task<ActionResult<List<RepCommentDto>>> GetCommentHistory(string accountUserId)
        {
            try
            {
                var comments = await _usersService.GetCommentHistoryAsync(accountUserId);
                return Ok(comments);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching comment history for account {accountUserId}: {ex.Message}");
                return StatusCode(500, "Internal server error.");
            }
        }

        [HttpPost("comments")]
        public async Task<ActionResult<bool>> AddComment([FromBody] RepCommentDto comment)
        {
            try
            {
                if (comment == null || string.IsNullOrWhiteSpace(comment.CommentText) || string.IsNullOrWhiteSpace(comment.RepUserId) || string.IsNullOrWhiteSpace(comment.AccountUserId))
                {
                    return BadRequest("Invalid comment data.");
                }

                var success = await _usersService.AddCommentAsync(comment);
                return Ok(success);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding comment: {ex.Message}");
                return StatusCode(500, "Internal server error.");
            }
        }

        [HttpPost("monthend")]
        public async Task<ActionResult<bool>> ExecuteMonthEnd([FromQuery] string? monthEnd = null)
        {
            try
            {
                var success = await _usersService.ExecuteCommentsMonthEndAsync(monthEnd ?? "");
                return Ok(success);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error executing comments month end: {ex.Message}");
                return StatusCode(500, "Internal server error.");
            }
        }
    }
}
