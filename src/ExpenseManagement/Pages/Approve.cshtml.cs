using ExpenseManagement.Models;
using ExpenseManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ExpenseManagement.Pages;

public class ApproveModel : PageModel
{
    private readonly ExpenseService _expenseService;
    private readonly ILogger<ApproveModel> _logger;

    public ApproveModel(ExpenseService expenseService, ILogger<ApproveModel> logger)
    {
        _expenseService = expenseService;
        _logger = logger;
    }

    public List<Expense> PendingExpenses { get; set; } = new();
    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }

    public async Task OnGetAsync()
    {
        PendingExpenses = await _expenseService.GetExpensesByStatusAsync("Submitted");
        ErrorMessage = _expenseService.LastError;
    }

    public async Task<IActionResult> OnPostApproveAsync(int expenseId)
    {
        try
        {
            var expense = await _expenseService.ApproveExpenseAsync(expenseId, reviewedBy: 2);
            if (expense != null)
            {
                SuccessMessage = $"Expense #{expenseId} approved successfully!";
            }
            else
            {
                ErrorMessage = "Failed to approve expense.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving expense {ExpenseId}", expenseId);
            ErrorMessage = $"Error approving expense: {ex.Message}";
        }

        PendingExpenses = await _expenseService.GetExpensesByStatusAsync("Submitted");
        return Page();
    }

    public async Task<IActionResult> OnPostRejectAsync(int expenseId)
    {
        try
        {
            var expense = await _expenseService.RejectExpenseAsync(expenseId, reviewedBy: 2);
            if (expense != null)
            {
                SuccessMessage = $"Expense #{expenseId} rejected successfully!";
            }
            else
            {
                ErrorMessage = "Failed to reject expense.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rejecting expense {ExpenseId}", expenseId);
            ErrorMessage = $"Error rejecting expense: {ex.Message}";
        }

        PendingExpenses = await _expenseService.GetExpensesByStatusAsync("Submitted");
        return Page();
    }
}
