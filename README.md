# Template Backend Notification Service

A .NET 9.0 web application template for quickly prototyping weather notification services. This template integrates with external message generation APIs, Azure Table Storage for user management, and Firebase Cloud Messaging (FCM) for push notifications.

## 🚀 Features

- **Weather Notifications**: Get personalized weather messages and summaries
- **Push Notifications**: Send notifications to Android devices via Firebase Cloud Messaging
- **User Management**: Store and manage user notification preferences in Azure Table Storage
- **Message Generation**: Integration with external message generation services
- **RESTful API**: Clean API endpoints for notification management

## 📋 Prerequisites

- .NET 9.0 SDK
- Azure Storage Account (for Table Storage)
- Firebase project with FCM enabled
- External message generation service endpoint

## 🛠️ Setup Instructions

### 1. Clone and Install Dependencies

```bash
git clone <repository-url>
cd template-backend-notification-service
dotnet restore
```

### 2. Configure Message Generation Service

Update the base URL in [`Services/MessageService.cs`](Services/MessageService.cs:13):

```csharp
private const string BaseUrl = "https://your-message-service-endpoint.com";
```

### 3. Azure Storage Configuration

Set up Azure Table Storage connection:

**Option A: Environment Variable**
```bash
set AZURE_STORAGE_CONNECTION_STRING="DefaultEndpointsProtocol=https;AccountName=youraccountname;AccountKey=youraccountkey;EndpointSuffix=core.windows.net"
```

**Option B: Update [`appsettings.json`](appsettings.json)**
```json
{
  "AzureStorage": {
    "ConnectionString": "DefaultEndpointsProtocol=https;AccountName=youraccountname;AccountKey=youraccountkey;EndpointSuffix=core.windows.net"
  }
}
```

### 4. Firebase Configuration

**Option A: Service Account File (Recommended)**
- Place your `google-service.json` file in the project root
- The application will automatically detect and use it

**Option B: Environment Variable**
```bash
set GOOGLE_APPLICATION_CREDENTIALS={"type":"service_account","project_id":"your-project",...}
```

### 5. Run the Application

```bash
dotnet run
```

The application will start on `https://localhost:5001` (HTTPS) and `http://localhost:5000` (HTTP).

## 📖 API Endpoints

### User Registration
```http
POST /api/user/registerNotification
Content-Type: application/json

{
  "userId": "user123",
  "payload": {
    "location": "Singapore",
    "language": "en",
    "pnsHandle": "FCM_TOKEN_HERE"
  }
}
```

### Send Weather Notification
```http
POST /api/user/sendNotification?user=user123
```

### Get All Registered Users
```http
GET /api/user/getAllUsers
```

### Get Long Weather Summary
```http
GET /api/user/getLongSummary?user=user123&location=Singapore
```

## 🏗️ Project Structure

```
├── Controllers/
│   ├── HomeController.cs          # Default MVC controller
│   └── UserController.cs          # User and notification management
├── Models/
│   ├── NotificationEntity.cs      # Azure Table entity
│   ├── NotificationPayload.cs     # Notification payload model
│   ├── NotificationRequest.cs     # Registration request model
│   └── WeatherMessageResponse.cs  # Message service response model
├── Services/
│   ├── IMessageService.cs         # Message service interface
│   └── MessageService.cs          # Message service implementation
├── Views/                         # MVC views (default template)
├── wwwroot/                       # Static files
├── Program.cs                     # Application entry point
├── appsettings.json              # Configuration
└── web_app.csproj               # Project file
```

## 🔧 Key Components

### MessageService
- **Short Weather Messages**: Quick notification text (`longSummary=0`)
- **Long Weather Summaries**: Detailed weather information (`longSummary=1`) 
- **Caching Support**: Uses `useCache` parameter for performance optimization

### UserController
- **User Registration**: Store user preferences and FCM tokens
- **Notification Sending**: Retrieve weather data and send push notifications
- **User Management**: List all registered users

### Azure Table Storage
- **Table**: `NotificationTable`
- **Partition Key**: User ID
- **Row Key**: `"pns"` (Push Notification Service)
- **Data**: User preferences and FCM tokens

## 🔒 Security Notes

- FCM tokens are masked in API responses for security
- Service account credentials should be kept secure
- Azure Storage connection strings contain sensitive data

## 🚀 Deployment

### Azure App Service
1. Create an Azure App Service
2. Set environment variables for Azure Storage and Firebase credentials
3. Deploy using Visual Studio or Azure CLI

### Docker
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY . .
EXPOSE 80
ENTRYPOINT ["dotnet", "web_app.dll"]
```

## 🧪 Testing

The project includes debugging support with `Debugger.Launch()` in the notification endpoint for development testing.

## 📦 Dependencies

- **Azure.Data.Tables**: Azure Table Storage client
- **Microsoft.Extensions.Azure**: Azure extensions
- **FirebaseAdmin**: Firebase Admin SDK for FCM

## 🤝 Contributing

This is a template project for rapid prototyping. Feel free to:
- Modify message service endpoints
- Add new notification types
- Extend user management features
- Customize notification payloads

## 📄 License

This template is provided as-is for prototyping purposes.

---

**⚠️ Important**: Remember to replace placeholder values (URLs, credentials) with actual values before deployment.