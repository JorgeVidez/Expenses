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
        public async Task CreateExpenseAsync_WhenAmountIsZeroOrNegative_ThrowsArgumentException(decimal invalidAmount)
        {
            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = invalidAmount,
                Description = "Coffee",
                Category = "Food"
            };

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _expenseService.CreateExpenseAsync(createExpenseRequest));

            Assert.Equal("Amount must be greater than zero.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.AddExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateExpenseAsync_WhenDescriptionIsEmptyOrWhitespace_ThrowsArgumentException(string invalidDescription)
        {
            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 15.00m,
                Description = invalidDescription,
                Category = "Food"
            };

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _expenseService.CreateExpenseAsync(createExpenseRequest));

            Assert.Equal("Description cannot be empty.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.AddExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateExpenseAsync_WhenRequestHasCategory_SavesExpenseWithTrimmedCategoryAndReturnsDto()
        {
            Expense? capturedExpense = null;
            _expenseRepositoryMock
                .Setup(repository => repository.AddExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()))
                .Callback<Expense, CancellationToken>((expense, _) =>
                {
                    expense.Id = 10;
                    capturedExpense = expense;
                })
                .Returns(Task.CompletedTask);

            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 42.75m,
                Description = "Team lunch",
                Category = "  Food  "
            };

            var beforeCall = DateTime.Now;
            var createdExpense = await _expenseService.CreateExpenseAsync(createExpenseRequest);
            var afterCall = DateTime.Now;

            _expenseRepositoryMock.Verify(
                repository => repository.AddExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()),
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
        public async Task CreateExpenseAsync_WhenCategoryIsNullOrWhitespace_DefaultsToGeneral(string? emptyCategory)
        {
            Expense? capturedExpense = null;
            _expenseRepositoryMock
                .Setup(repository => repository.AddExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()))
                .Callback<Expense, CancellationToken>((expense, _) => capturedExpense = expense)
                .Returns(Task.CompletedTask);

            var createExpenseRequest = new CreateExpenseDto
            {
                Amount = 10.00m,
                Description = "Notebook",
                Category = emptyCategory
            };

            var createdExpense = await _expenseService.CreateExpenseAsync(createExpenseRequest);

            _expenseRepositoryMock.Verify(
                repository => repository.AddExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()),
                Times.Once);
            Assert.NotNull(capturedExpense);
            Assert.Equal("General", capturedExpense.Category);
            Assert.Equal("General", createdExpense.Category);
        }

        [Fact]
        public async Task GetExpenseHistoryAsync_WhenExpensesExist_ReturnsMappedExpenseDtosIncludingCategory()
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
                .Setup(repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(storedExpenses);

            var expenseHistory = (await _expenseService.GetExpenseHistoryAsync()).ToList();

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
        public async Task GetExpenseHistoryAsync_WhenNoExpensesExist_ReturnsEmptyCollection()
        {
            _expenseRepositoryMock
                .Setup(repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Expense>());

            var expenseHistory = await _expenseService.GetExpenseHistoryAsync();

            Assert.Empty(expenseHistory);
        }

        [Fact]
        public async Task GetExpenseHistoryAsync_WhenFilterHasNoActiveCriteria_CallsGetAllExpensesAsync()
        {
            var emptyFilter = new ExpenseFilterDto
            {
                Category = "   ",
                From = null,
                To = null
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Expense>());

            var expenseHistory = await _expenseService.GetExpenseHistoryAsync(emptyFilter);

            Assert.Empty(expenseHistory);
            _expenseRepositoryMock.Verify(
                repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
            _expenseRepositoryMock.Verify(
                repository => repository.GetFilteredExpensesAsync(
                    It.IsAny<string?>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetExpenseHistoryAsync_WhenFilterHasCategoryAndDateRange_TrimsCategoryAndCallsGetFilteredExpensesAsync()
        {
            var fromDate = new DateTime(2026, 5, 1);
            var toDate = new DateTime(2026, 5, 31);
            var recordedDate = new DateTime(2026, 5, 15, 13, 0, 0);
            var filteredExpenses = new List<Expense>
            {
                new Expense
                {
                    Id = 4,
                    Amount = 35.00m,
                    Description = "Lunch",
                    Date = recordedDate,
                    Category = "Food"
                }
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetFilteredExpensesAsync("Food", fromDate, toDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(filteredExpenses);

            var expenseFilter = new ExpenseFilterDto
            {
                Category = "  Food  ",
                From = fromDate,
                To = toDate
            };

            var expenseHistory = (await _expenseService.GetExpenseHistoryAsync(expenseFilter)).ToList();

            Assert.Single(expenseHistory);
            Assert.Equal(4, expenseHistory[0].Id);
            Assert.Equal(35.00m, expenseHistory[0].Amount);
            Assert.Equal("Lunch", expenseHistory[0].Description);
            Assert.Equal(recordedDate, expenseHistory[0].Date);
            Assert.Equal("Food", expenseHistory[0].Category);
            _expenseRepositoryMock.Verify(
                repository => repository.GetFilteredExpensesAsync("Food", fromDate, toDate, It.IsAny<CancellationToken>()),
                Times.Once);
            _expenseRepositoryMock.Verify(
                repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetExpenseHistoryAsync_WhenFromDateIsAfterToDate_ThrowsArgumentException()
        {
            var invalidFilter = new ExpenseFilterDto
            {
                From = new DateTime(2026, 5, 20),
                To = new DateTime(2026, 5, 10)
            };

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _expenseService.GetExpenseHistoryAsync(invalidFilter));

            Assert.Equal("The 'from' date cannot be later than the 'to' date.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()),
                Times.Never);
            _expenseRepositoryMock.Verify(
                repository => repository.GetFilteredExpensesAsync(
                    It.IsAny<string?>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetExpenseSummaryAsync_WhenExpensesExistAcrossCategories_GroupsCaseInsensitivelyAndOrdersByTotalDescending()
        {
            var storedExpenses = new List<Expense>
            {
                new Expense { Id = 1, Amount = 20.00m, Description = "Bus", Date = new DateTime(2026, 5, 1), Category = "Transport" },
                new Expense { Id = 2, Amount = 50.00m, Description = "Groceries", Date = new DateTime(2026, 5, 2), Category = "Food" },
                new Expense { Id = 3, Amount = 30.50m, Description = "Dinner", Date = new DateTime(2026, 5, 3), Category = "food" },
                new Expense { Id = 4, Amount = 10.00m, Description = "Cable", Date = new DateTime(2026, 5, 4), Category = "Bills" }
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(storedExpenses);

            var expenseSummary = await _expenseService.GetExpenseSummaryAsync();
            var categoriesByTotal = expenseSummary.ByCategory.ToList();

            Assert.Equal(110.50m, expenseSummary.TotalAmount);
            Assert.Equal(4, expenseSummary.TotalCount);
            Assert.Equal(3, categoriesByTotal.Count);

            Assert.Equal("Food", categoriesByTotal[0].Category);
            Assert.Equal(80.50m, categoriesByTotal[0].TotalAmount);
            Assert.Equal(2, categoriesByTotal[0].ExpenseCount);

            Assert.Equal("Transport", categoriesByTotal[1].Category);
            Assert.Equal(20.00m, categoriesByTotal[1].TotalAmount);
            Assert.Equal(1, categoriesByTotal[1].ExpenseCount);

            Assert.Equal("Bills", categoriesByTotal[2].Category);
            Assert.Equal(10.00m, categoriesByTotal[2].TotalAmount);
            Assert.Equal(1, categoriesByTotal[2].ExpenseCount);
        }

        [Fact]
        public async Task GetExpenseSummaryAsync_WhenCategoriesHaveEqualTotals_OrdersAlphabeticallyByCategory()
        {
            var storedExpenses = new List<Expense>
            {
                new Expense { Id = 1, Amount = 25.00m, Description = "Taxi", Date = new DateTime(2026, 5, 1), Category = "Transport" },
                new Expense { Id = 2, Amount = 25.00m, Description = "Electricity", Date = new DateTime(2026, 5, 2), Category = "Bills" }
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(storedExpenses);

            var expenseSummary = await _expenseService.GetExpenseSummaryAsync();
            var categoriesByTotal = expenseSummary.ByCategory.ToList();

            Assert.Equal(2, categoriesByTotal.Count);
            Assert.Equal("Bills", categoriesByTotal[0].Category);
            Assert.Equal("Transport", categoriesByTotal[1].Category);
        }

        [Fact]
        public async Task GetExpenseSummaryAsync_WhenNoExpensesExist_ReturnsZeroTotalsAndEmptyCategories()
        {
            _expenseRepositoryMock
                .Setup(repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Expense>());

            var expenseSummary = await _expenseService.GetExpenseSummaryAsync();

            Assert.Equal(0m, expenseSummary.TotalAmount);
            Assert.Equal(0, expenseSummary.TotalCount);
            Assert.Empty(expenseSummary.ByCategory);
        }

        [Fact]
        public async Task GetExpenseSummaryAsync_WhenFilterIsActive_UsesFilteredExpenses()
        {
            var fromDate = new DateTime(2026, 6, 1);
            var toDate = new DateTime(2026, 6, 30);
            var filteredExpenses = new List<Expense>
            {
                new Expense { Id = 1, Amount = 40.00m, Description = "Lunch", Date = new DateTime(2026, 6, 5), Category = "Food" },
                new Expense { Id = 2, Amount = 15.00m, Description = "Snack", Date = new DateTime(2026, 6, 10), Category = "Food" }
            };

            _expenseRepositoryMock
                .Setup(repository => repository.GetFilteredExpensesAsync("Food", fromDate, toDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(filteredExpenses);

            var expenseFilter = new ExpenseFilterDto
            {
                Category = "  Food  ",
                From = fromDate,
                To = toDate
            };

            var expenseSummary = await _expenseService.GetExpenseSummaryAsync(expenseFilter);
            var categoriesByTotal = expenseSummary.ByCategory.ToList();

            Assert.Equal(55.00m, expenseSummary.TotalAmount);
            Assert.Equal(2, expenseSummary.TotalCount);
            Assert.Single(categoriesByTotal);
            Assert.Equal("Food", categoriesByTotal[0].Category);
            Assert.Equal(55.00m, categoriesByTotal[0].TotalAmount);
            Assert.Equal(2, categoriesByTotal[0].ExpenseCount);
            _expenseRepositoryMock.Verify(
                repository => repository.GetFilteredExpensesAsync("Food", fromDate, toDate, It.IsAny<CancellationToken>()),
                Times.Once);
            _expenseRepositoryMock.Verify(
                repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetExpenseSummaryAsync_WhenFromDateIsAfterToDate_ThrowsArgumentException()
        {
            var invalidFilter = new ExpenseFilterDto
            {
                From = new DateTime(2026, 6, 15),
                To = new DateTime(2026, 6, 1)
            };

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _expenseService.GetExpenseSummaryAsync(invalidFilter));

            Assert.Equal("The 'from' date cannot be later than the 'to' date.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.GetAllExpensesAsync(It.IsAny<CancellationToken>()),
                Times.Never);
            _expenseRepositoryMock.Verify(
                repository => repository.GetFilteredExpensesAsync(
                    It.IsAny<string?>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetExpenseByIdAsync_WhenExpenseExists_ReturnsMappedExpenseDto()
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
                .Setup(repository => repository.GetExpenseByIdAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync(storedExpense);

            var foundExpense = await _expenseService.GetExpenseByIdAsync(7);

            Assert.NotNull(foundExpense);
            Assert.Equal(7, foundExpense.Id);
            Assert.Equal(55.25m, foundExpense.Amount);
            Assert.Equal("Internet bill", foundExpense.Description);
            Assert.Equal(recordedDate, foundExpense.Date);
            Assert.Equal("Bills", foundExpense.Category);
        }

        [Fact]
        public async Task GetExpenseByIdAsync_WhenExpenseDoesNotExist_ReturnsNull()
        {
            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseByIdAsync(99, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Expense?)null);

            var foundExpense = await _expenseService.GetExpenseByIdAsync(99);

            Assert.Null(foundExpense);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public async Task UpdateExpenseAsync_WhenAmountIsZeroOrNegative_ThrowsArgumentException(decimal invalidAmount)
        {
            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = invalidAmount,
                Description = "Updated description",
                Category = "Food"
            };

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _expenseService.UpdateExpenseAsync(1, updateExpenseRequest));

            Assert.Equal("Amount must be greater than zero.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.GetExpenseByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task UpdateExpenseAsync_WhenDescriptionIsEmptyOrWhitespace_ThrowsArgumentException(string invalidDescription)
        {
            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 30.00m,
                Description = invalidDescription,
                Category = "Food"
            };

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _expenseService.UpdateExpenseAsync(1, updateExpenseRequest));

            Assert.Equal("Description cannot be empty.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateExpenseAsync_WhenExpenseDoesNotExist_ThrowsKeyNotFoundException()
        {
            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseByIdAsync(99, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Expense?)null);

            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 50.00m,
                Description = "Updated dinner",
                Category = "Food"
            };

            var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => _expenseService.UpdateExpenseAsync(99, updateExpenseRequest));

            Assert.Equal("Expense with ID 99 not found.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateExpenseAsync_WhenRequestIsValid_UpdatesFieldsPreservesDateAndReturnsDto()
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
                .Setup(repository => repository.GetExpenseByIdAsync(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingExpense);

            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 18.50m,
                Description = "Updated lunch",
                Category = "  Transport  "
            };

            var updatedExpense = await _expenseService.UpdateExpenseAsync(5, updateExpenseRequest);

            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpenseAsync(existingExpense, It.IsAny<CancellationToken>()),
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
        public async Task UpdateExpenseAsync_WhenCategoryIsNullOrWhitespace_DefaultsToGeneral(string? emptyCategory)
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
                .Setup(repository => repository.GetExpenseByIdAsync(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingExpense);

            var updateExpenseRequest = new UpdateExpenseDto
            {
                Amount = 25.00m,
                Description = "Updated lunch",
                Category = emptyCategory
            };

            var updatedExpense = await _expenseService.UpdateExpenseAsync(5, updateExpenseRequest);

            _expenseRepositoryMock.Verify(
                repository => repository.UpdateExpenseAsync(existingExpense, It.IsAny<CancellationToken>()),
                Times.Once);
            Assert.Equal("General", updatedExpense.Category);
            Assert.Equal(originalDate, updatedExpense.Date);
        }

        [Fact]
        public async Task DeleteExpenseByIdAsync_WhenExpenseExists_DeletesExpense()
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
                .Setup(repository => repository.GetExpenseByIdAsync(3, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingExpense);

            await _expenseService.DeleteExpenseByIdAsync(3);

            _expenseRepositoryMock.Verify(
                repository => repository.DeleteExpenseAsync(existingExpense, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task DeleteExpenseByIdAsync_WhenExpenseDoesNotExist_ThrowsKeyNotFoundException()
        {
            _expenseRepositoryMock
                .Setup(repository => repository.GetExpenseByIdAsync(404, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Expense?)null);

            var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => _expenseService.DeleteExpenseByIdAsync(404));

            Assert.Equal("Expense with ID 404 not found.", exception.Message);
            _expenseRepositoryMock.Verify(
                repository => repository.DeleteExpenseAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetExpenseHistoryAsync_ForwardsCancellationTokenToRepository()
        {
            using var cancellationTokenSource = new CancellationTokenSource();
            var cancellationToken = cancellationTokenSource.Token;

            _expenseRepositoryMock
                .Setup(repository => repository.GetAllExpensesAsync(cancellationToken))
                .ReturnsAsync(new List<Expense>());

            var expenseHistory = await _expenseService.GetExpenseHistoryAsync(null, cancellationToken);

            Assert.Empty(expenseHistory);
            _expenseRepositoryMock.Verify(
                repository => repository.GetAllExpensesAsync(cancellationToken),
                Times.Once);
        }
    }
}
