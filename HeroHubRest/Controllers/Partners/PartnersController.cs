using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HeroHubRest.Interfaces.Partners;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using SharedModels.DTO.Partners;

namespace HeroHubRest.Controllers.Partners
{
    [Route("[controller]")]
    [ApiController]
    public class PartnersController : ControllerBase
    {
        private readonly IPartnersService _partnersService;

        public PartnersController(IPartnersService partnersService)
        {
            _partnersService = partnersService;
        }

        [Route("GetOrganisations")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<PartnerOrganisationDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetOrganisations()
        {
            var response = await _partnersService.GetOrganisationsAsync();
            return Ok(response);
        }

        [Route("GetOrganisation/{id}")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<PartnerOrganisationDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<PartnerOrganisationDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetOrganisation(int id)
        {
            var response = await _partnersService.GetOrganisationByIdAsync(id);
            if (!response.Success)
            {
                return NotFound(response);
            }
            return Ok(response);
        }

        [Route("CreateOrganisation")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<int>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CreateOrganisation([FromBody] PartnerOrganisationDto org, [FromQuery] string user = "System")
        {
            if (org == null)
            {
                return BadRequest(new ServiceResponse<int> { Success = false, Message = "Invalid organization data." });
            }
            var response = await _partnersService.CreateOrganisationAsync(org, user);
            return Ok(response);
        }

        [Route("UpdateOrganisation")]
        [HttpPut]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateOrganisation([FromBody] PartnerOrganisationDto org, [FromQuery] string user = "System")
        {
            if (org == null || org.OrganisationID <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid organization data." });
            }
            var response = await _partnersService.UpdateOrganisationAsync(org, user);
            return Ok(response);
        }

        [Route("GetBranchesByOrg/{orgId}")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<PartnerBranchDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetBranchesByOrg(int orgId)
        {
            var response = await _partnersService.GetBranchesByOrgAsync(orgId);
            return Ok(response);
        }

        [Route("GetBranches")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<PartnerBranchDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetBranches()
        {
            var response = await _partnersService.GetAllBranchesAsync();
            return Ok(response);
        }

        [Route("GetBranch/{branchId}")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<PartnerBranchDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<PartnerBranchDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetBranch(int branchId)
        {
            var response = await _partnersService.GetBranchByIdAsync(branchId);
            if (!response.Success)
            {
                return NotFound(response);
            }
            return Ok(response);
        }

        [Route("CreateBranch")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<int>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CreateBranch([FromBody] PartnerBranchDto branch)
        {
            if (branch == null)
            {
                return BadRequest(new ServiceResponse<int> { Success = false, Message = "Invalid branch data." });
            }
            var response = await _partnersService.CreateBranchAsync(branch);
            return Ok(response);
        }

        [Route("UpdateBranch")]
        [HttpPut]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateBranch([FromBody] PartnerBranchDto branch)
        {
            if (branch == null || branch.BranchID <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid branch data." });
            }
            var response = await _partnersService.UpdateBranchAsync(branch);
            return Ok(response);
        }

        [Route("DeleteBranch/{branchId}")]
        [HttpDelete]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteBranch(int branchId)
        {
            if (branchId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid branch ID." });
            }
            var response = await _partnersService.DeleteBranchAsync(branchId);
            return Ok(response);
        }

        [Route("AssignBranch")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> AssignBranch([FromBody] PartnerBranchAssignmentDto assignment)
        {
            if (assignment == null || assignment.BranchID <= 0 || string.IsNullOrEmpty(assignment.SalesRepUserID))
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid assignment data." });
            }
            var response = await _partnersService.AssignBranchAsync(assignment);
            return Ok(response);
        }

        [Route("GetBranchAssignments/{branchId}")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<PartnerBranchAssignmentDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetBranchAssignments(int branchId)
        {
            var response = await _partnersService.GetBranchAssignmentsAsync(branchId);
            return Ok(response);
        }

        [Route("GetPartnerTypes")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<PartnerTypeDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPartnerTypes()
        {
            var response = await _partnersService.GetPartnerTypesAsync();
            return Ok(response);
        }

        [Route("GetPartner360/{orgId}")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<Partner360Dto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<Partner360Dto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPartner360(int orgId)
        {
            var response = await _partnersService.GetPartner360Async(orgId);
            if (!response.Success)
            {
                return NotFound(response);
            }
            return Ok(response);
        }

        [Route("CheckNotificationStatus")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CheckNotificationStatus([FromQuery] string? repId, [FromQuery] string? dealerId, [FromQuery] string? subRepId, [FromQuery] string? userId)
        {
            var response = await _partnersService.CheckPartnerNotificationEnabledAsync(repId, dealerId, subRepId, userId);
            return Ok(response);
        }
    }
}
