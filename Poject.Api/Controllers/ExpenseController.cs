using Microsoft.AspNetCore.Mvc;
using Project.Application.DTOs.Requests;
using Project.Application.Interfaces;

namespace Project.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ExpenseController : ControllerBase
    {
        private readonly IExpenseService _expenseService;

        public ExpenseController(IExpenseService expenseService)
        {
            _expenseService = expenseService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] ExpenseFilterDto filter, CancellationToken cancellationToken = default)
        {
            var expenseHistory = await _expenseService.GetExpenseHistoryAsync(filter, cancellationToken);
            return Ok(expenseHistory);
        }

        [HttpGet("summary-by-category")]
        public async Task<IActionResult> GetSummary([FromQuery] ExpenseFilterDto filter, CancellationToken cancellationToken = default)
        {
            var expenseSummary = await _expenseService.GetExpenseSummaryAsync(filter, cancellationToken);
            return Ok(expenseSummary);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateExpenseDto createExpenseRequest, CancellationToken cancellationToken = default)
        {
            var createdExpense = await _expenseService.CreateExpenseAsync(createExpenseRequest, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { expenseId = createdExpense.Id },
                createdExpense);
        }

        [HttpGet("{expenseId}")]
        public async Task<IActionResult> GetById(int expenseId, CancellationToken cancellationToken = default)
        {
            var foundExpense = await _expenseService.GetExpenseByIdAsync(expenseId, cancellationToken);
            if (foundExpense == null)
            {
                return NotFound();
            }

            return Ok(foundExpense);
        }

        [HttpPut("{expenseId}")]
        public async Task<IActionResult> Update(int expenseId, UpdateExpenseDto updateExpenseRequest, CancellationToken cancellationToken = default)
        {
            var updatedExpense = await _expenseService.UpdateExpenseAsync(expenseId, updateExpenseRequest, cancellationToken);
            return Ok(updatedExpense);
        }

        [HttpDelete("{expenseId}")]
        public async Task<IActionResult> Delete(int expenseId, CancellationToken cancellationToken = default)
        {
            await _expenseService.DeleteExpenseByIdAsync(expenseId, cancellationToken);
            return Ok();
        }
    }
}
