using System.Threading.Tasks;
using web_app.Models;

namespace web_app.Services
{
    public interface IMessageService
    {
        Task<WeatherMessageResponse> GetWeatherMessageAsync(string user, string location);
        Task TriggerLongWeatherSummaryAsync(string user, string location);
        Task<WeatherMessageResponse> GetLongWeatherSummaryAsync(string user, string location);
    }
}