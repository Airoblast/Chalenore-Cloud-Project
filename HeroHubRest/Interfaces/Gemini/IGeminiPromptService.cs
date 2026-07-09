using SharedModels.DTO.Gemini;

namespace HeroHubRest.Interfaces.Gemini
{
    public interface IGeminiPromptService
    {
        Task<GeminiPrompt> GetPromptAsync(string promptKey);
        Task<IEnumerable<GeminiPrompt>> GetAllPromptsAsync();
        Task<bool> UpdatePromptAsync(string promptKey, UpdatePromptDto promptDto);
        Task<GeminiPrompt> CreatePromptAsync(GeminiPrompt prompt); // For the POST
    }
}
