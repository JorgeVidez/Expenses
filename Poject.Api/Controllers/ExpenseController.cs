using Microsoft.AspNetCore.Mvc;
using Project.Application.DTOs.Requests;
using Project.Application.DTOs.Responses;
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
                try
                {
                    var expenseHistory = await _expenseService.GetExpenseHistoryAsync(filter, cancellationToken);
                    return Ok(expenseHistory);
                }
                catch (ArgumentException validationException)
                {
                    return BadRequest(new { message = validationException.Message });
                }
                catch (Exception)
                {
                    return StatusCode(500, new { message = "An error occurred while retrieving expenses." });
                }
            }

            [HttpGet("summary-by-category")]
            public async Task<IActionResult> GetSummary([FromQuery] ExpenseFilterDto filter, CancellationToken cancellationToken = default)
            {
                try
                {
                    var expenseSummary = await _expenseService.GetExpenseSummaryAsync(filter, cancellationToken);
                    return Ok(expenseSummary);
                }
                catch (ArgumentException validationException)
                {
                    return BadRequest(new { message = validationException.Message });
                }
                catch (Exception)
                {
                    return StatusCode(500, new { message = "An error occurred while calculating the expense summary." });
                }
            }

            [HttpPost]
            public async Task<IActionResult> Create(CreateExpenseDto createExpenseRequest, CancellationToken cancellationToken = default)
            {

                try
                {
                    var createdExpense = await _expenseService.CreateExpenseAsync(createExpenseRequest, cancellationToken);
                    return CreatedAtAction(
                        nameof(GetById),
                        new { expenseId = createdExpense.Id },
                        createdExpense);
                }
                catch (ArgumentException validationException)
                {

                    return BadRequest(new { message = validationException.Message });
                }
                catch (Exception) 
                {
                    return StatusCode(500, new { message = "An error occurred while creating the expense." });
                }

            
                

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
                try
                {
                    var updatedExpense = await _expenseService.UpdateExpenseAsync(expenseId, updateExpenseRequest, cancellationToken);
                    return Ok(updatedExpense);
                }
                catch (ArgumentException validationException)
                {
                    return BadRequest(new { message = validationException.Message });
                }
                catch (KeyNotFoundException notFoundException)
                {
                    return NotFound(new { message = notFoundException.Message });
                }
                catch (Exception)
                {
                    return StatusCode(500, new { message = "An error occurred while updating the expense." });
                }
            }

            [HttpDelete("{expenseId}")]
                public async Task<IActionResult> Delete(int expenseId, CancellationToken cancellationToken = default)
                {
                    try
                    {
                        await _expenseService.DeleteExpenseByIdAsync(expenseId, cancellationToken);
                        return Ok();
                    }
                    catch (KeyNotFoundException notFoundException)
                    {
                        return NotFound(new { message = notFoundException.Message });
                    }
                    catch(Exception)
                    {
                        return StatusCode(500, new { message = "An error occurred while deleting the expense." });
                    }
                }
        }
    
}
