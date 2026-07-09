using SMSWizardREST.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMSWizardREST.Interfaces.Gemini
{
    public interface IGeminiDashboardService
    {
        Task<GeminiDashboardData> GetDashboardDataAsync();
        Task<IEnumerable<PageProgressDto>> GetPageProgressAsync(int fileId);
        Task<IEnumerable<ApplicationProcessingDto>> GetApplicationProcessingStatusAsync(string applicationId);
    }
}
