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

        public IEnumerable<Expense> GetFilteredExpenses(string? category, DateTime? from, DateTime? to)
        {
            IQueryable<Expense> expensesQuery = _dbContext.Expenses.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(category))
            {
                var normalizedCategory = category.Trim().ToLower();
                expensesQuery = expensesQuery.Where(expense => expense.Category.ToLower() == normalizedCategory);
            }

            if (from.HasValue)
            {
                expensesQuery = expensesQuery.Where(expense => expense.Date >= from.Value);
            }

            if (to.HasValue)
            {
                if (to.Value.TimeOfDay == TimeSpan.Zero)
                {
                    var nextDayStart = to.Value.Date.AddDays(1);
                    expensesQuery = expensesQuery.Where(expense => expense.Date < nextDayStart);
                }
                else
                {
                    expensesQuery = expensesQuery.Where(expense => expense.Date <= to.Value);
                }
            }

            return expensesQuery.ToList();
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
