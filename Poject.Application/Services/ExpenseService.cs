using Project.Application.DTOs.Requests;
using Project.Application.DTOs.Responses;
using Project.Application.Interfaces;
using Project.Domain.Entities;

namespace Project.Application.Services
{
    public class ExpenseService : IExpenseService
    {
        private readonly IExpenseRepository _expenseRepository;
        public ExpenseService(IExpenseRepository expenseRepository)
        {
            _expenseRepository = expenseRepository;
        }

        public async Task<ExpenseDto> CreateExpenseAsync(CreateExpenseDto createExpenseRequest, CancellationToken cancellationToken = default)
        {
            if (createExpenseRequest.Amount <= 0)
            {
                throw new ArgumentException("Amount must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(createExpenseRequest.Description))
            {
                throw new ArgumentException("Description cannot be empty.");
            }

            var normalizedCategory = string.IsNullOrWhiteSpace(createExpenseRequest.Category)
                ? "General"
                : createExpenseRequest.Category.Trim();

            var newExpense = new Expense
            {
                Amount = createExpenseRequest.Amount,
                Description = createExpenseRequest.Description,
                Date = DateTime.Now,
                Category = normalizedCategory
            };
            await _expenseRepository.AddExpenseAsync(newExpense, cancellationToken);

            return new ExpenseDto
            {
                Id = newExpense.Id,
                Amount = newExpense.Amount,
                Description = newExpense.Description,
                Date = newExpense.Date,
                Category = newExpense.Category
            };
        }
        public async Task<IEnumerable<ExpenseDto>> GetExpenseHistoryAsync(ExpenseFilterDto? filter = null, CancellationToken cancellationToken = default)
        {
            var storedExpenses = await GetExpensesByFilterAsync(filter, cancellationToken);

            return storedExpenses.Select(expense => new ExpenseDto
            {
                Id = expense.Id,
                Amount = expense.Amount,
                Description = expense.Description,
                Date = expense.Date,
                Category = expense.Category
            }).ToList();
        }

        public async Task<ExpenseSummaryDto> GetExpenseSummaryAsync(ExpenseFilterDto? filter = null, CancellationToken cancellationToken = default)
        {
            var matchingExpenses = (await GetExpensesByFilterAsync(filter, cancellationToken)).ToList();

            var summaryByCategory = matchingExpenses
                .GroupBy(expense => expense.Category, StringComparer.OrdinalIgnoreCase)
                .Select(categoryGroup => new CategorySummaryDto
                {
                    Category = categoryGroup.Key,
                    TotalAmount = categoryGroup.Sum(expense => expense.Amount),
                    ExpenseCount = categoryGroup.Count()
                })
                .OrderByDescending(categorySummary => categorySummary.TotalAmount)
                .ThenBy(categorySummary => categorySummary.Category, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new ExpenseSummaryDto
            {
                TotalAmount = matchingExpenses.Sum(expense => expense.Amount),
                TotalCount = matchingExpenses.Count,
                ByCategory = summaryByCategory
            };
        }

        private async Task<IEnumerable<Expense>> GetExpensesByFilterAsync(ExpenseFilterDto? filter, CancellationToken cancellationToken)
        {
            if (filter?.From.HasValue == true && filter.To.HasValue && filter.From.Value > filter.To.Value)
            {
                throw new ArgumentException("The 'from' date cannot be later than the 'to' date.");
            }

            var normalizedCategory = string.IsNullOrWhiteSpace(filter?.Category)
                ? null
                : filter.Category.Trim();

            var hasActiveFilter = normalizedCategory != null
                || filter?.From.HasValue == true
                || filter?.To.HasValue == true;

            return hasActiveFilter
                ? await _expenseRepository.GetFilteredExpensesAsync(normalizedCategory, filter!.From, filter.To, cancellationToken)
                : await _expenseRepository.GetAllExpensesAsync(cancellationToken);
        }

        public async Task<ExpenseDto?> GetExpenseByIdAsync(int expenseId, CancellationToken cancellationToken = default)
        {
            var foundExpense = await _expenseRepository.GetExpenseByIdAsync(expenseId, cancellationToken);
            if (foundExpense == null)
            {
                return null;
            }
            return new ExpenseDto
            {
                Id = foundExpense.Id,
                Amount = foundExpense.Amount,
                Description = foundExpense.Description,
                Date = foundExpense.Date,
                Category = foundExpense.Category
            };
        }

        public async Task<ExpenseDto> UpdateExpenseAsync(int expenseId, UpdateExpenseDto updateExpenseRequest, CancellationToken cancellationToken = default)
        {
            if (updateExpenseRequest.Amount <= 0)
            {
                throw new ArgumentException("Amount must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(updateExpenseRequest.Description))
            {
                throw new ArgumentException("Description cannot be empty.");
            }

            var expenseToUpdate = await _expenseRepository.GetExpenseByIdAsync(expenseId, cancellationToken);
            if (expenseToUpdate == null)
            {
                throw new KeyNotFoundException($"Expense with ID {expenseId} not found.");
            }

            expenseToUpdate.Amount = updateExpenseRequest.Amount;
            expenseToUpdate.Description = updateExpenseRequest.Description;
            expenseToUpdate.Category = string.IsNullOrWhiteSpace(updateExpenseRequest.Category)
                ? "General"
                : updateExpenseRequest.Category.Trim();

            await _expenseRepository.UpdateExpenseAsync(expenseToUpdate, cancellationToken);

            return new ExpenseDto
            {
                Id = expenseToUpdate.Id,
                Amount = expenseToUpdate.Amount,
                Description = expenseToUpdate.Description,
                Date = expenseToUpdate.Date,
                Category = expenseToUpdate.Category
            };
        }

        public async Task DeleteExpenseByIdAsync(int expenseId, CancellationToken cancellationToken = default)
        {
            var expenseToDelete = await _expenseRepository.GetExpenseByIdAsync(expenseId, cancellationToken);
            if (expenseToDelete == null)
            {
                throw new KeyNotFoundException($"Expense with ID {expenseId} not found.");
            }
            await _expenseRepository.DeleteExpenseAsync(expenseToDelete, cancellationToken);
        }
    }
}
