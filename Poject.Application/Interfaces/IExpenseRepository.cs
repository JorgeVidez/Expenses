using Project.Domain.Entities;

namespace Project.Application.Interfaces
{
    public interface IExpenseRepository
    {
        IEnumerable<Expense> GetAllExpenses();
        IEnumerable<Expense> GetFilteredExpenses(string? category, DateTime? from, DateTime? to);
        void AddExpense(Expense newExpense);
         
        Expense? GetExpenseById(int expenseId);

        void UpdateExpense(Expense expenseToUpdate);

        void DeleteExpense(Expense expenseToDelete);
    }
}
