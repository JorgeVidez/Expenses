using Microsoft.AspNetCore.Mvc;
using Moq;
using Project.Api.Controllers;
using Project.Application.DTOs.Requests;
using Project.Application.DTOs.Responses;
using Project.Application.Interfaces;

namespace Project.Tests.Controllers
{
    public class ExpenseControllerTests
    {
        private readonly Mock<IExpenseService> _expenseServiceMock;
        private readonly ExpenseController _expenseController;

        public ExpenseControllerTests()
        {
            _expenseServiceMock = new Mock<IExpenseService>();
            _expenseController = new ExpenseController(_expenseServiceMock.Object);
        }

        [Fact]
        public void GetAll_WhenServiceSucceeds_ReturnsOkWithExpenseHistory()
        {
            var expenseFilter = new ExpenseFilterDto { Category = "Food" };
            var expectedExpenses = new List<ExpenseDto>
            {
                new ExpenseDto
                {
                    Id = 1,
                    Amount = 25.00m,
                    Description = "Lunch",
                    Date = new DateTime(2026, 5, 10),
                    Category = "Food"
                }
            };

            _expenseServiceMock
                .Setup(service => service.GetExpenseHistory(expenseFilter))
                .Returns(expectedExpenses);

            var actionResult = _expenseController.GetAll(expenseFilter);

            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            Assert.Same(expectedExpenses, okResult.Value);
            _expenseServiceMock.Verify(service => service.GetExpenseHistory(expenseFilter), Times.Once);
        }

        [Fact]
        public void GetAll_WhenServiceThrowsArgumentException_ReturnsBadRequestWithMessage()
        {
            var invalidFilter = new ExpenseFilterDto
            {
                From = new DateTime(2026, 5, 20),
                To = new DateTime(2026, 5, 10)
            };

            _expenseServiceMock
                .Setup(service => service.GetExpenseHistory(invalidFilter))
                .Throws(new ArgumentException("The 'from' date cannot be later than the 'to' date."));

            var actionResult = _expenseController.GetAll(invalidFilter);

            var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult);
            Assert.Equal(400, badRequestResult.StatusCode);
            Assert.Equal("The 'from' date cannot be later than the 'to' date.", GetErrorMessage(badRequestResult.Value));
        }

        [Fact]
        public void GetAll_WhenServiceThrowsUnexpectedException_ReturnsInternalServerError()
        {
            var expenseFilter = new ExpenseFilterDto();

            _expenseServiceMock
                .Setup(service => service.GetExpenseHistory(expenseFilter))
                .Throws(new InvalidOperationException("Database unavailable"));

            var actionResult = _expenseController.GetAll(expenseFilter);

            var objectResult = Assert.IsType<ObjectResult>(actionResult);
            Assert.Equal(500, objectResult.StatusCode);
            Assert.Equal("An error occurred while retrieving expenses.", GetErrorMessage(objectResult.Value));
        }

        [Fact]
        public void GetSummary_WhenServiceSucceeds_ReturnsOkWithSummary()
        {
            var expenseFilter = new ExpenseFilterDto { Category = "Food" };
            var expectedSummary = new ExpenseSummaryDto
            {
                TotalAmount = 80.50m,
                TotalCount = 2,
                ByCategory = new List<CategorySummaryDto>
                {
                    new CategorySummaryDto { Category = "Food", TotalAmount = 80.50m, ExpenseCount = 2 }
                }
            };

            _expenseServiceMock
                .Setup(service => service.GetExpenseSummary(expenseFilter))
                .Returns(expectedSummary);

            var actionResult = _expenseController.GetSummary(expenseFilter);

            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            Assert.Same(expectedSummary, okResult.Value);
            _expenseServiceMock.Verify(service => service.GetExpenseSummary(expenseFilter), Times.Once);
        }

        [Fact]
        public void GetSummary_WhenServiceThrowsArgumentException_ReturnsBadRequestWithMessage()
        {
            var invalidFilter = new ExpenseFilterDto
            {
                From = new DateTime(2026, 6, 15),
                To = new DateTime(2026, 6, 1)
            };

            _expenseServiceMock
                .Setup(service => service.GetExpenseSummary(invalidFilter))
                .Throws(new ArgumentException("The 'from' date cannot be later than the 'to' date."));

            var actionResult = _expenseController.GetSummary(invalidFilter);

            var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult);
            Assert.Equal(400, badRequestResult.StatusCode);
            Assert.Equal("The 'from' date cannot be later than the 'to' date.", GetErrorMessage(badRequestResult.Value));
        }

        [Fact]
        public void GetSummary_WhenServiceThrowsUnexpectedException_ReturnsInternalServerError()
        {
            var expenseFilter = new ExpenseFilterDto();

            _expenseServiceMock
                .Setup(service => service.GetExpenseSummary(expenseFilter))
                .Throws(new Exception("Unexpected failure"));

            var actionResult = _expenseController.GetSummary(expenseFilter);

            var objectResult = Assert.IsType<ObjectResult>(actionResult);
            Assert.Equal(500, objectResult.StatusCode);
            Assert.Equal("An error occurred while calculating the expense summary.", GetErrorMessage(objectResult.Value));
        }

        [Fact]
        public void Create_WhenRequestIsValid_ReturnsCreatedAtActionWithCreatedExpense()
        {
            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 42.75m,
                Description = "Team lunch",
                Category = "Food"
            };
            var createdExpense = new ExpenseDto
            {
                Id = 12,
                Amount = 42.75m,
                Description = "Team lunch",
                Date = new DateTime(2026, 5, 10, 12, 30, 0),
                Category = "Food"
            };

            _expenseServiceMock
                .Setup(service => service.CreateExpense(createExpenseRequest))
                .Returns(createdExpense);

            var actionResult = _expenseController.Create(createExpenseRequest);

            var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult);
            Assert.Equal(201, createdResult.StatusCode);
            Assert.Equal(nameof(ExpenseController.GetById), createdResult.ActionName);
            Assert.NotNull(createdResult.RouteValues);
            Assert.Equal(12, createdResult.RouteValues["expenseId"]);
            Assert.Same(createdExpense, createdResult.Value);
        }

        [Fact]
        public void Create_WhenServiceThrowsArgumentException_ReturnsBadRequestWithMessage()
        {
            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 0,
                Description = "Coffee"
            };

            _expenseServiceMock
                .Setup(service => service.CreateExpense(createExpenseRequest))
                .Throws(new ArgumentException("Amount must be greater than zero."));

            var actionResult = _expenseController.Create(createExpenseRequest);

            var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult);
            Assert.Equal(400, badRequestResult.StatusCode);
            Assert.Equal("Amount must be greater than zero.", GetErrorMessage(badRequestResult.Value));
        }

        [Fact]
        public void Create_WhenServiceThrowsUnexpectedException_ReturnsInternalServerError()
        {
            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 20.00m,
                Description = "Coffee"
            };

            _expenseServiceMock
                .Setup(service => service.CreateExpense(createExpenseRequest))
                .Throws(new Exception("Database write error"));

            var actionResult = _expenseController.Create(createExpenseRequest);

            var objectResult = Assert.IsType<ObjectResult>(actionResult);
            Assert.Equal(500, objectResult.StatusCode);
            Assert.Equal("An error occurred while creating the expense.", GetErrorMessage(objectResult.Value));
        }

        [Fact]
        public void GetById_WhenExpenseExists_ReturnsOkWithExpense()
        {
            var expectedExpense = new ExpenseDto
            {
                Id = 7,
                Amount = 55.25m,
                Description = "Internet bill",
                Date = new DateTime(2026, 6, 1),
                Category = "Bills"
            };

            _expenseServiceMock
                .Setup(service => service.GetExpenseById(7))
                .Returns(expectedExpense);

            var actionResult = _expenseController.GetById(7);

            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            Assert.Same(expectedExpense, okResult.Value);
        }

        [Fact]
        public void GetById_WhenExpenseDoesNotExist_ReturnsNotFound()
        {
            _expenseServiceMock
                .Setup(service => service.GetExpenseById(99))
                .Returns((ExpenseDto?)null);

            var actionResult = _expenseController.GetById(99);

            var notFoundResult = Assert.IsType<NotFoundResult>(actionResult);
            Assert.Equal(404, notFoundResult.StatusCode);
        }

        [Fact]
        public void Update_WhenRequestIsValid_ReturnsOkWithUpdatedExpense()
        {
            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 18.50m,
                Description = "Updated lunch",
                Category = "Transport"
            };
            var updatedExpense = new ExpenseDto
            {
                Id = 5,
                Amount = 18.50m,
                Description = "Updated lunch",
                Date = new DateTime(2026, 4, 20),
                Category = "Transport"
            };

            _expenseServiceMock
                .Setup(service => service.UpdateExpense(5, updateExpenseRequest))
                .Returns(updatedExpense);

            var actionResult = _expenseController.Update(5, updateExpenseRequest);

            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            Assert.Same(updatedExpense, okResult.Value);
        }

        [Fact]
        public void Update_WhenServiceThrowsArgumentException_ReturnsBadRequestWithMessage()
        {
            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = -5,
                Description = "Invalid"
            };

            _expenseServiceMock
                .Setup(service => service.UpdateExpense(5, updateExpenseRequest))
                .Throws(new ArgumentException("Amount must be greater than zero."));

            var actionResult = _expenseController.Update(5, updateExpenseRequest);

            var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult);
            Assert.Equal(400, badRequestResult.StatusCode);
            Assert.Equal("Amount must be greater than zero.", GetErrorMessage(badRequestResult.Value));
        }

        [Fact]
        public void Update_WhenServiceThrowsKeyNotFoundException_ReturnsNotFoundWithMessage()
        {
            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 30.00m,
                Description = "Dinner"
            };

            _expenseServiceMock
                .Setup(service => service.UpdateExpense(99, updateExpenseRequest))
                .Throws(new KeyNotFoundException("Expense with ID 99 not found."));

            var actionResult = _expenseController.Update(99, updateExpenseRequest);

            var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult);
            Assert.Equal(404, notFoundResult.StatusCode);
            Assert.Equal("Expense with ID 99 not found.", GetErrorMessage(notFoundResult.Value));
        }

        [Fact]
        public void Update_WhenServiceThrowsUnexpectedException_ReturnsInternalServerError()
        {
            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 30.00m,
                Description = "Dinner"
            };

            _expenseServiceMock
                .Setup(service => service.UpdateExpense(5, updateExpenseRequest))
                .Throws(new Exception("Unexpected database error"));

            var actionResult = _expenseController.Update(5, updateExpenseRequest);

            var objectResult = Assert.IsType<ObjectResult>(actionResult);
            Assert.Equal(500, objectResult.StatusCode);
            Assert.Equal("An error occurred while updating the expense.", GetErrorMessage(objectResult.Value));
        }

        [Fact]
        public void Delete_WhenExpenseExists_ReturnsOk()
        {
            var actionResult = _expenseController.Delete(3);

            var okResult = Assert.IsType<OkResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            _expenseServiceMock.Verify(service => service.DeleteExpenseById(3), Times.Once);
        }

        [Fact]
        public void Delete_WhenServiceThrowsKeyNotFoundException_ReturnsNotFoundWithMessage()
        {
            _expenseServiceMock
                .Setup(service => service.DeleteExpenseById(404))
                .Throws(new KeyNotFoundException("Expense with ID 404 not found."));

            var actionResult = _expenseController.Delete(404);

            var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult);
            Assert.Equal(404, notFoundResult.StatusCode);
            Assert.Equal("Expense with ID 404 not found.", GetErrorMessage(notFoundResult.Value));
        }

        [Fact]
        public void Delete_WhenServiceThrowsUnexpectedException_ReturnsInternalServerError()
        {
            _expenseServiceMock
                .Setup(service => service.DeleteExpenseById(3))
                .Throws(new Exception("Unexpected delete error"));

            var actionResult = _expenseController.Delete(3);

            var objectResult = Assert.IsType<ObjectResult>(actionResult);
            Assert.Equal(500, objectResult.StatusCode);
            Assert.Equal("An error occurred while deleting the expense.", GetErrorMessage(objectResult.Value));
        }

        private static string? GetErrorMessage(object? responseValue)
        {
            var messageProperty = responseValue?.GetType().GetProperty("message");
            return messageProperty?.GetValue(responseValue)?.ToString();
        }
    }
}
