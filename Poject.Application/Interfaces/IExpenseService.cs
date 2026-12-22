using Project.Application.DTOs.Requests;
using Project.Application.DTOs.Responses;

namespace Project.Application.Interfaces
{
    public interface IExpenseService
    {
        Task<ExpenseDto> CreateExpenseAsync(CreateExpenseDto createExpenseRequest, CancellationToken cancellationToken = default);
        Task<IEnumerable<ExpenseDto>> GetExpenseHistoryAsync(ExpenseFilterDto? filter = null, CancellationToken cancellationToken = default);
        Task<ExpenseSummaryDto> GetExpenseSummaryAsync(ExpenseFilterDto? filter = null, CancellationToken cancellationToken = default);

        Task<ExpenseDto?> GetExpenseByIdAsync(int expenseId, CancellationToken cancellationToken = default);

        Task<ExpenseDto> UpdateExpenseAsync(int expenseId, UpdateExpenseDto updateExpenseRequest, CancellationToken cancellationToken = default);

        Task DeleteExpenseByIdAsync(int expenseId, CancellationToken cancellationToken = default);
    }
}
