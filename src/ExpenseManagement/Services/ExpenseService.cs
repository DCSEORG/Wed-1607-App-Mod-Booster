using ExpenseManagement.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace ExpenseManagement.Services;

public class ExpenseService
{
    private readonly string _connectionString;
    private readonly ILogger<ExpenseService> _logger;
    public string? LastError { get; private set; }
    public bool IsConnected { get; private set; } = true;

    public ExpenseService(IConfiguration configuration, ILogger<ExpenseService> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new ArgumentNullException(nameof(configuration), "Connection string not found");
        _logger = logger;
    }

    private async Task<SqlConnection> GetConnectionAsync()
    {
        var connection = new SqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            IsConnected = true;
            LastError = null;
            return connection;
        }
        catch (Exception ex)
        {
            IsConnected = false;
            LastError = $"Database connection failed: {ex.Message}";
            _logger.LogError(ex, "Failed to connect to database");
            throw;
        }
    }

    public async Task<List<Expense>> GetAllExpensesAsync()
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("GetAllExpenses", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            var expenses = new List<Expense>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                expenses.Add(MapExpenseFromReader(reader));
            }
            return expenses;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching all expenses");
            return GetDummyExpenses();
        }
    }

    public async Task<Expense?> GetExpenseByIdAsync(int expenseId)
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("GetExpenseById", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@ExpenseId", expenseId);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapExpenseFromReader(reader);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching expense {ExpenseId}", expenseId);
            return null;
        }
    }

    public async Task<List<Expense>> GetExpensesByStatusAsync(string statusName)
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("GetExpensesByStatus", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@StatusName", statusName);

            var expenses = new List<Expense>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                expenses.Add(MapExpenseFromReader(reader));
            }
            return expenses;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching expenses by status {StatusName}", statusName);
            return GetDummyExpenses().Where(e => e.StatusName == statusName).ToList();
        }
    }

    public async Task<Expense?> CreateExpenseAsync(int userId, int categoryId, decimal amount, 
        DateTime expenseDate, string? description, string statusName = "Draft")
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("CreateExpense", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            
            command.Parameters.AddWithValue("@UserId", userId);
            command.Parameters.AddWithValue("@CategoryId", categoryId);
            command.Parameters.AddWithValue("@AmountMinor", (int)(amount * 100));
            command.Parameters.AddWithValue("@Currency", "GBP");
            command.Parameters.AddWithValue("@ExpenseDate", expenseDate);
            command.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
            command.Parameters.AddWithValue("@ReceiptFile", DBNull.Value);
            command.Parameters.AddWithValue("@StatusName", statusName);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapExpenseFromReader(reader);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating expense");
            throw;
        }
    }

    public async Task<Expense?> UpdateExpenseAsync(int expenseId, int categoryId, decimal amount,
        DateTime expenseDate, string? description)
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("UpdateExpense", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@ExpenseId", expenseId);
            command.Parameters.AddWithValue("@CategoryId", categoryId);
            command.Parameters.AddWithValue("@AmountMinor", (int)(amount * 100));
            command.Parameters.AddWithValue("@Currency", "GBP");
            command.Parameters.AddWithValue("@ExpenseDate", expenseDate);
            command.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
            command.Parameters.AddWithValue("@ReceiptFile", DBNull.Value);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapExpenseFromReader(reader);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating expense {ExpenseId}", expenseId);
            throw;
        }
    }

    public async Task<Expense?> SubmitExpenseAsync(int expenseId)
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("SubmitExpense", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@ExpenseId", expenseId);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapExpenseFromReader(reader);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting expense {ExpenseId}", expenseId);
            throw;
        }
    }

    public async Task<Expense?> ApproveExpenseAsync(int expenseId, int reviewedBy)
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("ApproveExpense", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@ExpenseId", expenseId);
            command.Parameters.AddWithValue("@ReviewedBy", reviewedBy);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapExpenseFromReader(reader);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving expense {ExpenseId}", expenseId);
            throw;
        }
    }

    public async Task<Expense?> RejectExpenseAsync(int expenseId, int reviewedBy)
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("RejectExpense", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.AddWithValue("@ExpenseId", expenseId);
            command.Parameters.AddWithValue("@ReviewedBy", reviewedBy);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapExpenseFromReader(reader);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rejecting expense {ExpenseId}", expenseId);
            throw;
        }
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("GetExpenseCategories", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            var categories = new List<Category>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                categories.Add(new Category
                {
                    CategoryId = reader.GetInt32(0),
                    CategoryName = reader.GetString(1),
                    IsActive = reader.GetBoolean(2)
                });
            }
            return categories;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching categories");
            return GetDummyCategories();
        }
    }

    public async Task<List<Status>> GetStatusesAsync()
    {
        try
        {
            await using var connection = await GetConnectionAsync();
            await using var command = new SqlCommand("GetExpenseStatuses", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            var statuses = new List<Status>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                statuses.Add(new Status
                {
                    StatusId = reader.GetInt32(0),
                    StatusName = reader.GetString(1)
                });
            }
            return statuses;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching statuses");
            return GetDummyStatuses();
        }
    }

    private Expense MapExpenseFromReader(SqlDataReader reader)
    {
        return new Expense
        {
            ExpenseId = reader.GetInt32(reader.GetOrdinal("ExpenseId")),
            UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
            UserName = reader.GetString(reader.GetOrdinal("UserName")),
            CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
            CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
            StatusId = reader.GetInt32(reader.GetOrdinal("StatusId")),
            StatusName = reader.GetString(reader.GetOrdinal("StatusName")),
            AmountMinor = reader.GetInt32(reader.GetOrdinal("AmountMinor")),
            Currency = reader.GetString(reader.GetOrdinal("Currency")),
            ExpenseDate = reader.GetDateTime(reader.GetOrdinal("ExpenseDate")),
            Description = reader.IsDBNull(reader.GetOrdinal("Description")) 
                ? null : reader.GetString(reader.GetOrdinal("Description")),
            ReceiptFile = reader.IsDBNull(reader.GetOrdinal("ReceiptFile")) 
                ? null : reader.GetString(reader.GetOrdinal("ReceiptFile")),
            SubmittedAt = reader.IsDBNull(reader.GetOrdinal("SubmittedAt")) 
                ? null : reader.GetDateTime(reader.GetOrdinal("SubmittedAt")),
            ReviewedBy = reader.IsDBNull(reader.GetOrdinal("ReviewedBy")) 
                ? null : reader.GetInt32(reader.GetOrdinal("ReviewedBy")),
            ReviewerName = reader.IsDBNull(reader.GetOrdinal("ReviewerName")) 
                ? null : reader.GetString(reader.GetOrdinal("ReviewerName")),
            ReviewedAt = reader.IsDBNull(reader.GetOrdinal("ReviewedAt")) 
                ? null : reader.GetDateTime(reader.GetOrdinal("ReviewedAt")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
        };
    }

    private List<Expense> GetDummyExpenses()
    {
        return new List<Expense>
        {
            new() { ExpenseId = 1, UserId = 1, UserName = "Demo User", CategoryId = 1, 
                   CategoryName = "Travel", StatusId = 2, StatusName = "Submitted", 
                   AmountMinor = 2540, Currency = "GBP", ExpenseDate = DateTime.Today.AddDays(-5),
                   Description = "Taxi to client site", CreatedAt = DateTime.UtcNow },
            new() { ExpenseId = 2, UserId = 1, UserName = "Demo User", CategoryId = 2, 
                   CategoryName = "Meals", StatusId = 3, StatusName = "Approved", 
                   AmountMinor = 1425, Currency = "GBP", ExpenseDate = DateTime.Today.AddDays(-10),
                   Description = "Client lunch", CreatedAt = DateTime.UtcNow },
            new() { ExpenseId = 3, UserId = 1, UserName = "Demo User", CategoryId = 3, 
                   CategoryName = "Supplies", StatusId = 1, StatusName = "Draft", 
                   AmountMinor = 799, Currency = "GBP", ExpenseDate = DateTime.Today.AddDays(-2),
                   Description = "Office supplies", CreatedAt = DateTime.UtcNow }
        };
    }

    private List<Category> GetDummyCategories()
    {
        return new List<Category>
        {
            new() { CategoryId = 1, CategoryName = "Travel", IsActive = true },
            new() { CategoryId = 2, CategoryName = "Meals", IsActive = true },
            new() { CategoryId = 3, CategoryName = "Supplies", IsActive = true },
            new() { CategoryId = 4, CategoryName = "Accommodation", IsActive = true },
            new() { CategoryId = 5, CategoryName = "Other", IsActive = true }
        };
    }

    private List<Status> GetDummyStatuses()
    {
        return new List<Status>
        {
            new() { StatusId = 1, StatusName = "Draft" },
            new() { StatusId = 2, StatusName = "Submitted" },
            new() { StatusId = 3, StatusName = "Approved" },
            new() { StatusId = 4, StatusName = "Rejected" }
        };
    }
}
