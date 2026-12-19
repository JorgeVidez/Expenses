using Project.Domain.Entities;
using Project.Application.Interfaces;
using Project.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Project.Infrastructure.Repositories
{
    public class ExpenseRepository : IExpenseRepository
    {
        private readonly ApplicationDbContext _dbContext;

        public ExpenseRepository(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }
        public void AddExpense(Expense newExpense)
        {
            _dbContext.Expenses.Add(newExpense);
            _dbContext.SaveChanges();
        }

        public IEnumerable<Expense> GetAllExpenses()
        {
            return _dbContext.Expenses.AsNoTracking().ToList();
        }

        public Expense? GetExpenseById(int expenseId)
        {
            return _dbContext.Expenses.FirstOrDefault(expense => expense.Id == expenseId);
        }

        public void UpdateExpense(Expense expenseToUpdate)
        {
            _dbContext.Expenses.Update(expenseToUpdate);
            _dbContext.SaveChanges();
        }

        public void DeleteExpense(Expense expenseToDelete)
        {
            _dbContext.Expenses.Remove(expenseToDelete);
            _dbContext.SaveChanges();
        }
    }
}
