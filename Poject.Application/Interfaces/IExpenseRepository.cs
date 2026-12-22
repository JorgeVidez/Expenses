using Project.Domain.Entities;

namespace Project.Application.Interfaces
{
    public interface IExpenseRepository
    {
        Task<IEnumerable<Expense>> GetAllExpensesAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<Expense>> GetFilteredExpensesAsync(string? category, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);
        Task AddExpenseAsync(Expense newExpense, CancellationToken cancellationToken = default);
         
        Task<Expense?> GetExpenseByIdAsync(int expenseId, CancellationToken cancellationToken = default);

        Task UpdateExpenseAsync(Expense expenseToUpdate, CancellationToken cancellationToken = default);

        Task DeleteExpenseAsync(Expense expenseToDelete, CancellationToken cancellationToken = default);
    }
}
