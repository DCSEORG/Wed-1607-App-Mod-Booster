using ExpenseManagement.Models;
using ExpenseManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExpensesApiController : ControllerBase
{
    private readonly ExpenseService _expenseService;
    private readonly ILogger<ExpensesApiController> _logger;

    public ExpensesApiController(ExpenseService expenseService, ILogger<ExpensesApiController> logger)
    {
        _expenseService = expenseService;
        _logger = logger;
    }

    /// <summary>
    /// Get all expenses
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<Expense>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<Expense>>> GetAllExpenses()
    {
        var expenses = await _expenseService.GetAllExpensesAsync();
        return Ok(expenses);
    }

    /// <summary>
    /// Get expense by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Expense), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Expense>> GetExpense(int id)
    {
        var expense = await _expenseService.GetExpenseByIdAsync(id);
        if (expense == null)
            return NotFound();
        return Ok(expense);
    }

    /// <summary>
    /// Get expenses by status
    /// </summary>
    [HttpGet("status/{statusName}")]
    [ProducesResponseType(typeof(List<Expense>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<Expense>>> GetExpensesByStatus(string statusName)
    {
        var expenses = await _expenseService.GetExpensesByStatusAsync(statusName);
        return Ok(expenses);
    }

    /// <summary>
    /// Create a new expense
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Expense), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Expense>> CreateExpense([FromBody] CreateExpenseRequest request)
    {
        try
        {
            var expense = await _expenseService.CreateExpenseAsync(
                request.UserId,
                request.CategoryId,
                request.Amount,
                request.ExpenseDate,
                request.Description,
                request.StatusName ?? "Draft"
            );

            if (expense == null)
                return BadRequest("Failed to create expense");

            return CreatedAtAction(nameof(GetExpense), new { id = expense.ExpenseId }, expense);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating expense");
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Update an expense
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(Expense), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Expense>> UpdateExpense(int id, [FromBody] UpdateExpenseRequest request)
    {
        try
        {
            var expense = await _expenseService.UpdateExpenseAsync(
                id,
                request.CategoryId,
                request.Amount,
                request.ExpenseDate,
                request.Description
            );

            if (expense == null)
                return NotFound();

            return Ok(expense);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating expense {ExpenseId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Submit an expense for approval
    /// </summary>
    [HttpPost("{id}/submit")]
    [ProducesResponseType(typeof(Expense), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Expense>> SubmitExpense(int id)
    {
        try
        {
            var expense = await _expenseService.SubmitExpenseAsync(id);
            if (expense == null)
                return NotFound();
            return Ok(expense);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting expense {ExpenseId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Approve an expense
    /// </summary>
    [HttpPost("{id}/approve")]
    [ProducesResponseType(typeof(Expense), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Expense>> ApproveExpense(int id, [FromBody] ReviewExpenseRequest request)
    {
        try
        {
            var expense = await _expenseService.ApproveExpenseAsync(id, request.ReviewerId);
            if (expense == null)
                return NotFound();
            return Ok(expense);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving expense {ExpenseId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Reject an expense
    /// </summary>
    [HttpPost("{id}/reject")]
    [ProducesResponseType(typeof(Expense), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Expense>> RejectExpense(int id, [FromBody] ReviewExpenseRequest request)
    {
        try
        {
            var expense = await _expenseService.RejectExpenseAsync(id, request.ReviewerId);
            if (expense == null)
                return NotFound();
            return Ok(expense);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rejecting expense {ExpenseId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get all categories
    /// </summary>
    [HttpGet("/api/categories")]
    [ProducesResponseType(typeof(List<Category>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<Category>>> GetCategories()
    {
        var categories = await _expenseService.GetCategoriesAsync();
        return Ok(categories);
    }

    /// <summary>
    /// Get all statuses
    /// </summary>
    [HttpGet("/api/statuses")]
    [ProducesResponseType(typeof(List<Status>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<Status>>> GetStatuses()
    {
        var statuses = await _expenseService.GetStatusesAsync();
        return Ok(statuses);
    }
}

public record CreateExpenseRequest(
    int UserId,
    int CategoryId,
    decimal Amount,
    DateTime ExpenseDate,
    string? Description,
    string? StatusName
);

public record UpdateExpenseRequest(
    int CategoryId,
    decimal Amount,
    DateTime ExpenseDate,
    string? Description
);

public record ReviewExpenseRequest(int ReviewerId);
