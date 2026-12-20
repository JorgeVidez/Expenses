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

        public ExpenseDto CreateExpense(CreateExpenseDto createExpenseRequest)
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
            _expenseRepository.AddExpense(newExpense);

            return new ExpenseDto
            {
                Id = newExpense.Id,
                Amount = newExpense.Amount,
                Description = newExpense.Description,
                Date = newExpense.Date,
                Category = newExpense.Category
            };
        }
        public IEnumerable<ExpenseDto> GetExpenseHistory(ExpenseFilterDto? filter = null)
        {
            var storedExpenses = GetExpensesByFilter(filter);

            return storedExpenses.Select(expense => new ExpenseDto
            {
                Id = expense.Id,
                Amount = expense.Amount,
                Description = expense.Description,
                Date = expense.Date,
                Category = expense.Category
            }).ToList();
        }

        public ExpenseSummaryDto GetExpenseSummary(ExpenseFilterDto? filter = null)
        {
            var matchingExpenses = GetExpensesByFilter(filter).ToList();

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

        private IEnumerable<Expense> GetExpensesByFilter(ExpenseFilterDto? filter)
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
                ? _expenseRepository.GetFilteredExpenses(normalizedCategory, filter!.From, filter.To)
                : _expenseRepository.GetAllExpenses();
        }

        public ExpenseDto? GetExpenseById(int expenseId)
        {
            var foundExpense = _expenseRepository.GetExpenseById(expenseId);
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

        public ExpenseDto UpdateExpense(int expenseId, UpdateExpenseDto updateExpenseRequest)
        {
            if (updateExpenseRequest.Amount <= 0)
            {
                throw new ArgumentException("Amount must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(updateExpenseRequest.Description))
            {
                throw new ArgumentException("Description cannot be empty.");
            }

            var expenseToUpdate = _expenseRepository.GetExpenseById(expenseId);
            if (expenseToUpdate == null)
            {
                throw new KeyNotFoundException($"Expense with ID {expenseId} not found.");
            }

            expenseToUpdate.Amount = updateExpenseRequest.Amount;
            expenseToUpdate.Description = updateExpenseRequest.Description;
            expenseToUpdate.Category = string.IsNullOrWhiteSpace(updateExpenseRequest.Category)
                ? "General"
                : updateExpenseRequest.Category.Trim();

            _expenseRepository.UpdateExpense(expenseToUpdate);

            return new ExpenseDto
            {
                Id = expenseToUpdate.Id,
                Amount = expenseToUpdate.Amount,
                Description = expenseToUpdate.Description,
                Date = expenseToUpdate.Date,
                Category = expenseToUpdate.Category
            };
        }

        public void DeleteExpenseById(int expenseId)
        {
            var expenseToDelete = _expenseRepository.GetExpenseById(expenseId);
            if (expenseToDelete == null)
            {
                throw new KeyNotFoundException($"Expense with ID {expenseId} not found.");
            }
            _expenseRepository.DeleteExpense(expenseToDelete);
        }
    }
}
