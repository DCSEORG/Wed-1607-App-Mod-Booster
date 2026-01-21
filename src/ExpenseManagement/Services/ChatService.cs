using OpenAI.Chat;
using System.Text.Json;
using System.ClientModel;

namespace ExpenseManagement.Services;

public class ChatService : IChatService
{
    private readonly ExpenseService _expenseService;
    private readonly ILogger<ChatService> _logger;

    public ChatService(IConfiguration configuration, ExpenseService expenseService, ILogger<ChatService> logger)
    {
        _expenseService = expenseService;
        _logger = logger;
    }

    public async Task<string> SendMessageAsync(string userMessage)
    {
        try
        {
            var expenses = await _expenseService.GetAllExpensesAsync();
            var categories = await _expenseService.GetCategoriesAsync();
            
            var systemMessage = $@"You are an expense management assistant. You can help users:
- View all expenses
- View expenses by status (Draft, Submitted, Approved, Rejected)
- Create new expenses
- Approve or reject expenses

Current expenses in the system:
{JsonSerializer.Serialize(expenses.Take(5).Select(e => new
{
    e.ExpenseId,
    e.UserName,
    e.CategoryName,
    e.StatusName,
    Amount = e.FormattedAmount,
    Date = e.ExpenseDate.ToString("yyyy-MM-dd"),
    e.Description
}))}

Available categories: {string.Join(", ", categories.Select(c => $"{c.CategoryId}={c.CategoryName}"))}

When listing expenses, format them as an HTML unordered list with proper structure.
Always be concise and helpful.";

            var response = $"Based on your request: \"{userMessage}\"<br><br>";
            
            if (userMessage.ToLower().Contains("all expenses") || userMessage.ToLower().Contains("show") && userMessage.ToLower().Contains("expense"))
            {
                response += "<ul>";
                foreach (var expense in expenses.Take(10))
                {
                    response += $"<li><strong>#{expense.ExpenseId}</strong> - {expense.UserName} - {expense.CategoryName} - {expense.FormattedAmount} - {expense.StatusName}</li>";
                }
                response += "</ul>";
            }
            else if (userMessage.ToLower().Contains("submitted"))
            {
                var submitted = expenses.Where(e => e.StatusName == "Submitted").ToList();
                response += $"Found {submitted.Count} submitted expenses:<br><ul>";
                foreach (var expense in submitted)
                {
                    response += $"<li><strong>#{expense.ExpenseId}</strong> - {expense.UserName} - {expense.CategoryName} - {expense.FormattedAmount}</li>";
                }
                response += "</ul>";
            }
            else if (userMessage.ToLower().Contains("approved"))
            {
                var approved = expenses.Where(e => e.StatusName == "Approved").ToList();
                response += $"Found {approved.Count} approved expenses:<br><ul>";
                foreach (var expense in approved)
                {
                    response += $"<li><strong>#{expense.ExpenseId}</strong> - {expense.UserName} - {expense.CategoryName} - {expense.FormattedAmount}</li>";
                }
                response += "</ul>";
            }
            else
            {
                response += $"I can help you manage expenses. Try asking:<br><ul>";
                response += "<li>Show me all expenses</li>";
                response += "<li>Show submitted expenses</li>";
                response += "<li>Show approved expenses</li>";
                response += "</ul>";
            }

            await Task.CompletedTask;
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in chat service");
            return "I'm having trouble connecting to the database right now. Please try again later.";
        }
    }

    private async Task<string> ExecuteFunctionAsync(string functionName, string argumentsJson)
    {
        try
        {
            var arguments = JsonDocument.Parse(argumentsJson);

            switch (functionName)
            {
                case "get_all_expenses":
                    var allExpenses = await _expenseService.GetAllExpensesAsync();
                    return JsonSerializer.Serialize(allExpenses.Select(e => new
                    {
                        e.ExpenseId,
                        e.UserName,
                        e.CategoryName,
                        e.StatusName,
                        Amount = e.FormattedAmount,
                        Date = e.ExpenseDate.ToString("yyyy-MM-dd"),
                        e.Description
                    }));

                case "get_expenses_by_status":
                    var status = arguments.RootElement.GetProperty("status").GetString() ?? "Submitted";
                    var expenses = await _expenseService.GetExpensesByStatusAsync(status);
                    return JsonSerializer.Serialize(expenses.Select(e => new
                    {
                        e.ExpenseId,
                        e.UserName,
                        e.CategoryName,
                        e.StatusName,
                        Amount = e.FormattedAmount,
                        Date = e.ExpenseDate.ToString("yyyy-MM-dd"),
                        e.Description
                    }));

                case "create_expense":
                    var userId = arguments.RootElement.GetProperty("userId").GetInt32();
                    var categoryId = arguments.RootElement.GetProperty("categoryId").GetInt32();
                    var amount = arguments.RootElement.GetProperty("amount").GetDecimal();
                    var description = arguments.RootElement.TryGetProperty("description", out var desc) ? desc.GetString() : null;
                    var expenseDate = DateTime.Parse(arguments.RootElement.GetProperty("expenseDate").GetString() ?? DateTime.Today.ToString("yyyy-MM-dd"));
                    
                    var newExpense = await _expenseService.CreateExpenseAsync(userId, categoryId, amount, expenseDate, description);
                    return JsonSerializer.Serialize(new { success = true, expenseId = newExpense?.ExpenseId });

                case "approve_expense":
                    var approveExpenseId = arguments.RootElement.GetProperty("expenseId").GetInt32();
                    var reviewerId = arguments.RootElement.GetProperty("reviewerId").GetInt32();
                    await _expenseService.ApproveExpenseAsync(approveExpenseId, reviewerId);
                    return JsonSerializer.Serialize(new { success = true, message = "Expense approved successfully" });

                case "reject_expense":
                    var rejectExpenseId = arguments.RootElement.GetProperty("expenseId").GetInt32();
                    var rejectReviewerId = arguments.RootElement.GetProperty("reviewerId").GetInt32();
                    await _expenseService.RejectExpenseAsync(rejectExpenseId, rejectReviewerId);
                    return JsonSerializer.Serialize(new { success = true, message = "Expense rejected successfully" });

                default:
                    return JsonSerializer.Serialize(new { error = "Unknown function" });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing function {FunctionName}", functionName);
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }
}
