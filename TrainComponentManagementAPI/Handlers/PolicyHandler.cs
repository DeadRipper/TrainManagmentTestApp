using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Retry;

namespace TrainComponentManagementAPI.Handlers
{
    //class with policy for retry
    public static class PolicyHandler
    {
        //set limit to some value
        private static int failCountLimit = 3;
        //set retry timeout between attempts as 300 msec
        private static int retryTimeoutMsec = 300;

        // SQL Server error numbers that indicate a transient failure (timeouts, dropped connections,
        // deadlock victim, Azure SQL throttling / failover). Anything else is a real error and must not be retried.
        private static readonly HashSet<int> TransientSqlErrors = new()
        {
            -2, 20, 64, 233, 1205, 4060, 10053, 10054, 10060,
            40143, 40197, 40501, 40613, 49918, 49919, 49920
        };

        /// <summary>
        /// Retry mechanism for DB. Retries only transient failures; other exceptions
        /// (validation, constraint violations, concurrency conflicts, bugs) propagate immediately.
        /// </summary>
        /// <param name="logMessage">set name of func was called</param>
        /// <param name="logger">instance of logger</param>
        /// <returns>retry policy; after the limit is exhausted the last exception is rethrown</returns>
        public static AsyncRetryPolicy GetDbRetryPolicy(string logMessage, ILogger logger)
        {
            return Policy
                .Handle<Exception>(IsTransient)
                .WaitAndRetryAsync(
                    failCountLimit,
                    attempt => TimeSpan.FromMilliseconds(retryTimeoutMsec * attempt), // linear backoff: 300, 600, 900 ms
                    (exception, delay, attempt, _) =>
                        logger.LogWarning(exception,
                            "{Operation}. Transient DB error, attempt {Attempt}/{Limit}, retrying in {Delay} ms.",
                            logMessage, attempt, failCountLimit, delay.TotalMilliseconds));
        }

        /// <summary>
        /// True when the exception (or one of its inner exceptions) is a transient DB/connectivity failure.
        /// </summary>
        public static bool IsTransient(Exception? ex)
        {
            return ex switch
            {
                null => false,
                // optimistic concurrency conflict: retrying the same command cannot succeed
                DbUpdateConcurrencyException => false,
                TimeoutException => true,
                SqlException sql => sql.Errors.Cast<SqlError>().Any(e => TransientSqlErrors.Contains(e.Number)),
                _ => IsTransient(ex.InnerException)
            };
        }
    }
}