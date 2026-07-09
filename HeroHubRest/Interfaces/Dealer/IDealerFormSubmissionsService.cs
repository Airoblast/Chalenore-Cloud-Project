using System.Collections.Generic;
using System.Threading.Tasks;
using SharedModels.DTO;
using SharedModels.DTO.Dealers;

namespace HeroHubRest.Interfaces.Dealer
{
    public interface IDealerFormSubmissionsService
    {
        Task<ServiceResponse<DealerFormSubmissionsResponseDto>> GetSubmissionsAsync(string? search = null, int? page = null, int? perPage = null);
        Task<ServiceResponse<DealerFormSubmissionDto>> GetSubmissionByIdAsync(int id);
        Task<ServiceResponse<bool>> AppendCommentAsync(AppendCommentDto request);
    }
}
