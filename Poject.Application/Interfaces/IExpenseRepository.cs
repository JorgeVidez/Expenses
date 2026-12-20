using Project.Application.DTOs;
using Project.Domain.Entities;

namespace Project.Application.Interfaces
{
    public interface IExpenseRepository
    {
        IEnumerable<Expense> GetAllExpenses();
        void AddExpense(Expense newExpense);
         
        Expense? GetExpenseById(int expenseId);

        void UpdateExpense(Expense expenseToUpdate);

        void DeleteExpense(Expense expenseToDelete);
    }
}
