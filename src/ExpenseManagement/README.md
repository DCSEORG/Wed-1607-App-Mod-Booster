# Expense Management System

A modern ASP.NET Core 8.0 Razor Pages application for managing employee expenses with Azure SQL Database and Azure OpenAI integration.

## Features

- **Add Expenses**: Create new expenses with amount, date, category, and description
- **View Expenses**: Browse all expenses with filtering by status
- **Approve/Reject**: Manager workflow to approve or reject submitted expenses
- **AI Assistant**: Chat with Azure OpenAI to manage expenses using natural language
- **REST API**: Complete API with Swagger documentation
- **Error Handling**: Graceful degradation with dummy data when database is unavailable

## Architecture

### Database
- **Azure SQL Database** with Managed Identity authentication
- All data access through stored procedures (no direct SQL in app code)
- Schema includes: Users, Roles, ExpenseCategories, ExpenseStatus, Expenses

### Backend
- **ASP.NET Core 8.0** with Razor Pages
- **ExpenseService**: Data access layer using stored procedures
- **ChatService**: Azure OpenAI integration with function calling
- **REST API Controllers**: Full CRUD operations with Swagger docs

### Frontend
- **Razor Pages**: Server-side rendering
- **Modern CSS**: Clean, responsive design inspired by modern UI trends
- **JavaScript**: Chat interface with HTML escaping for security

## Project Structure

```
ExpenseManagement/
├── Controllers/
│   ├── ExpensesApiController.cs    # REST API for expenses
│   └── ChatApiController.cs        # Chat API endpoint
├── Models/
│   ├── Expense.cs                  # Expense entity
│   ├── Category.cs                 # Category entity
│   ├── Status.cs                   # Status entity
│   └── User.cs                     # User entity
├── Services/
│   ├── ExpenseService.cs           # Data access using stored procedures
│   ├── IChatService.cs             # Chat service interface
│   └── ChatService.cs              # Azure OpenAI integration
├── Pages/
│   ├── Index.cshtml                # Dashboard/Add Expense
│   ├── Expenses.cshtml             # List all expenses
│   ├── Approve.cshtml              # Approve pending expenses
│   ├── Chat.cshtml                 # AI Assistant chat
│   └── Shared/_Layout.cshtml       # Layout with error banner
├── wwwroot/
│   ├── css/site.css                # Modern styling
│   └── js/chat.js                  # Chat functionality
├── Program.cs                       # Application startup
└── appsettings.json                # Configuration
```

## Configuration

### appsettings.json

Update the following settings:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=tcp:YOUR_SERVER.database.windows.net,1433;Initial Catalog=ExpenseDB;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;Authentication=Active Directory Default;"
  },
  "AzureOpenAI": {
    "Endpoint": "https://YOUR_OPENAI_RESOURCE.openai.azure.com/",
    "DeploymentName": "gpt-4",
    "ApiVersion": "2024-02-15-preview"
  }
}
```

### Azure SQL Database

1. Create Azure SQL Database
2. Run `Database-Schema/database_schema.sql` to create tables
3. Run `stored-procedures.sql` to create stored procedures
4. Enable Managed Identity for your app service
5. Grant database access to the managed identity

### Azure OpenAI

1. Create Azure OpenAI resource
2. Deploy GPT-4 model
3. Update endpoint and deployment name in appsettings.json
4. Ensure managed identity has access to OpenAI resource

## Running the Application

### Development

```bash
cd src/ExpenseManagement
dotnet restore
dotnet run
```

Navigate to:
- Application: https://localhost:5001
- Swagger API: https://localhost:5001/swagger

### Production

Deploy to Azure App Service with:
- Managed Identity enabled
- Connection string configured
- Azure OpenAI endpoint configured

## API Endpoints

### Expenses
- `GET /api/ExpensesApi` - Get all expenses
- `GET /api/ExpensesApi/{id}` - Get expense by ID
- `GET /api/ExpensesApi/status/{statusName}` - Get expenses by status
- `POST /api/ExpensesApi` - Create new expense
- `PUT /api/ExpensesApi/{id}` - Update expense
- `POST /api/ExpensesApi/{id}/submit` - Submit expense for approval
- `POST /api/ExpensesApi/{id}/approve` - Approve expense
- `POST /api/ExpensesApi/{id}/reject` - Reject expense

### Categories & Statuses
- `GET /api/categories` - Get all categories
- `GET /api/statuses` - Get all statuses

### Chat
- `POST /api/ChatApi` - Send chat message to AI

## Stored Procedures

All database operations use stored procedures:

- `GetAllExpenses` - Retrieve all expenses
- `GetExpenseById` - Get single expense
- `GetExpensesByStatus` - Filter by status
- `GetExpensesByUserId` - Filter by user
- `CreateExpense` - Create new expense
- `UpdateExpense` - Update existing expense
- `SubmitExpense` - Submit for approval
- `ApproveExpense` - Approve expense
- `RejectExpense` - Reject expense
- `GetExpenseCategories` - Get categories
- `GetExpenseStatuses` - Get statuses
- `GetUsers` - Get users
- `GetUserById` - Get single user

## Error Handling

The application gracefully handles database connection failures:

1. **Connection Error Detection**: ExpenseService tracks connection status
2. **Dummy Data Fallback**: Returns sample data when database unavailable
3. **User Notification**: Error banner shows detailed error message
4. **Logging**: All errors logged for debugging

## Security

- **SQL Injection Prevention**: All queries use stored procedures with parameters
- **HTML Escaping**: Chat interface escapes user input
- **Managed Identity**: No credentials stored in code
- **HTTPS**: Enforced in production

## Technologies

- ASP.NET Core 8.0
- Azure SQL Database
- Azure OpenAI (GPT-4)
- Microsoft.Data.SqlClient
- Azure.Identity
- Azure.AI.OpenAI
- Swashbuckle (Swagger)

## License

Copyright © 2024 Expense Management System
