using HeroHubRest.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedModels.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HeroHubRest.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RbacController : ControllerBase
    {
        private readonly IRbacInterface _rbacService;

        public RbacController(IRbacInterface rbacService)
        {
            _rbacService = rbacService;
        }

        [HttpGet("Roles")]
        public async Task<ActionResult<List<string>>> GetRoles()
        {
            try
            {
                var roles = await _rbacService.GetRolesAsync();
                return Ok(roles);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("Menu/All")]
        public async Task<ActionResult<List<MenuItemDto>>> GetAllMenuItems()
        {
            try
            {
                var menuItems = await _rbacService.GetAllMenuItemsAsync();
                return Ok(menuItems);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [Authorize]
        [HttpGet("Menu/Authorized")]
        public async Task<ActionResult<List<MenuItemDto>>> GetAuthorizedMenu()
        {
            try
            {
                var roles = User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(c => c.Value).ToList();
                if (!roles.Any())
                {
                    var roleClaim = User.FindFirst("role")?.Value;
                    if (roleClaim != null) roles.Add(roleClaim);
                }

                if (!roles.Any())
                {
                    return Ok(new List<MenuItemDto>());
                }

                string userId = User.FindFirst("UserID")?.Value ?? string.Empty;
                var menuItems = await _rbacService.GetAuthorizedMenuAsync(roles, userId);
                return Ok(menuItems);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost("Menu")]
        public async Task<ActionResult<long>> CreateMenuItem([FromBody] MenuItemDto item)
        {
            if (item == null || string.IsNullOrEmpty(item.Title))
            {
                return BadRequest("Title is required.");
            }

            try
            {
                long newId = await _rbacService.CreateMenuItemAsync(item);
                return Ok(newId);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPut("Menu")]
        public async Task<ActionResult<bool>> UpdateMenuItem([FromBody] MenuItemDto item)
        {
            if (item == null || item.MenuItemID <= 0 || string.IsNullOrEmpty(item.Title))
            {
                return BadRequest("Valid MenuItemID and Title are required.");
            }

            try
            {
                bool success = await _rbacService.UpdateMenuItemAsync(item);
                return Ok(success);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpDelete("Menu/{id}")]
        public async Task<ActionResult<bool>> DeleteMenuItem(long id)
        {
            if (id <= 0)
            {
                return BadRequest("Invalid MenuItem ID.");
            }

            try
            {
                bool success = await _rbacService.DeleteMenuItemAsync(id);
                return Ok(success);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("Reports/All")]
        public async Task<ActionResult<List<ReportAdminListDto>>> GetAllReports()
        {
            try
            {
                var reports = await _rbacService.GetAllReportsAsync();
                return Ok(reports);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("Permissions")]
        public async Task<ActionResult<RbacPermissionsDto>> GetPermissions([FromQuery] string role)
        {
            if (string.IsNullOrEmpty(role))
            {
                return BadRequest("Role is required.");
            }

            try
            {
                var permissions = await _rbacService.GetPermissionsAsync(role);
                return Ok(permissions);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost("Permissions")]
        public async Task<ActionResult<bool>> SavePermissions([FromBody] RbacSavePermissionsDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.Role))
            {
                return BadRequest("Invalid request body.");
            }

            try
            {
                bool success = await _rbacService.SavePermissionsAsync(dto);
                return Ok(success);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
