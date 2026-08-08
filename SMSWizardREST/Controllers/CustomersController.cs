using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using SharedModels.DTO.Customer;
using SMSWizardREST.Interfaces;

namespace SMSWizardREST.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CustomersController : ControllerBase
    {
        private readonly ICustomersInterface _customersService;

        public CustomersController(ICustomersInterface customersService)
        {
            _customersService = customersService;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ServiceResponse<dto_Customer>>> GetCustomerById(int id)
        {
            var result = await _customersService.GetCustomerByIdAsync(id);
            if (!result.Success) return NotFound(result);
            return Ok(result);
        }

        [HttpGet("by-idnumber/{idNumber}")]
        public async Task<ActionResult<ServiceResponse<dto_Customer>>> GetCustomerByIdNumber(string idNumber)
        {
            var result = await _customersService.GetCustomerByIdNumberAsync(idNumber);
            if (!result.Success) return NotFound(result);
            return Ok(result);
        }

        [HttpGet("{id}/summary")]
        public async Task<ActionResult<ServiceResponse<dto_Customer360Summary>>> GetCustomer360Summary(int id)
        {
            var result = await _customersService.GetCustomer360SummaryAsync(id);
            if (!result.Success) return NotFound(result);
            return Ok(result);
        }

        [HttpGet("{id}/timeline")]
        public async Task<ActionResult<ServiceResponse<IEnumerable<dto_CustomerTimelineEvent>>>> GetCustomerTimeline(
            int id, 
            [FromQuery] string? category = null, 
            [FromQuery] string? importance = null)
        {
            var result = await _customersService.GetCustomerTimelineAsync(id, category, importance);
            if (!result.Success) return NotFound(result);
            return Ok(result);
        }

        [HttpGet("search")]
        public async Task<ActionResult<ServiceResponse<IEnumerable<dto_Customer>>>> SearchCustomers([FromQuery] string query)
        {
            if (string.IsNullOrEmpty(query))
            {
                return BadRequest(new ServiceResponse<IEnumerable<dto_Customer>>
                {
                    Success = false,
                    Message = "Search query cannot be empty."
                });
            }
            var result = await _customersService.SearchCustomersAsync(query);
            return Ok(result);
        }

        [HttpPost("update")]
        public async Task<ActionResult<ServiceResponse<bool>>> UpdateCustomer([FromBody] dto_Customer customer)
        {
            if (customer == null)
            {
                return BadRequest(new ServiceResponse<bool>
                {
                    Success = false,
                    Message = "Customer details cannot be null."
                });
            }
            var result = await _customersService.UpdateCustomerAsync(customer);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }
    }
}
