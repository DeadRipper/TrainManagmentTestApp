using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using TrainComponentManagementAPI.Handlers;

namespace TrainTests.DB
{
    public class PolicyHandlerTests
    {
        [Test]
        public void IsTransient_TimeoutException_ReturnsTrue()
        {
            Assert.That(PolicyHandler.IsTransient(new TimeoutException()), Is.True);
        }

        [Test]
        public void IsTransient_WrappedTimeout_ReturnsTrue()
        {
            var ex = new DbUpdateException("save failed", new TimeoutException());
            Assert.That(PolicyHandler.IsTransient(ex), Is.True);
        }

        [Test]
        public void IsTransient_ConcurrencyConflict_ReturnsFalse()
        {
            Assert.That(PolicyHandler.IsTransient(new DbUpdateConcurrencyException()), Is.False);
        }

        [Test]
        public void IsTransient_GenericException_ReturnsFalse()
        {
            Assert.That(PolicyHandler.IsTransient(new InvalidOperationException()), Is.False);
        }

        [Test]
        public void Policy_DoesNotRetryNonTransientException()
        {
            var policy = PolicyHandler.GetDbRetryPolicy("test", NullLogger.Instance);
            var calls = 0;

            Assert.ThrowsAsync<InvalidOperationException>(() => policy.ExecuteAsync(() =>
            {
                calls++;
                throw new InvalidOperationException("bug, not a DB blip");
            }));

            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public async Task Policy_RetriesTransientExceptionUntilSuccess()
        {
            var policy = PolicyHandler.GetDbRetryPolicy("test", NullLogger.Instance);
            var calls = 0;

            var result = await policy.ExecuteAsync(() =>
            {
                calls++;
                if (calls < 2) throw new TimeoutException();
                return Task.FromResult(42);
            });

            Assert.That(result, Is.EqualTo(42));
            Assert.That(calls, Is.EqualTo(2));
        }
    }
}
