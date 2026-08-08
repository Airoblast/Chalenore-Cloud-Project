using System.Collections.Generic;
using System.Threading.Tasks;
using SharedModels.DTO;
using SharedModels.DTO.Partners;

namespace HeroHubRest.Interfaces.Partners
{
    public interface IPartnersService
    {
        Task<ServiceResponse<List<PartnerOrganisationDto>>> GetOrganisationsAsync();
        Task<ServiceResponse<PartnerOrganisationDto>> GetOrganisationByIdAsync(int id);
        Task<ServiceResponse<int>> CreateOrganisationAsync(PartnerOrganisationDto org, string user);
        Task<ServiceResponse<bool>> UpdateOrganisationAsync(PartnerOrganisationDto org, string user);
        Task<ServiceResponse<List<PartnerBranchDto>>> GetBranchesByOrgAsync(int orgId);
        Task<ServiceResponse<List<PartnerBranchDto>>> GetAllBranchesAsync();
        Task<ServiceResponse<PartnerBranchDto>> GetBranchByIdAsync(int branchId);
        Task<ServiceResponse<int>> CreateBranchAsync(PartnerBranchDto branch);
        Task<ServiceResponse<bool>> UpdateBranchAsync(PartnerBranchDto branch);
        Task<ServiceResponse<bool>> DeleteBranchAsync(int branchId);
        Task<ServiceResponse<bool>> AssignBranchAsync(PartnerBranchAssignmentDto assignment);
        Task<ServiceResponse<List<PartnerBranchAssignmentDto>>> GetBranchAssignmentsAsync(int branchId);
        Task<ServiceResponse<List<PartnerTypeDto>>> GetPartnerTypesAsync();
        Task<ServiceResponse<Partner360Dto>> GetPartner360Async(int orgId);
        Task<ServiceResponse<bool>> CheckPartnerNotificationEnabledAsync(string? repId, string? dealerId, string? subRepId, string? userId);
    }
}
