using ExpenseManagement.Models;
using ExpenseManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ExpenseManagement.Pages;

public class IndexModel : PageModel
{
    private readonly ExpenseService _expenseService;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(ExpenseService expenseService, ILogger<IndexModel> logger)
    {
        _expenseService = expenseService;
        _logger = logger;
    }

    [BindProperty]
    public decimal Amount { get; set; }

    [BindProperty]
    public DateTime ExpenseDate { get; set; } = DateTime.Today;

    [BindProperty]
    public int CategoryId { get; set; }

    [BindProperty]
    public string? Description { get; set; }

    public List<Category> Categories { get; set; } = new();
    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }

    public async Task OnGetAsync()
    {
        Categories = await _expenseService.GetCategoriesAsync();
        ErrorMessage = _expenseService.LastError;
    }

    public async Task<IActionResult> OnPostAddExpenseAsync()
    {
        Categories = await _expenseService.GetCategoriesAsync();

        if (!ModelState.IsValid)
        {
            ErrorMessage = "Please fill in all required fields.";
            return Page();
        }

        try
        {
            var expense = await _expenseService.CreateExpenseAsync(
                userId: 1,
                categoryId: CategoryId,
                amount: Amount,
                expenseDate: ExpenseDate,
                description: Description
            );

            if (expense != null)
            {
                SuccessMessage = $"Expense {expense.FormattedAmount} created successfully!";
                Amount = 0;
                Description = string.Empty;
                CategoryId = 0;
                ExpenseDate = DateTime.Today;
            }
            else
            {
                ErrorMessage = "Failed to create expense.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating expense");
            ErrorMessage = $"Error creating expense: {ex.Message}";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSubmitExpenseAsync()
    {
        Categories = await _expenseService.GetCategoriesAsync();

        if (!ModelState.IsValid)
        {
            ErrorMessage = "Please fill in all required fields.";
            return Page();
        }

        try
        {
            var expense = await _expenseService.CreateExpenseAsync(
                userId: 1,
                categoryId: CategoryId,
                amount: Amount,
                expenseDate: ExpenseDate,
                description: Description,
                statusName: "Submitted"
            );

            if (expense != null)
            {
                SuccessMessage = $"Expense {expense.FormattedAmount} submitted successfully!";
                Amount = 0;
                Description = string.Empty;
                CategoryId = 0;
                ExpenseDate = DateTime.Today;
            }
            else
            {
                ErrorMessage = "Failed to submit expense.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting expense");
            ErrorMessage = $"Error submitting expense: {ex.Message}";
        }

        return Page();
    }
}
