using System.Threading.Tasks;
using System.Text.Json.Nodes;
using SharedModels.DTO;

namespace HeroHubRest.Interfaces
{
    /// <summary>
    /// Service interface for processing and saving Wix Form Webhook submissions.
    /// </summary>
    public interface IWixFormWebhookService
    {
        /// <summary>
        /// Saves the raw JSON payload and parsed metadata of a Wix Form submission to the database.
        /// </summary>
        /// <param name="payload">The raw JSON payload from the webhook.</param>
        /// <returns>A ServiceResponse containing the success status.</returns>
        Task<ServiceResponse<bool>> SaveWixFormSubmissionAsync(JsonNode payload, string formType);

        /// <summary>
        /// Reprocesses any unprocessed Wix form submissions in the database.
        /// </summary>
        Task ProcessUnprocessedWixSubmissionsAsync();
    }
}
