using Moq;
using Project.Application.DTOs.Requests;
using Project.Application.DTOs.Responses;
using Project.Application.Interfaces;
using Project.Application.Services;
using Project.Domain.Entities;

namespace Project.Tests.Services
{
    public class ExpenseServiceTests
    {
        private readonly Mock<IExpenseRepository> _expenseRepositoryMock;
        private readonly ExpenseService _expenseService;

        public ExpenseServiceTests()
        {
            _expenseRepositoryMock = new Mock<IExpenseRepository>();
            _expenseService = new ExpenseService(_expenseRepositoryMock.Object);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-25.50)]
        public void CreateExpense_WhenAmountIsZeroOrNegative_ThrowsArgumentException(decimal invalidAmount)
        {
            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = invalidAmount,
                Description = "Coffee",
                Category = "Food"
            };

            var exception = Assert.Throws<ArgumentException>(() => _expenseService.CreateExpense(createExpenseRequest));

            Assert.Equal("Amount must be greater than zero.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.AddExpense(It.IsAny<Expense>()),
                Times.Never);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void CreateExpense_WhenDescriptionIsEmptyOrWhitespace_ThrowsArgumentException(string invalidDescription)
        {
            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 15.00m,
                Description = invalidDescription,
                Category = "Food"
            };

            var exception = Assert.Throws<ArgumentException>(() => _expenseService.CreateExpense(createExpenseRequest));

            Assert.Equal("Description cannot be empty.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.AddExpense(It.IsAny<Expense>()),
                Times.Never);
        }

        [Fact]
        public void CreateExpense_WhenRequestHasCategory_SavesExpenseWithTrimmedCategoryAndReturnsDto()
        {
            Expense? capturedExpense = null;
            _expenseRepositoryMock
                .Setup(repository => repository.AddExpense(It.IsAny<Expense>()))
                .Callback<Expense>(expense =>
                {
                    expense.Id = 10;
                    capturedExpense = expense;
                });

            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 42.75m,
                Description = "Team lunch",
                Category = "  Food  "
            };

            var beforeCall = DateTime.Now;
            var createdExpense = _expenseService.CreateExpense(createExpenseRequest);
            var afterCall = DateTime.Now;

            _expenseRepositoryMock.Verify(
                repository => repository.AddExpense(It.IsAny<Expense>()),
                Times.Once);
            Assert.NotNull(capturedExpense);
            Assert.Equal(42.75m, capturedExpense.Amount);
            Assert.Equal("Team lunch", capturedExpense.Description);
            Assert.Equal("Food", capturedExpense.Category);
            Assert.InRange(capturedExpense.Date, beforeCall, afterCall);

            Assert.Equal(10, createdExpense.Id);
            Assert.Equal(42.75m, createdExpense.Amount);
            Assert.Equal("Team lunch", createdExpense.Description);
            Assert.Equal("Food", createdExpense.Category);
            Assert.Equal(capturedExpense.Date, createdExpense.Date);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void CreateExpense_WhenCategoryIsNullOrWhitespace_DefaultsToGeneral(string? emptyCategory)
        {
            Expense? capturedExpense = null;
            _expenseRepositoryMock
                .Setup(repository => repository.AddExpense(It.IsAny<Expense>()))
                .Callback<Expense>(expense => capturedExpense = expense);

            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 10.00m,
                Description = "Notebook",
                Category = emptyCategory
            };

            var createdExpense = _expenseService.CreateExpense(createExpenseRequest);

            _expenseRepositoryMock.Verify(
                repository => repository.AddExpense(It.IsAny<Expense>()),
                Times.Once);
            Assert.NotNull(capturedExpense);
            Assert.Equal("General", capturedExpense.Category);
            Assert.Equal("General", createdExpense.Category);
        }

        [Fact]
        public void GetExpenseHistory_WhenExpensesExist_ReturnsMappedExpenseDtosIncludingCategory()
        {
            var firstDate = new DateTime(2026, 5, 10, 12, 0, 0);
            var secondDate = new DateTime(2026, 5, 11, 18, 30, 0);
            var storedExpenses = new List<Expense>
            {
                new Expense
                {
                    Id = 1,
                    Amount = 20.50m,
                    Description = "Bus ticket",
                    Date = firstDate,
                    Category = "Transport"
                },
                new Expense
                {
                    Id = 2,
                    Amount = 99.99m,
                    Description = "Groceries",
                    Date = secondDate,
                    Category = "Food"
                }
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetAllExpenses())
                .Returns(storedExpenses);

            var expenseHistory = _expenseService.GetExpenseHistory().ToList();

            Assert.Equal(2, expenseHistory.Count);
            Assert.Equal(1, expenseHistory[0].Id);
            Assert.Equal(20.50m, expenseHistory[0].Amount);
            Assert.Equal("Bus ticket", expenseHistory[0].Description);
            Assert.Equal(firstDate, expenseHistory[0].Date);
            Assert.Equal("Transport", expenseHistory[0].Category);

            Assert.Equal(2, expenseHistory[1].Id);
            Assert.Equal(99.99m, expenseHistory[1].Amount);
            Assert.Equal("Groceries", expenseHistory[1].Description);
            Assert.Equal(secondDate, expenseHistory[1].Date);
            Assert.Equal("Food", expenseHistory[1].Category);
        }

        [Fact]
        public void GetExpenseHistory_WhenNoExpensesExist_ReturnsEmptyCollection()
        {
            _expenseRepositoryMock
                .Setup(repository => repository.GetAllExpenses())
                .Returns(new List<Expense>());

            var expenseHistory = _expenseService.GetExpenseHistory();

            Assert.Empty(expenseHistory);
        }

        [Fact]
        public void GetExpenseById_WhenExpenseExists_ReturnsMappedExpenseDto()
        {
            var recordedDate = new DateTime(2026, 6, 1, 9, 15, 0);
            var storedExpense = new Expense
            {
                Id = 7,
                Amount = 55.25m,
                Description = "Internet bill",
                Date = recordedDate,
                Category = "Bills"
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseById(7))
                .Returns(storedExpense);

            var foundExpense = _expenseService.GetExpenseById(7);

            Assert.NotNull(foundExpense);
            Assert.Equal(7, foundExpense.Id);
            Assert.Equal(55.25m, foundExpense.Amount);
            Assert.Equal("Internet bill", foundExpense.Description);
            Assert.Equal(recordedDate, foundExpense.Date);
            Assert.Equal("Bills", foundExpense.Category);
        }

        [Fact]
        public void GetExpenseById_WhenExpenseDoesNotExist_ReturnsNull()
        {
            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseById(99))
                .Returns((Expense?)null);

            var foundExpense = _expenseService.GetExpenseById(99);

            Assert.Null(foundExpense);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void UpdateExpense_WhenAmountIsZeroOrNegative_ThrowsArgumentException(decimal invalidAmount)
        {
            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = invalidAmount,
                Description = "Updated description",
                Category = "Food"
            };

            var exception = Assert.Throws<ArgumentException>(() => _expenseService.UpdateExpense(1, updateExpenseRequest));

            Assert.Equal("Amount must be greater than zero.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.GetExpenseById(It.IsAny<int>()),
                Times.Never);
            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpense(It.IsAny<Expense>()),
                Times.Never);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void UpdateExpense_WhenDescriptionIsEmptyOrWhitespace_ThrowsArgumentException(string invalidDescription)
        {
            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 30.00m,
                Description = invalidDescription,
                Category = "Food"
            };

            var exception = Assert.Throws<ArgumentException>(() => _expenseService.UpdateExpense(1, updateExpenseRequest));

            Assert.Equal("Description cannot be empty.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpense(It.IsAny<Expense>()),
                Times.Never);
        }

        [Fact]
        public void UpdateExpense_WhenExpenseDoesNotExist_ThrowsKeyNotFoundException()
        {
            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseById(99))
                .Returns((Expense?)null);

            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 50.00m,
                Description = "Updated dinner",
                Category = "Food"
            };

            var exception = Assert.Throws<KeyNotFoundException>(() => _expenseService.UpdateExpense(99, updateExpenseRequest));

            Assert.Equal("Expense with ID 99 not found.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpense(It.IsAny<Expense>()),
                Times.Never);
        }

        [Fact]
        public void UpdateExpense_WhenRequestIsValid_UpdatesFieldsPreservesDateAndReturnsDto()
        {
            var originalDate = new DateTime(2026, 4, 20, 14, 0, 0);
            var existingExpense = new Expense
            {
                Id = 5,
                Amount = 12.00m,
                Description = "Old lunch",
                Date = originalDate,
                Category = "General"
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseById(5))
                .Returns(existingExpense);

            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 18.50m,
                Description = "Updated lunch",
                Category = "  Transport  "
            };

            var updatedExpense = _expenseService.UpdateExpense(5, updateExpenseRequest);

            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpense(existingExpense),
                Times.Once);
            Assert.Equal(5, updatedExpense.Id);
            Assert.Equal(18.50m, updatedExpense.Amount);
            Assert.Equal("Updated lunch", updatedExpense.Description);
            Assert.Equal(originalDate, updatedExpense.Date);
            Assert.Equal("Transport", updatedExpense.Category);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void UpdateExpense_WhenCategoryIsNullOrWhitespace_DefaultsToGeneral(string? emptyCategory)
        {
            var originalDate = new DateTime(2026, 4, 20, 14, 0, 0);
            var existingExpense = new Expense
            {
                Id = 5,
                Amount = 12.00m,
                Description = "Old lunch",
                Date = originalDate,
                Category = "Food"
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseById(5))
                .Returns(existingExpense);

            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 25.00m,
                Description = "Updated lunch",
                Category = emptyCategory
            };

            var updatedExpense = _expenseService.UpdateExpense(5, updateExpenseRequest);

            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpense(existingExpense),
                Times.Once);
            Assert.Equal("General", updatedExpense.Category);
            Assert.Equal(originalDate, updatedExpense.Date);
        }

        [Fact]
        public void DeleteExpenseById_WhenExpenseExists_DeletesExpense()
        {
            var existingExpense = new Expense
            {
                Id = 3,
                Amount = 15.00m,
                Description = "Snack",
                Date = new DateTime(2026, 5, 1),
                Category = "Food"
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseById(3))
                .Returns(existingExpense);

            _expenseService.DeleteExpenseById(3);

            _expenseRepositoryMock.Verify(
                repository => repository.DeleteExpense(existingExpense),
                Times.Once);
        }

        [Fact]
        public void DeleteExpenseById_WhenExpenseDoesNotExist_ThrowsKeyNotFoundException()
        {
            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseById(404))
                .Returns((Expense?)null);

            var exception = Assert.Throws<KeyNotFoundException>(() => _expenseService.DeleteExpenseById(404));

            Assert.Equal("Expense with ID 404 not found.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.DeleteExpense(It.IsAny<Expense>()),
                Times.Never);
        }
    }
}
