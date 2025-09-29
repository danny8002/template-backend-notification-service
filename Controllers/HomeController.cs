using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using web_app.Models;
using Azure.Data.Tables;

namespace web_app.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly TableServiceClient _tableServiceClient;
        private const string TableName = "NotificationTable";

        public HomeController(ILogger<HomeController> logger, TableServiceClient tableServiceClient)
        {
            _logger = logger;
            _tableServiceClient = tableServiceClient;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public async Task<IActionResult> Users()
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

                return View(sortedEntities);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving users for display");
                return View(new List<NotificationEntity>());
            }
        }

        public IActionResult Client(string user, string location)
        {
            ViewBag.User = user ?? "";
            ViewBag.Location = location ?? "";
            
            _logger.LogInformation("Client page accessed with user: {User}, location: {Location}", user, location);
            
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
