using SharedModels.DTO;
using SharedModels.DTO.Commission;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubRest.Interfaces
{
    public interface ICommissionInterface
    {
        Task<ServiceResponse<IEnumerable<CommissionProfileDto>>> GetAllProfilesAsync();
        Task<ServiceResponse<CommissionProfileDto>> GetProfileByIdAsync(int id);
        Task<ServiceResponse<CommissionProfileDto>> GetProfileByRecipientIdAsync(string recipientId);
        Task<ServiceResponse<CommissionProfileDto>> CreateProfileAsync(CommissionProfileDto profileDto);
        Task<ServiceResponse<bool>> UpdateProfileAsync(int id, CommissionProfileDto profileDto);
        Task<ServiceResponse<bool>> DeleteProfileAsync(int id);
        Task<ServiceResponse<decimal>> CalculateDealCommissionAsync(int applicationId);
        Task<ServiceResponse<bool>> RunMonthEndCommissionAsync(string period);
        Task<ServiceResponse<IEnumerable<CommissionLedgerDto>>> GetLedgerAsync(string period, string? recipientId = null);
        Task<byte[]> GenerateMonthEndReportAsync(string period);
    }
}
