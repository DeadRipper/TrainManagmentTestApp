using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Polly;
using TrainComponentManagementAPI.Controllers;
using TrainComponentManagementAPI.Handlers;
using TrainComponentManagementAPI.TrainManagmentDB;
using TrainComponentManagementAPI.TrainManagmentDTO;
using TrainComponentManagementAPI.TrainManagmentWorker;
using TrainTests.DB;

namespace TrainTests.ControllerTests
{
    public class SaveFailureTests
    {
        [Test]
        public async Task AssignQuantity_WhenSaveFails_Returns500()
        {
            var context = DbContextHelper.GetInMemoryDbContext();
            var component = new TrainComponent
            {
                Id = 31,
                Name = "Wheel",
                UniqueNumber = "WHL101",
                CanAssignQuantity = "Yes",
                Quantity = 100
            };

            var service = new Mock<ITrainManagmentService>();
            service.Setup(x => x.FindComponent(context, 31)).ReturnsAsync(component);
            service.Setup(x => x.CheckIfComponentIsNotEmpty(31, component)).ReturnsAsync(true);
            service.Setup(x => x.SavedContextInDB(context)).ReturnsAsync(false);

            var result = await new ComponentsController(context, service.Object)
                .AssignQuantity(31, new AssignQuantity { Quantity = 5 });

            var objectResult = result as ObjectResult;
            Assert.That(objectResult, Is.Not.Null);
            Assert.That(objectResult!.StatusCode, Is.EqualTo(500));
            context.Dispose();
        }

        [Test]
        public async Task UpdateComponent_WhenSaveFails_ReturnsNull()
        {
            var options = new DbContextOptionsBuilder<TrainDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            // SaveChangesAsync always throws, so every retry fails
            var context = new RetryTestDbContext(options, failLimit: 100);
            context.Database.EnsureCreated();
            context.Components.Add(new TrainComponent
            {
                Id = 31,
                Name = "Wheel",
                UniqueNumber = "WHL101",
                CanAssignQuantity = "Yes",
                Quantity = 100
            });
            context.SaveChanges(); // synchronous save is not overridden, used only to seed

            var retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(2, _ => TimeSpan.FromMilliseconds(1));
            var policyHandler = new Mock<IPolicyHandler>();
            policyHandler
                .Setup(x => x.GetDbRetryPolicy(It.IsAny<string>(), It.IsAny<ILogger<TrainManagmentService>>()))
                .Returns(retryPolicy);
            var service = new TrainManagmentService(policyHandler.Object, new Mock<ILogger<TrainManagmentService>>().Object);

            var result = await service.UpdateComponent(context, new TrainComponent
            {
                Id = 31,
                Name = "Wheel v2",
                UniqueNumber = "WHL102",
                CanAssignQuantity = "Yes",
                Quantity = 50
            });

            Assert.That(result, Is.Null);
            context.Dispose();
        }
    }
}
