using System.ComponentModel.DataAnnotations;

namespace web_app.Models
{
    public class NotificationRequest
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public NotificationPayload Payload { get; set; } = new();
    }
}