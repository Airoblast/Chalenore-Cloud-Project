using SharedModels.DTO.GoodsCategories;
using SharedModels.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubRest.Interfaces
{
    public interface IGoodsCategoryInterface
    {
        Task<ServiceResponse<List<GoodsCategoryDto>>> GetGoodsCategoriesAsync();
        Task<ServiceResponse<GoodsCategoryDto>> GetGoodsCategoryByIdAsync(int categoryId);
        Task<ServiceResponse<GoodsCategoryDto>> CreateGoodsCategoryAsync(CreateGoodsCategoryDto dto);
        Task<ServiceResponse<GoodsCategoryDto>> UpdateGoodsCategoryAsync(int categoryId, CreateGoodsCategoryDto dto);
        Task<ServiceResponse<bool>> DeleteGoodsCategoryAsync(int categoryId);
        Task<ServiceResponse<List<InterestRateProfileDto>>> GetInterestRateProfilesAsync();
        Task<ServiceResponse<InterestRateProfileDto>> CreateInterestRateProfileAsync(InterestRateProfileDto dto);
        Task<ServiceResponse<InterestRateProfileDto>> UpdateInterestRateProfileAsync(int profileId, InterestRateProfileDto dto);
        Task<ServiceResponse<List<ApplicationSourceDto>>> GetApplicationSourcesAsync();
        Task<ServiceResponse<GoodsCategoryDto>> ResolveGoodsCategoryAsync(string dealerCode, string branchId, string partnerOrgId, string userId, string applicationSource);
        Task<ServiceResponse<List<GoodsCategoryPerformanceReportDto>>> GetGoodsCategoryPerformanceReportAsync(DateTime? startDate, DateTime? endDate);
        Task<byte[]> ExportPerformanceReportExcelAsync(DateTime? startDate, DateTime? endDate);
    }
}
