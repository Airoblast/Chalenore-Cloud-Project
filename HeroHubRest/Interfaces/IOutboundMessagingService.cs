using System.Threading.Tasks;
using SharedModels.DTO;
using HeroHubRest.Models.Notifications;

namespace HeroHubRest.Interfaces
{
    public interface IOutboundMessagingService
    {
        /// <summary>
        /// Sends a generic notification via Email, WhatsApp, or SMS based on the provided template setup.
        /// </summary>
        /// <param name="request">The notification request parameters.</param>
        /// <returns>A service response indicating success or failure.</returns>
        Task<SharedModels.DTO.ServiceResponse<string>> SendNotificationAsync(SendNotificationRequest request);
    }
}
