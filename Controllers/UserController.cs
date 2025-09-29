using Azure.Data.Tables;
using Microsoft.AspNetCore.Mvc;
using web_app.Models;
using web_app.Services;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using System.Text.Json;
using System.Diagnostics;

namespace web_app.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly TableServiceClient _tableServiceClient;
        private readonly ILogger<UserController> _logger;
        private readonly IMessageService _messageService;
        private const string TableName = "NotificationTable";

        public UserController(TableServiceClient tableServiceClient, ILogger<UserController> logger, IMessageService messageService)
        {
            _tableServiceClient = tableServiceClient;
            _logger = logger;
            _messageService = messageService;
        }

        [HttpPost("registerNotification")]
        public async Task<IActionResult> RegisterNotification([FromBody] NotificationRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                // Get or create table
                var tableClient = _tableServiceClient.GetTableClient(TableName);
                await tableClient.CreateIfNotExistsAsync();

                // Create entity with userId as PartitionKey and "pns" as RowKey
                var entity = new NotificationEntity(request.UserId, request.Payload);

                // Upsert the entity (insert or update if exists)
                await tableClient.UpsertEntityAsync(entity);

                _logger.LogInformation("Notification registered for user {UserId}", request.UserId);

                return Ok(new { Message = "Notification registered successfully", UserId = request.UserId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering notification for user {UserId}", request.UserId);
                return StatusCode(500, new { Message = "An error occurred while registering the notification" });
            }
        }

        [HttpGet("getAllUsers")]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                var tableClient = _tableServiceClient.GetTableClient(TableName);
                await tableClient.CreateIfNotExistsAsync();

                var entities = new List<NotificationEntity>();
                
                await foreach (var entity in tableClient.QueryAsync<NotificationEntity>())
                {
                    entities.Add(entity);
                }

                var sortedEntities = entities
                    .OrderByDescending(e => e.CreatedAt)
                    .ToList();

                return Ok(sortedEntities);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving users");
                return StatusCode(500, new { Message = "An error occurred while retrieving users" });
            }
        }

        [HttpPost("sendNotification")]
        public async Task<IActionResult> SendNotification([FromQuery] string user)
        {
            Debugger.Launch();

            if (string.IsNullOrEmpty(user))
            {
                return BadRequest(new { Message = "User parameter is required" });
            }

            try
            {
                _logger.LogInformation("Send notification request for user {UserId}", user);
                
                // Step 1: Read user data from table to get PnsHandle token
                var tableClient = _tableServiceClient.GetTableClient(TableName);
                await tableClient.CreateIfNotExistsAsync();

                var userEntity = await tableClient.GetEntityIfExistsAsync<NotificationEntity>(user, "pns");
                if (!userEntity.HasValue)
                {
                    return NotFound(new { Message = $"User {user} not found" });
                }

                var entity = userEntity.Value;
                
                // Parse the payload JSON to extract PnsHandle
                string pnsHandle;
                string location;
                try
                {
                    var payloadJson = JsonSerializer.Deserialize<JsonElement>(entity.PayloadJson);
                    if (!payloadJson.TryGetProperty("PnsHandle", out var pnsHandleElement))
                    {
                        return BadRequest(new { Message = "PnsHandle not found in user payload" });
                    }
                    pnsHandle = pnsHandleElement.GetString() ?? string.Empty;

                    if (string.IsNullOrEmpty(pnsHandle))
                    {
                        return BadRequest(new { Message = "PnsHandle is empty" });
                    }

                    if (!payloadJson.TryGetProperty("Location", out var locationElement))
                    {
                        return BadRequest(new { Message = "Location not found in user payload" });
                    }
                    location = locationElement.GetString() ?? string.Empty;

                    if (string.IsNullOrEmpty(location))
                    {
                        return BadRequest(new { Message = "Location is empty" });
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Error parsing payload JSON for user {UserId}", user);
                    return BadRequest(new { Message = "Invalid payload JSON format" });
                }

                // Step 2: Get weather message from MessageService
                string weatherMessage;
                try
                {
                    var weatherResponse = await _messageService.GetWeatherMessageAsync(user, location);
                    weatherMessage = weatherResponse.Text;
                    
                    // Trigger long weather summary (fire and forget)
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await _messageService.TriggerLongWeatherSummaryAsync(user, location);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error triggering long weather summary for user {UserId} at location {Location}", user, location);
                        }
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error getting weather message for user {UserId} at location {Location}", user, location);
                    return StatusCode(500, new { Message = "Failed to retrieve weather message: " + ex.Message });
                }

                // Step 3: Build weather notification message
                var message = new Message()
                {
                    Token = pnsHandle,
                    Notification = new Notification()
                    {
                        Title = "Weather Update",
                        Body = weatherMessage,
                    },
                    Data = new Dictionary<string, string>()
                    {
                        { "userId", user },
                        { "location", location },
                        { "timestamp", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") },
                        { "messageType", "weather_update" }
                    },
                    Android = new AndroidConfig()
                    {
                        Priority = Priority.High,
                        Notification = new AndroidNotification()
                        {
                            Icon = "ic_notification",
                            Color = "#007bff",
                            Sound = "default"
                        }
                    }
                };

                // Step 4: Send message to Android device through FCM
                await InitializeFirebaseIfNeeded();
                
                string response = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                
                _logger.LogInformation("Successfully sent FCM message to user {UserId}. Response: {Response}", user, response);
                
                return Ok(new {
                    Message = "Weather notification sent successfully",
                    UserId = user,
                    Location = location,
                    WeatherMessage = weatherMessage,
                    MessageId = response,
                    PnsHandle = pnsHandle.Substring(0, 10) + "..." // Masked for security
                });
            }
            catch (FirebaseMessagingException ex)
            {
                _logger.LogError(ex, "FCM error sending notification to user {UserId}: {ErrorCode}", user, ex.ErrorCode);
                return StatusCode(500, new { Message = $"FCM error: {ex}" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to user {UserId}", user);
                return StatusCode(500, new { Message = "Exception: " + ex });
            }
        }

        [HttpGet("getLongSummary")]
        public async Task<IActionResult> GetLongSummary([FromQuery] string user, [FromQuery] string location)
        {
            if (string.IsNullOrEmpty(user))
            {
                return BadRequest(new { Message = "User parameter is required" });
            }

            if (string.IsNullOrEmpty(location))
            {
                return BadRequest(new { Message = "Location parameter is required" });
            }

            try
            {
                _logger.LogInformation("Get long summary request for user {UserId} at location {Location}", user, location);

                // Get long weather summary from MessageService
                var longSummary = await _messageService.GetLongWeatherSummaryAsync(user, location);

                _logger.LogInformation("Successfully retrieved long weather summary for user {UserId} at location {Location}", user, location);

                return Ok(longSummary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting long weather summary for user {UserId} at location {Location}", user, location);
                return StatusCode(500, new { Message = "Failed to retrieve long weather summary: " + ex.Message });
            }
        }

        private Task InitializeFirebaseIfNeeded()
        {
            if (FirebaseApp.DefaultInstance == null)
            {
                // Initialize Firebase Admin SDK
                try
                {
                    GoogleCredential credential;
                    
                    // Check if google-service.json file exists first
                    var serviceAccountPath = Path.Combine(Directory.GetCurrentDirectory(), "google-service.json");
                    if (System.IO.File.Exists(serviceAccountPath))
                    {
                        _logger.LogInformation("Loading Firebase credentials from google-service.json file");
                        credential = GoogleCredential.FromFile(serviceAccountPath);
                    }
                    else
                    {
                        // Fallback to environment variable
                        var credentialsJson = Environment.GetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS");
                        if (!string.IsNullOrEmpty(credentialsJson))
                        {
                            _logger.LogInformation("Loading Firebase credentials from environment variable");
                            credential = GoogleCredential.FromJson(credentialsJson);
                        }
                        else
                        {
                            throw new InvalidOperationException("Firebase credentials not found. Please provide either 'google-service.json' file or set GOOGLE_APPLICATION_CREDENTIALS environment variable.");
                        }
                    }

                    FirebaseApp.Create(new AppOptions()
                    {
                        Credential = credential
                    });
                    
                    _logger.LogInformation("Firebase Admin SDK initialized successfully");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to initialize Firebase Admin SDK. Make sure to set up proper credentials.");
                    throw new InvalidOperationException("Firebase Admin SDK is not properly configured. Please set up service account credentials.", ex);
                }
            }
            return Task.CompletedTask;
        }
    }
}