using System.ComponentModel.DataAnnotations;

namespace web_app.Models
{
    public class NotificationPayload
    {
        [Required]
        public string Location { get; set; } = string.Empty;

        [Required]
        public string Language { get; set; } = string.Empty;

        [Required]
        public string PnsHandle { get; set; } = string.Empty;
    }
}