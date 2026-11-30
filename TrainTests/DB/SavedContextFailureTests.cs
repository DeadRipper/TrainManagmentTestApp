using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Polly;
using TrainComponentManagementAPI.Handlers;
using TrainComponentManagementAPI.TrainManagmentDB;
using TrainComponentManagementAPI.TrainManagmentWorker;

namespace TrainTests.DB
{
    public class SavedContextFailureTests
    {
        [Test]
        public async Task SavedContextInDB_AllRetriesFail_ReturnsFalse()
        {
            var options = new DbContextOptionsBuilder<TrainDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(2, _ => TimeSpan.FromMilliseconds(1));

            var policyHandler = new Mock<IPolicyHandler>();
            policyHandler
                .Setup(x => x.GetDbRetryPolicy(It.IsAny<string>(), It.IsAny<ILogger<TrainManagmentService>>()))
                .Returns(retryPolicy);

            // fails more times than the policy retries
            var context = new RetryTestDbContext(options, failLimit: 10);
            var service = new TrainManagmentService(policyHandler.Object, new Mock<ILogger<TrainManagmentService>>().Object);

            var result = await service.SavedContextInDB(context);

            Assert.That(result, Is.False);
        }
    }
}
