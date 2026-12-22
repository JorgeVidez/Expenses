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
        public async Task AddExpenseAsync(Expense newExpense, CancellationToken cancellationToken = default)
        {
            await _dbContext.Expenses.AddAsync(newExpense, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<Expense>> GetAllExpensesAsync(CancellationToken cancellationToken = default)
        {
            return await _dbContext.Expenses.AsNoTracking().ToListAsync(cancellationToken);
        }

        public async Task<IEnumerable<Expense>> GetFilteredExpensesAsync(string? category, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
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

            return await expensesQuery.ToListAsync(cancellationToken);
        }

        public async Task<Expense?> GetExpenseByIdAsync(int expenseId, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Expenses.FirstOrDefaultAsync(expense => expense.Id == expenseId, cancellationToken);
        }

        public async Task UpdateExpenseAsync(Expense expenseToUpdate, CancellationToken cancellationToken = default)
        {
            _dbContext.Expenses.Update(expenseToUpdate);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteExpenseAsync(Expense expenseToDelete, CancellationToken cancellationToken = default)
        {
            _dbContext.Expenses.Remove(expenseToDelete);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
