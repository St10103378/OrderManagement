using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text;

namespace OrderManagementSystem.Functions
{
    public class TransactionQueue
    {
        private readonly QueueClient _queue;
        private readonly ILogger<TransactionQueue> _logger;

        public TransactionQueue(IConfiguration config, ILogger<TransactionQueue> logger)
        {
            string conn = config["AzureStorage:ConnectionString"]
                          ?? Environment.GetEnvironmentVariable("AzureWebJobsStorage");
            _queue = new QueueClient(conn, "transaction-queue-poison");
            _queue.CreateIfNotExists();
            _logger = logger;
        }

        // WRITE
        [Function("WriteTransactionToQueue")]
        public async Task<HttpResponseData> Write(
      [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();

            await _queue.SendMessageAsync(body);

            _logger.LogInformation("Transaction written to queue");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync(
                "Transaction successfully written to the queue");

            return response;
        }

        // GET / PEEK messages
        [Function("GetQueueMessages")]
        public async Task<HttpResponseData> GetMessages(
    [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
        {
            var messages = new List<string>();

            PeekedMessage[] peeked =
                (await _queue.PeekMessagesAsync(maxMessages: 10)).Value;

            foreach (var msg in peeked)
            {
                messages.Add(msg.MessageText);
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(messages);

            return response;
        }

        // Queue Trigger (automatic read)
        [Function("ReadTransactionFromQueue")]
        public void Read(
      [QueueTrigger("transaction-queue", Connection = "AzureWebJobsStorage")] string message,
      FunctionContext context)
        {
            _logger.LogInformation(
                $"Transaction read from queue: {message}");
        }
    }
}