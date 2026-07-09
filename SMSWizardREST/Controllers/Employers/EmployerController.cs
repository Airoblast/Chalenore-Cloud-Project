using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.Interfaces.Employers;

namespace SMSWizardREST.Controllers.Employers
{
    [Route("[controller]")]
    [ApiController]
    public class EmployerController : ControllerBase
    {
        private readonly IEmployerInterface _employerService;

        public EmployerController(IEmployerInterface employerService)
        {
            _employerService = employerService;
        }

        // --- EMPLOYERS ---

        [HttpGet("GetAllEmployers")]
        public async Task<IActionResult> GetAllEmployers()
        {
            var response = await _employerService.GetAllEmployersAsync();
            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

        [HttpGet("GetEmployer/{employerId}")]
        public async Task<IActionResult> GetEmployer(int employerId)
        {
            var response = await _employerService.GetEmployerByIdAsync(employerId);
            if (!response.Success) return NotFound(response);
            return Ok(response);
        }

        [HttpPost("CreateEmployer")]
        public async Task<IActionResult> CreateEmployer([FromBody] EmployerDto employer)
        {
            var response = await _employerService.CreateEmployerAsync(employer);
            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

        [HttpPut("UpdateEmployer")]
        public async Task<IActionResult> UpdateEmployer([FromBody] EmployerDto employer)
        {
            var response = await _employerService.UpdateEmployerAsync(employer);
            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

        [HttpDelete("DeleteEmployer/{employerId}")]
        public async Task<IActionResult> DeleteEmployer(int employerId)
        {
            var response = await _employerService.DeleteEmployerAsync(employerId);
            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

        // --- BRANCHES ---

        [HttpGet("GetBranches/{employerId}")]
        public async Task<IActionResult> GetBranches(int employerId)
        {
            var response = await _employerService.GetBranchesByEmployerIdAsync(employerId);
            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

        [HttpPost("CreateBranch")]
        public async Task<IActionResult> CreateBranch([FromBody] EmployerBranchDto branch)
        {
            var response = await _employerService.CreateBranchAsync(branch);
            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

        [HttpPut("UpdateBranch")]
        public async Task<IActionResult> UpdateBranch([FromBody] EmployerBranchDto branch)
        {
            var response = await _employerService.UpdateBranchAsync(branch);
            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

        [HttpDelete("DeleteBranch/{branchId}")]
        public async Task<IActionResult> DeleteBranch(int branchId)
        {
            var response = await _employerService.DeleteBranchAsync(branchId);
            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

        [HttpPost("CreateContact")]
        public async Task<IActionResult> CreateContact([FromBody] EmployerHRContactDto contact)
        {
            var response = await _employerService.CreateContactAsync(contact);
            return Ok(response);
        }

        [HttpPut("UpdateContact")]
        public async Task<IActionResult> UpdateContact([FromBody] EmployerHRContactDto contact)
        {
            var response = await _employerService.UpdateContactAsync(contact);
            return Ok(response);
        }

        [HttpDelete("DeleteContact/{contactId}")]
        public async Task<IActionResult> DeleteContact(int contactId)
        {
            var response = await _employerService.DeleteContactAsync(contactId);
            return Ok(response);
        }


        [HttpPost("UploadAndImportExcel")]
        public async Task<IActionResult> UploadAndImportExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);

            var response = await _employerService.ImportEmployersFromExcelAsync(stream);

            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

    }
}
