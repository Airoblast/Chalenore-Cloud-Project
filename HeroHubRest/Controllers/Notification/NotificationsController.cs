using HeroHubRest.Interfaces.Notifications;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;

namespace HeroHubRest.Controllers.Notification
{
    [Route("[controller]")]
    [ApiController]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("unread/{userId}")]
        public async Task<ActionResult<List<NotificationItemDto>>> GetUnread(string userId)
        {
            var result = await _notificationService.GetUnreadNotificationsAsync(userId);
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create(NotificationItemDto notification)
        {
            var result = await _notificationService.CreateNotificationAsync(notification);
            return result ? Ok() : BadRequest();
        }

        [HttpPut("read/{id}")]
        public async Task<IActionResult> MarkRead(int id)
        {
            var result = await _notificationService.MarkAsReadAsync(id);
            return result ? Ok() : NotFound();
        }

        [HttpPut("read-all/{userId}")]
        public async Task<IActionResult> MarkAllRead(string userId)
        {
            var result = await _notificationService.MarkAllAsReadAsync(userId);
            return Ok(result);
        }

        [HttpPut("read-all-Platform/{ApplicationId}/{Platform}")]
        public async Task<IActionResult> MarkAllReadPlatofrm(string ApplicationId, string Platform)
        {
            var result = await _notificationService.MarkAllAsReadApplicationAsync(ApplicationId, Platform);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _notificationService.DeleteNotificationAsync(id);
            return result ? Ok() : NotFound();
        }

        [HttpPost("test-push")]
        public async Task<IActionResult> TestPush([FromQuery] string userId, [FromQuery] string message = "Hello from Postman!")
        {
            // Usage: POST Notifications/test-push?userId=U000001&message=ItWorks
            await _notificationService.SendTestNotificationAsync(userId, message);
            return Ok(new { Status = "Sent", Target = userId, Message = message });
        }

        [HttpGet("{userId}")]
        public async Task<ActionResult<List<NotificationItemDto>>> GetNotifications(string userId)
        {
            var result = await _notificationService.GetUserNotificationsAsync(userId);
            return Ok(result);
        }
    }
}
