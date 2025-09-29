using Azure;
using Azure.Data.Tables;
using System.Text.Json;

namespace web_app.Models
{
    public class NotificationEntity : ITableEntity
    {
        public string PartitionKey { get; set; } = string.Empty;
        public string RowKey { get; set; } = string.Empty;
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }
        
        public string UserId { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public NotificationEntity()
        {
        }

        public NotificationEntity(string userId, object payload)
        {
            PartitionKey = userId;
            RowKey = "pns";
            UserId = userId;
            PayloadJson = JsonSerializer.Serialize(payload);
            CreatedAt = DateTime.UtcNow;
        }
    }
}