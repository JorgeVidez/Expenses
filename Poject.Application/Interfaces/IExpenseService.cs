using Project.Application.DTOs;
using Project.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Project.Application.Interfaces
{
    public interface IExpenseService
    {
        void CreateExpense(CreateExpenseDto createExpenseRequest);
        IEnumerable<ExpenseDto> GetExpenseHistory();

        ExpenseDto? GetExpenseById(int expenseId);

        ExpenseDto UpdateExpense(int expenseId, UpdateExpenseDto updateExpenseRequest);

        void DeleteExpenseById(int expenseId);
    }
}
