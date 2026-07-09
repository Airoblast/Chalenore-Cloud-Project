using HeroHubRest.Interfaces;
using HeroHubRest.Interfaces.Users;
using HeroHubRest.Services.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SharedModels.DTO;
using SharedModels.DTO.Dealers;
using SharedModels.Model;

namespace HeroHubRest.Controllers.Users
{
    [Route("[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly AppSettings _mySettings;
        private readonly IUsersInterface _UsersService;
        public UsersController(IOptions<AppSettings> mySettings, IUsersInterface usersService)
        {
            _mySettings = mySettings.Value;
            _UsersService = usersService;
        }

        [Route("/GetUsersAsync")]
        [HttpGet]
        public async Task<ActionResult<List<dto_AllUsers>>> GetAllUsers()
        {
            try
            {
                var users = await _UsersService.GetAllUsersAsync();

                if (users == null || users.Count == 0)
                {
                    return NotFound("No users were found.");
                }

                return Ok(users);
            }
            catch (Exception ex)
            {
                // Log the exception (e.g., using a logging framework)
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/GetUserAsync")]
        [HttpGet]
        public async Task<ActionResult<UserProfileDto>> GetUserAsync(string UserID)
        {
            try
            {
                var users = await _UsersService.GetUserProfileAsync(UserID);

                if (users == null)
                {
                    return NotFound("No users were found.");
                }

                return Ok(users);
            }
            catch (Exception ex)
            {
                // Log the exception (e.g., using a logging framework)
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }


        [Route("/UpdateUser")]
        [HttpPost]
        public async Task<ActionResult<bool>> UpdateUser(UserProfileDto profile)
        {
            try
            {
                var users = await _UsersService.UpdateUserProfileAsync(profile);

                if (users == null)
                {
                    return NotFound("No users were found.");
                }

                return Ok(true);
            }
            catch (Exception ex)
            {
                // Log the exception (e.g., using a logging framework)
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/UpdateUserPassword")]
        [HttpPost]
        public async Task<ActionResult<bool>> UpdateUserPassword(string Password, UserProfileDto profile)
        {
            try
            {
                var users = await _UsersService.UpdateUserProfilePasswordAsync(Password, profile);

                if (users == null)
                {
                    return NotFound("No users were found.");
                }

                return Ok(true);
            }
            catch (Exception ex)
            {
                // Log the exception (e.g., using a logging framework)
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/ChangePassword")]
        [HttpPost]
        public async Task<ActionResult<bool>> ChangePassword(PasswordChangeDto passwordChange)
        {
            try
            {
                // Extract UserID from JWT claims for security
                string userId = User.FindFirst("UserID")?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized("User ID not found in token.");
                }

                var success = await _UsersService.ChangePasswordAsync(userId, passwordChange);

                if (!success)
                {
                    return BadRequest("Failed to change password. Please verify your current password.");
                }

                return Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/AddUser")]
        [HttpPut]
        public async Task<ActionResult<string>> AddUser(NewUserProfileDto profile)
        {
            try
            {
                var result = await _UsersService.AddUserProfileAsync(profile);

                if (string.IsNullOrEmpty(result.Token))
                {
                    return BadRequest("Failed to create user.");
                }

                return Ok(result.Token);
            }
            catch (Exception ex)
            {
                // Log the exception (e.g., using a logging framework)
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/UpdateUserAsync")]
        [HttpPut]
        public async Task<ActionResult<bool>> UpdateUserAsync(UserProfileDto profile)
        {
            try
            {
                var result = await _UsersService.UpdateUserProfileAsync(profile);

                if (!result)
                {
                    return BadRequest("Failed to update user.");
                }

                return Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }
        [Route("/ValidateResetToken")]
        [HttpGet]
        public async Task<ActionResult<bool>> ValidateResetToken(string token)
        {
            try
            {
                var isValid = await _UsersService.ValidateResetTokenAsync(token);

                if (!isValid)
                {
                    return BadRequest("Invalid or expired reset token.");
                }

                return Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/ResetPassword")]
        [HttpPost]
        public async Task<ActionResult<bool>> ResetPassword(PasswordResetSubmitDto submitDto)
        {
            try
            {
                var success = await _UsersService.ResetPasswordAsync(submitDto);

                if (!success)
                {
                    return BadRequest("Failed to reset password. The token may be invalid or expired.");
                }

                return Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/GeneratePasswordReset")]
        [HttpPost]
        public async Task<ActionResult<string>> GeneratePasswordReset([FromQuery] string userId)
        {
            try
            {
                var token = await _UsersService.GenerateResetTokenAsync(userId);

                if (string.IsNullOrEmpty(token))
                {
                    return BadRequest("Failed to generate token. User may not exist.");
                }

                return Ok(token);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/DisableUser")]
        [HttpPost]
        public async Task<ActionResult<bool>> DisableUser([FromQuery] string userId)
        {
            try
            {
                var success = await _UsersService.DisableUserAsync(userId);

                if (!success)
                {
                    return BadRequest("Failed to disable user.");
                }

                return Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }
        [Route("/AddUserToHierarchy")]
        [HttpPost]
        public async Task<ActionResult<bool>> AddUserToHierarchy(UserHierarchyRequestDto request)
        {
            try
            {
                var success = await _UsersService.AddUserToHierarchyAsync(request);
                return Ok(success);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/RemoveUserFromHierarchy")]
        [HttpDelete]
        public async Task<ActionResult<bool>> RemoveUserFromHierarchy([FromQuery] string parentId, [FromQuery] string childId)
        {
            try
            {
                var success = await _UsersService.RemoveUserFromHierarchyAsync(parentId, childId);
                return Ok(success);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/GetUserHierarchy")]
        [HttpGet]
        public async Task<ActionResult<List<HierarchyNodeDto>>> GetUserHierarchy([FromQuery] string userId, [FromQuery] bool getChildren = true)
        {
            try
            {
                var nodes = await _UsersService.GetUserHierarchyAsync(userId, getChildren);
                return Ok(nodes);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }
        [Route("/GetHierarchyMap")]
        [HttpGet]
        public async Task<ActionResult<HierarchyMapDto>> GetHierarchyMap([FromQuery] string userId)
        {
            try
            {
                var map = await _UsersService.GetHierarchyMapAsync(userId);
                
                if (map == null)
                {
                    return NotFound("Hierarchy map not found.");
                }

                return Ok(map);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }

        [Route("/GetRepNameFromHierarchy")]
        [HttpGet]
        public async Task<ActionResult<string>> GetRepNameFromHierarchy([FromQuery] string userId)
        {
            try
            {
                var repName = await _UsersService.GetRepNameFromHierarchyAsync(userId);

                if (string.IsNullOrEmpty(repName))
                {
                    return NotFound("No rep found in hierarchy.");
                }

                return Ok(repName);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }
        [Route("/GetHierarchyDealers")]
        [HttpGet]
        public async Task<ActionResult<List<DealerDto>>> GetHierarchyDealers([FromQuery] string userId)
        {
            try
            {
                var dealers = await _UsersService.GetHierarchyDealersAsync(userId);
                return Ok(dealers);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }
        [Route("/GetUserNameByRepCode")]
        [HttpGet]
        public async Task<ActionResult<string>> GetUserNameByRepCode([FromQuery] string repCode)
        {
            try
            {
                var userName = await _UsersService.GetUserNameByRepCodeAsync(repCode);

                if (string.IsNullOrEmpty(userName))
                {
                    return NotFound("No user found for this rep code.");
                }

                return Ok(userName);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller: {ex.Message}");
                return StatusCode(500, "Internal server error.");
            }
        }

        [Route("/CheckCodeExists")]
        [HttpGet]
        public async Task<ActionResult<List<dto_AllUsers>>> CheckCodeExists([FromQuery] string code, [FromQuery] string? excludeUserId)
        {
            try
            {
                var users = await _UsersService.CheckCodeExistsAsync(code, excludeUserId);
                return Ok(users);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred in the controller (CheckCodeExists): {ex.Message}");
                return StatusCode(500, "Internal server error. Please check the logs for details.");
            }
        }
    }
}
