using Microsoft.AspNetCore.Mvc;
using Project.Application.DTOs;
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
            public IActionResult GetAll()
            {
                var expenseHistory = _expenseService.GetExpenseHistory();
                return Ok(expenseHistory);
            }

            [HttpPost]
            public IActionResult Create(CreateExpenseDto createExpenseRequest)
            {

                try
                {
                    _expenseService.CreateExpense(createExpenseRequest);
                    return Ok(createExpenseRequest);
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
