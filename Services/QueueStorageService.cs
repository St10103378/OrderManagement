using OrderManagementSystem.Models;
using System.Text.Json;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;

namespace OrderManagementSystem.Services
{
    public class QueueStorageService
    {
        private readonly QueueClient _queueClient;

        public QueueStorageService(
            IConfiguration configuration)
        {
            string connectionString =
                configuration["AzureStorage:ConnectionString"];

            _queueClient = new QueueClient(
                connectionString,
                "order-processing"
            );

            _queueClient.CreateIfNotExists();
        }

        public async Task AddOrderToQueueAsync(
            OrderQueueMessage order)
        {
            string message =
                JsonSerializer.Serialize(order);

            await _queueClient.SendMessageAsync(
                message);
        }

        public async Task<QueueMessage?> GetNextOrderAsync()
        {
            var response =
                await _queueClient.ReceiveMessageAsync();

            if (response.Value == null)
            {
                return null;
            }

            return response.Value;
        }
        public async Task<List<string>> GetQueueMessagesAsync()
        {
            List<string> messages = new List<string>();

            QueueMessage[] queueMessages =
                await _queueClient.ReceiveMessagesAsync(
                    maxMessages: 32);

            foreach (QueueMessage message in queueMessages)
            {
                messages.Add(message.MessageText);
            }

            return messages;
        }
        public async Task DeleteMessageAsync(
            QueueMessage message)
        {
            await _queueClient.DeleteMessageAsync(
                message.MessageId,
                message.PopReceipt);
        }
    }
}
