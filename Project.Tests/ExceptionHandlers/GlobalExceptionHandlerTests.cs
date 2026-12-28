using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using Project.Api.ExceptionHandlers;

namespace Project.Tests.ExceptionHandlers
{
    public class GlobalExceptionHandlerTests
    {
        private readonly Mock<IProblemDetailsService> _problemDetailsServiceMock;
        private readonly Mock<ILogger<GlobalExceptionHandler>> _loggerMock;
        private readonly GlobalExceptionHandler _exceptionHandler;

        public GlobalExceptionHandlerTests()
        {
            _problemDetailsServiceMock = new Mock<IProblemDetailsService>();
            _loggerMock = new Mock<ILogger<GlobalExceptionHandler>>();
            _exceptionHandler = new GlobalExceptionHandler(
                _problemDetailsServiceMock.Object,
                _loggerMock.Object);
        }

        [Fact]
        public async Task TryHandleAsync_WhenArgumentExceptionIsThrown_SetsBadRequestAndWritesProblemDetails()
        {
            var httpContext = CreateHttpContext("POST", "/api/Expense");
            var exception = new ArgumentException("Amount must be greater than zero.");
            ProblemDetailsContext? capturedContext = null;

            _problemDetailsServiceMock
                .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
                .Callback<ProblemDetailsContext>(context => capturedContext = context)
                .ReturnsAsync(true);

            var handled = await _exceptionHandler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            Assert.True(handled);
            Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
            Assert.NotNull(capturedContext);
            Assert.Same(httpContext, capturedContext.HttpContext);
            Assert.Same(exception, capturedContext.Exception);
            Assert.Equal(StatusCodes.Status400BadRequest, capturedContext.ProblemDetails.Status);
            Assert.Equal("Bad Request", capturedContext.ProblemDetails.Title);
            Assert.Equal("Amount must be greater than zero.", capturedContext.ProblemDetails.Detail);
            Assert.Equal("/api/Expense", capturedContext.ProblemDetails.Instance);
            VerifyLogLevelCalled(LogLevel.Warning, exception);
        }

        [Fact]
        public async Task TryHandleAsync_WhenArgumentNullExceptionIsThrown_SetsBadRequestAndWritesProblemDetails()
        {
            var httpContext = CreateHttpContext("PUT", "/api/Expense/5");
            var exception = new ArgumentNullException("updateExpenseRequest", "Request body is required.");
            ProblemDetailsContext? capturedContext = null;

            _problemDetailsServiceMock
                .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
                .Callback<ProblemDetailsContext>(context => capturedContext = context)
                .ReturnsAsync(true);

            var handled = await _exceptionHandler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            Assert.True(handled);
            Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
            Assert.NotNull(capturedContext);
            Assert.Equal(StatusCodes.Status400BadRequest, capturedContext.ProblemDetails.Status);
            Assert.Equal("Bad Request", capturedContext.ProblemDetails.Title);
            Assert.Equal(exception.Message, capturedContext.ProblemDetails.Detail);
            Assert.Equal("/api/Expense/5", capturedContext.ProblemDetails.Instance);
            VerifyLogLevelCalled(LogLevel.Warning, exception);
        }

        [Fact]
        public async Task TryHandleAsync_WhenKeyNotFoundExceptionIsThrown_SetsNotFoundAndWritesProblemDetails()
        {
            var httpContext = CreateHttpContext("DELETE", "/api/Expense/99");
            var exception = new KeyNotFoundException("Expense with ID 99 not found.");
            ProblemDetailsContext? capturedContext = null;

            _problemDetailsServiceMock
                .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
                .Callback<ProblemDetailsContext>(context => capturedContext = context)
                .ReturnsAsync(true);

            var handled = await _exceptionHandler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            Assert.True(handled);
            Assert.Equal(StatusCodes.Status404NotFound, httpContext.Response.StatusCode);
            Assert.NotNull(capturedContext);
            Assert.Same(httpContext, capturedContext.HttpContext);
            Assert.Same(exception, capturedContext.Exception);
            Assert.Equal(StatusCodes.Status404NotFound, capturedContext.ProblemDetails.Status);
            Assert.Equal("Not Found", capturedContext.ProblemDetails.Title);
            Assert.Equal("Expense with ID 99 not found.", capturedContext.ProblemDetails.Detail);
            Assert.Equal("/api/Expense/99", capturedContext.ProblemDetails.Instance);
            VerifyLogLevelCalled(LogLevel.Warning, exception);
        }

        [Fact]
        public async Task TryHandleAsync_WhenUnexpectedExceptionIsThrown_SetsInternalServerErrorWithGenericDetail()
        {
            var httpContext = CreateHttpContext("GET", "/api/Expense");
            var exception = new InvalidOperationException("SQLite connection failed with sensitive info.");
            ProblemDetailsContext? capturedContext = null;

            _problemDetailsServiceMock
                .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
                .Callback<ProblemDetailsContext>(context => capturedContext = context)
                .ReturnsAsync(true);

            var handled = await _exceptionHandler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            Assert.True(handled);
            Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
            Assert.NotNull(capturedContext);
            Assert.Same(httpContext, capturedContext.HttpContext);
            Assert.Same(exception, capturedContext.Exception);
            Assert.Equal(StatusCodes.Status500InternalServerError, capturedContext.ProblemDetails.Status);
            Assert.Equal("Internal Server Error", capturedContext.ProblemDetails.Title);
            Assert.Equal(
                "An unexpected error occurred while processing the request.",
                capturedContext.ProblemDetails.Detail);
            Assert.DoesNotContain("sensitive info", capturedContext.ProblemDetails.Detail);
            Assert.Equal("/api/Expense", capturedContext.ProblemDetails.Instance);
            VerifyLogLevelCalled(LogLevel.Error, exception);
        }

        [Fact]
        public async Task TryHandleAsync_WhenProblemDetailsServiceReturnsFalse_ReturnsFalse()
        {
            var httpContext = CreateHttpContext("GET", "/api/Expense");
            var exception = new Exception("Unexpected failure");

            _problemDetailsServiceMock
                .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
                .ReturnsAsync(false);

            var handled = await _exceptionHandler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            Assert.False(handled);
            Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        }

        private static DefaultHttpContext CreateHttpContext(string method, string path)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Method = method;
            httpContext.Request.Path = path;
            return httpContext;
        }

        private void VerifyLogLevelCalled(LogLevel expectedLogLevel, Exception expectedException)
        {
            _loggerMock.Verify(
                logger => logger.Log(
                    expectedLogLevel,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) => true),
                    expectedException,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
    }
}
