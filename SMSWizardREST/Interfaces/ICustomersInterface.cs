using System.Collections.Generic;
using System.Threading.Tasks;
using SharedModels.DTO;
using SharedModels.DTO.Customer;

namespace SMSWizardREST.Interfaces
{
    public interface ICustomersInterface
    {
        Task<ServiceResponse<dto_Customer>> GetCustomerByIdAsync(int customerId);
        Task<ServiceResponse<dto_Customer>> GetCustomerByIdNumberAsync(string idNumber);
        Task<ServiceResponse<dto_Customer360Summary>> GetCustomer360SummaryAsync(int customerId);
        Task<ServiceResponse<IEnumerable<dto_Customer>>> SearchCustomersAsync(string searchString);
        Task<ServiceResponse<IEnumerable<dto_CustomerTimelineEvent>>> GetCustomerTimelineAsync(int customerId, string? category = null, string? importance = null);
        Task<ServiceResponse<bool>> UpdateCustomerAsync(dto_Customer customer);
    }
}
