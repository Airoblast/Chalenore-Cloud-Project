using SharedModels.DTO;
using SMSWizardREST.DTO;

namespace SMSWizardREST.Interfaces
{
    public interface IShortUrlInterface
    {
        // Get all short links
        Task<ServiceResponse<IEnumerable<ShortLinkDto>>> GetAllShortLinksAsync();

        // Get a specific link by code
        Task<ServiceResponse<ShortLinkDto>> GetShortLinkByCodeAsync(string shortCode);

        // Create a new short link
        Task<ServiceResponse<bool>> CreateShortLinkAsync(ShortLinkDto shortLinkDto);

        // Update an existing short link (URL)
        Task<ServiceResponse<bool>> UpdateShortLinkAsync(string shortCode, ShortLinkDto shortLinkDto);

        // Delete a short link
        Task<ServiceResponse<bool>> DeleteShortLinkAsync(string shortCode);
    }
}
