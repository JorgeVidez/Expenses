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
        public async Task GetAll_WhenServiceSucceeds_ReturnsOkWithExpenseHistory()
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
                .Setup(service => service.GetExpenseHistoryAsync(expenseFilter, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedExpenses);

            var actionResult = await _expenseController.GetAll(expenseFilter);

            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            Assert.Same(expectedExpenses, okResult.Value);
            _expenseServiceMock.Verify(service => service.GetExpenseHistoryAsync(expenseFilter, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetAll_WhenServiceThrowsArgumentException_PropagatesException()
        {
            var invalidFilter = new ExpenseFilterDto
            {
                From = new DateTime(2026, 5, 20),
                To = new DateTime(2026, 5, 10)
            };

            _expenseServiceMock
                .Setup(service => service.GetExpenseHistoryAsync(invalidFilter, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ArgumentException("The 'from' date cannot be later than the 'to' date."));

            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _expenseController.GetAll(invalidFilter));

            Assert.Equal("The 'from' date cannot be later than the 'to' date.", exception.Message);
        }

        [Fact]
        public async Task GetSummary_WhenServiceSucceeds_ReturnsOkWithSummary()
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
                .Setup(service => service.GetExpenseSummaryAsync(expenseFilter, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedSummary);

            var actionResult = await _expenseController.GetSummary(expenseFilter);

            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            Assert.Same(expectedSummary, okResult.Value);
            _expenseServiceMock.Verify(service => service.GetExpenseSummaryAsync(expenseFilter, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetSummary_WhenServiceThrowsArgumentException_PropagatesException()
        {
            var invalidFilter = new ExpenseFilterDto
            {
                From = new DateTime(2026, 6, 15),
                To = new DateTime(2026, 6, 1)
            };

            _expenseServiceMock
                .Setup(service => service.GetExpenseSummaryAsync(invalidFilter, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ArgumentException("The 'from' date cannot be later than the 'to' date."));

            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _expenseController.GetSummary(invalidFilter));

            Assert.Equal("The 'from' date cannot be later than the 'to' date.", exception.Message);
        }

        [Fact]
        public async Task Create_WhenRequestIsValid_ReturnsCreatedAtActionWithCreatedExpense()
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
                .Setup(service => service.CreateExpenseAsync(createExpenseRequest, It.IsAny<CancellationToken>()))
                .ReturnsAsync(createdExpense);

            var actionResult = await _expenseController.Create(createExpenseRequest);

            var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult);
            Assert.Equal(201, createdResult.StatusCode);
            Assert.Equal(nameof(ExpenseController.GetById), createdResult.ActionName);
            Assert.NotNull(createdResult.RouteValues);
            Assert.Equal(12, createdResult.RouteValues["expenseId"]);
            Assert.Same(createdExpense, createdResult.Value);
        }

        [Fact]
        public async Task Create_WhenServiceThrowsArgumentException_PropagatesException()
        {
            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 0,
                Description = "Coffee"
            };

            _expenseServiceMock
                .Setup(service => service.CreateExpenseAsync(createExpenseRequest, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ArgumentException("Amount must be greater than zero."));

            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _expenseController.Create(createExpenseRequest));

            Assert.Equal("Amount must be greater than zero.", exception.Message);
        }

        [Fact]
        public async Task GetById_WhenExpenseExists_ReturnsOkWithExpense()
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
                .Setup(service => service.GetExpenseByIdAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedExpense);

            var actionResult = await _expenseController.GetById(7);

            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            Assert.Same(expectedExpense, okResult.Value);
        }

        [Fact]
        public async Task GetById_WhenExpenseDoesNotExist_ReturnsNotFound()
        {
            _expenseServiceMock
                .Setup(service => service.GetExpenseByIdAsync(99, It.IsAny<CancellationToken>()))
                .ReturnsAsync((ExpenseDto?)null);

            var actionResult = await _expenseController.GetById(99);

            var notFoundResult = Assert.IsType<NotFoundResult>(actionResult);
            Assert.Equal(404, notFoundResult.StatusCode);
        }

        [Fact]
        public async Task Update_WhenRequestIsValid_ReturnsOkWithUpdatedExpense()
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
                .Setup(service => service.UpdateExpenseAsync(5, updateExpenseRequest, It.IsAny<CancellationToken>()))
                .ReturnsAsync(updatedExpense);

            var actionResult = await _expenseController.Update(5, updateExpenseRequest);

            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            Assert.Same(updatedExpense, okResult.Value);
        }

        [Fact]
        public async Task Update_WhenServiceThrowsKeyNotFoundException_PropagatesException()
        {
            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 30.00m,
                Description = "Dinner"
            };

            _expenseServiceMock
                .Setup(service => service.UpdateExpenseAsync(99, updateExpenseRequest, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new KeyNotFoundException("Expense with ID 99 not found."));

            var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _expenseController.Update(99, updateExpenseRequest));

            Assert.Equal("Expense with ID 99 not found.", exception.Message);
        }

        [Fact]
        public async Task Delete_WhenExpenseExists_ReturnsOk()
        {
            var actionResult = await _expenseController.Delete(3);

            var okResult = Assert.IsType<OkResult>(actionResult);
            Assert.Equal(200, okResult.StatusCode);
            _expenseServiceMock.Verify(service => service.DeleteExpenseByIdAsync(3, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Delete_WhenServiceThrowsKeyNotFoundException_PropagatesException()
        {
            _expenseServiceMock
                .Setup(service => service.DeleteExpenseByIdAsync(404, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new KeyNotFoundException("Expense with ID 404 not found."));

            var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _expenseController.Delete(404));

            Assert.Equal("Expense with ID 404 not found.", exception.Message);
        }

        [Fact]
        public async Task GetAll_ForwardsCancellationTokenToService()
        {
            using var cancellationTokenSource = new CancellationTokenSource();
            var cancellationToken = cancellationTokenSource.Token;
            var expenseFilter = new ExpenseFilterDto();

            _expenseServiceMock
                .Setup(service => service.GetExpenseHistoryAsync(expenseFilter, cancellationToken))
                .ReturnsAsync(new List<ExpenseDto>());

            var actionResult = await _expenseController.GetAll(expenseFilter, cancellationToken);

            Assert.IsType<OkObjectResult>(actionResult);
            _expenseServiceMock.Verify(
                service => service.GetExpenseHistoryAsync(expenseFilter, cancellationToken),
                Times.Once);
        }
    }
}
