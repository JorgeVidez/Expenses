using Project.Application.DTOs.Requests;
using Project.Application.DTOs.Responses;
using Project.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Project.Application.Interfaces
{
    public interface IExpenseService
    {
        ExpenseDto CreateExpense(CreateExpenseDto createExpenseRequest);
        IEnumerable<ExpenseDto> GetExpenseHistory(ExpenseFilterDto? filter = null);
        ExpenseSummaryDto GetExpenseSummary(ExpenseFilterDto? filter = null);

        ExpenseDto? GetExpenseById(int expenseId);

        ExpenseDto UpdateExpense(int expenseId, UpdateExpenseDto updateExpenseRequest);

        void DeleteExpenseById(int expenseId);
    }
}
