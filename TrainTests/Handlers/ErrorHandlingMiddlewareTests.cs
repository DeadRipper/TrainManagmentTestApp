using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using TrainComponentManagementAPI.Handlers;

namespace TrainTests.Handlers
{
    public class ErrorHandlingMiddlewareTests
    {
        private static async Task<(int Status, string Body)> RunAsync(Exception toThrow, Mock<ILogger<ErrorHandlingMiddleware>> logger)
        {
            var middleware = new ErrorHandlingMiddleware(_ => throw toThrow, logger.Object);
            var context = new DefaultHttpContext();
            context.TraceIdentifier = "trace-123";
            context.Response.Body = new MemoryStream();

            await middleware.Invoke(context);

            context.Response.Body.Seek(0, SeekOrigin.Begin);
            var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
            return (context.Response.StatusCode, body);
        }

        [Test]
        public async Task Invoke_UnhandledException_DoesNotLeakInternalDetailsToClient()
        {
            var exception = new InvalidOperationException(
                "Cannot open table dbo.Components",
                new Exception("Server=prod-sql;Password=hunter2"));

            var (status, body) = await RunAsync(exception, new Mock<ILogger<ErrorHandlingMiddleware>>());

            Assert.That(status, Is.EqualTo(500));
            Assert.That(body, Does.Not.Contain("dbo.Components"));
            Assert.That(body, Does.Not.Contain("hunter2"));
            Assert.That(body, Does.Contain("trace-123"));
        }

        [Test]
        public async Task Invoke_UnhandledException_IsLoggedAsError()
        {
            var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();

            await RunAsync(new InvalidOperationException("boom"), logger);

            logger.Verify(l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
    }
}
