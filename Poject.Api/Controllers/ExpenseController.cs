using Microsoft.AspNetCore.Mvc;
using Project.Application.DTOs.Requests;
using Project.Application.DTOs.Responses;
using Project.Application.Interfaces;
using Project.Domain.Entities;
using Project.Infrastructure.Repositories;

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
            public IActionResult GetAll([FromQuery] ExpenseFilterDto filter)
            {
                try
                {
                    var expenseHistory = _expenseService.GetExpenseHistory(filter);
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
            public IActionResult GetSummary([FromQuery] ExpenseFilterDto filter)
            {
                try
                {
                    var expenseSummary = _expenseService.GetExpenseSummary(filter);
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
            public IActionResult Create(CreateExpenseDto createExpenseRequest)
            {

                try
                {
                    var createdExpense = _expenseService.CreateExpense(createExpenseRequest);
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
                public IActionResult GetById(int expenseId)
                {
                    var foundExpense = _expenseService.GetExpenseById(expenseId);
                    if (foundExpense == null)
                    {
                        return NotFound();
                    }
                    return Ok(foundExpense);
                }

            [HttpPut("{expenseId}")]
            public IActionResult Update(int expenseId, UpdateExpenseDto updateExpenseRequest)
            {
                try
                {
                    var updatedExpense = _expenseService.UpdateExpense(expenseId, updateExpenseRequest);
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
                public IActionResult Delete(int expenseId)
                {
                    try
                    {
                        _expenseService.DeleteExpenseById(expenseId);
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
