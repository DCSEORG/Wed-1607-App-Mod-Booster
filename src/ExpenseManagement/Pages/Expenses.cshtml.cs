using ExpenseManagement.Models;
using ExpenseManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ExpenseManagement.Pages;

public class ExpensesModel : PageModel
{
    private readonly ExpenseService _expenseService;
    private readonly ILogger<ExpensesModel> _logger;

    public ExpensesModel(ExpenseService expenseService, ILogger<ExpensesModel> logger)
    {
        _expenseService = expenseService;
        _logger = logger;
    }

    public List<Expense> Expenses { get; set; } = new();
    public List<Status> Statuses { get; set; } = new();
    public string? SelectedStatus { get; set; }
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(string? status)
    {
        SelectedStatus = status;
        Statuses = await _expenseService.GetStatusesAsync();

        if (!string.IsNullOrEmpty(status))
        {
            Expenses = await _expenseService.GetExpensesByStatusAsync(status);
        }
        else
        {
            Expenses = await _expenseService.GetAllExpensesAsync();
        }

        ErrorMessage = _expenseService.LastError;
    }
}
