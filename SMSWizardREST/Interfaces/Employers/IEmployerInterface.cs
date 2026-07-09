using SharedModels.DTO;
using SMSWizardREST.DTO;

namespace SMSWizardREST.Interfaces.Employers
{
    public interface IEmployerInterface
    {
        // Employer (Parent) Methods
        Task<ServiceResponse<IEnumerable<EmployerDto>>> GetAllEmployersAsync();
        Task<ServiceResponse<EmployerDto>> GetEmployerByIdAsync(int employerId);
        Task<ServiceResponse<int>> CreateEmployerAsync(EmployerDto employer);
        Task<ServiceResponse<bool>> UpdateEmployerAsync(EmployerDto employer);
        Task<ServiceResponse<bool>> DeleteEmployerAsync(int employerId); // Soft Delete

        // Branch (Child) Methods
        Task<ServiceResponse<IEnumerable<EmployerBranchDto>>> GetBranchesByEmployerIdAsync(int employerId);
        Task<ServiceResponse<int>> CreateBranchAsync(EmployerBranchDto branch);
        Task<ServiceResponse<bool>> UpdateBranchAsync(EmployerBranchDto branch);
        Task<ServiceResponse<bool>> DeleteBranchAsync(int branchId); // Hard Delete

        Task<ServiceResponse<bool>> CreateContactAsync(EmployerHRContactDto contact);
        Task<ServiceResponse<bool>> UpdateContactAsync(EmployerHRContactDto contact);
        Task<ServiceResponse<bool>> DeleteContactAsync(int contactId);
        Task<ServiceResponse<bool>> ImportEmployersFromExcelAsync(Stream fileStream);
    }
}
