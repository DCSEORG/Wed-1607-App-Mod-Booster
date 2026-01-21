namespace ExpenseManagement.Services;

public interface IChatService
{
    Task<string> SendMessageAsync(string userMessage);
}
