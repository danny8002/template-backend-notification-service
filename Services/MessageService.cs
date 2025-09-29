using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using web_app.Models;

namespace web_app.Services
{
    public class MessageService : IMessageService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<MessageService> _logger;
        private const string BaseUrl = "https://xxxx";

        public MessageService(HttpClient httpClient, ILogger<MessageService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<WeatherMessageResponse> GetWeatherMessageAsync(string user, string location)
        {
            try
            {
                // Call Short Text API (longSummary=0) to get notification message
                var shortTextUrl = $"{BaseUrl}?serviceName=personalWeatherSummary&user={user}&location={location}&longSummary=0&useCache=0";
                
                _logger.LogInformation("Calling Short Text API: {Url}", shortTextUrl);
                
                var response = await _httpClient.GetAsync(shortTextUrl);
                response.EnsureSuccessStatusCode();
                
                var rawContent = await response.Content.ReadAsStringAsync();
                
                // Remove "data:" prefix if present
                var jsonContent = rawContent.StartsWith("data:") ? rawContent.Substring(5).Trim() : rawContent;
                
                var weatherMessageResponse = JsonSerializer.Deserialize<WeatherMessageResponse>(jsonContent);
                
                if (weatherMessageResponse == null)
                {
                    throw new InvalidOperationException("Failed to deserialize weather message response");
                }
                
                _logger.LogInformation("Successfully retrieved weather message for user {User} at location {Location}", user, location);
                
                return weatherMessageResponse;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error while calling Short Text API for user {User} at location {Location}", user, location);
                throw new InvalidOperationException($"Failed to retrieve weather message: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while calling Short Text API for user {User} at location {Location}", user, location);
                throw;
            }
        }

        public async Task TriggerLongWeatherSummaryAsync(string user, string location)
        {
            try
            {
                // Call Long Text API (longSummary=1) to trigger it (we don't use the response)
                var longTextUrl = $"{BaseUrl}?serviceName=personalWeatherSummary&user={user}&location={location}&longSummary=1&useCache=0";
                
                _logger.LogInformation("Calling Long Text API: {Url}", longTextUrl);
                
                var response = await _httpClient.GetAsync(longTextUrl);
                response.EnsureSuccessStatusCode();
                
                _logger.LogInformation("Successfully triggered Long Text API for user {User} at location {Location}", user, location);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error while calling Long Text API for user {User} at location {Location}", user, location);
                throw new InvalidOperationException($"Failed to trigger long weather summary: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while calling Long Text API for user {User} at location {Location}", user, location);
                throw;
            }
        }

        public async Task<WeatherMessageResponse> GetLongWeatherSummaryAsync(string user, string location)
        {
            try
            {
                // Call Long Text API (longSummary=1) with useCache=1 to get long summary text
                var longTextUrl = $"{BaseUrl}?serviceName=personalWeatherSummary&user={user}&location={location}&longSummary=1&useCache=1";
                
                _logger.LogInformation("Calling Long Summary API: {Url}", longTextUrl);
                
                var response = await _httpClient.GetAsync(longTextUrl);
                response.EnsureSuccessStatusCode();
                
                var rawContent = await response.Content.ReadAsStringAsync();

                // Remove "data:" prefix if present
                var jsonContent = rawContent.StartsWith("data:") ? rawContent.Substring(5).Trim() : rawContent;
                
                var weatherMessageResponse = JsonSerializer.Deserialize<WeatherMessageResponse>(jsonContent);
                
                if (weatherMessageResponse == null)
                {
                    throw new InvalidOperationException("Failed to deserialize weather message response");
                }
                
                _logger.LogInformation("Successfully retrieved long weather summary for user {User} at location {Location}", user, location);
                
                return weatherMessageResponse;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error while calling Long Summary API for user {User} at location {Location}", user, location);
                throw new InvalidOperationException($"Failed to retrieve long weather summary: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while calling Long Summary API for user {User} at location {Location}", user, location);
                throw;
            }
        }
    }
}