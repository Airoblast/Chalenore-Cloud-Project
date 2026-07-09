using SharedModels.DTO.Gemini;
using Microsoft.AspNetCore.Http;

namespace HeroHubRest.Interfaces.Gemini
{
    public interface IGeminiExtractor
    {

        Task<string> ExtractDataFromStream(Stream fileStream, string mimeType, string systemPrompt, string ApplicationID, string fileId, int pageNo = 0);
        Task<bool> UpdateAffordabilityReport(string ApplicationID);
        Task<bool> FinalizeBankStatementOCRAsync(string fileId, string ApplicationID);
        Task<bool> CopyDatatoReport(string ApplicationID);
        Task<bool> ReplaceImageWithPdfAsync(int fileId, int applicationId, IFormFile newFile);
        Task<bool> RotateAndOrderFileAsync(string fileId, List<PageRotation> rotations = null);
        Task<SharedModels.DTO.ServiceResponse<bool>> CreateLog(SharedModels.DTO.ApplicationProgressLogDto logEntry);
        Task MarkPageIgnoredAsync(string fileId, int pageNo, string reason);
        Task<string> ExtractDateFromUrlAsync(string url);
    }
}
