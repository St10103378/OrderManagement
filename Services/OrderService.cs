using Azure.Data.Tables;
using OrderManagementSystem.Models;

namespace OrderManagementSystem.Services
{
    public class OrderService
    {
        private readonly TableClient _tableClient;

        public OrderService(IConfiguration configuration)
        {
            string connectionString =
                configuration["AzureStorage:ConnectionString"];

            _tableClient = new TableClient(
                connectionString,
                "Orders"
            );

            _tableClient.CreateIfNotExists();
        }

        public async Task<List<Order>> GetOrdersAsync()
        {
            List<Order> orders = new List<Order>();

            await foreach (TableEntity entity in
                _tableClient.QueryAsync<TableEntity>())
            {
                Order order = new Order
                {
                    OrderId = entity.RowKey,

                    CustomerId =
                        entity.GetString("CustomerId") ?? "",

                    ProductId =
                        entity.GetString("ProductId") ?? "",

                    ProductName =
                        entity.GetString("ProductName") ?? "",

                    Quantity =
                        entity.GetInt32("Quantity") ?? 0,

                    Price =
                        (decimal)(
                            entity.GetDouble("Price") ?? 0
                        ),

                    TotalAmount =
                        (decimal)(
                            entity.GetDouble("TotalAmount") ?? 0
                        ),

                    Status =
                        entity.GetString("Status")
                        ?? "Pending",

                    DateCreated =
                        entity.GetDateTime("DateCreated")
                        ?? DateTime.MinValue
                };

                orders.Add(order);
            }

            return orders;
        }

        public async Task AddOrderAsync(Order order)
        {
            TableEntity entity = new TableEntity(
                "ORDER",
                order.OrderId
            );

            entity["CustomerId"] =
                order.CustomerId;

            entity["ProductId"] =
                order.ProductId;

            entity["ProductName"] =
                order.ProductName;

            entity["Quantity"] =
                order.Quantity;

            entity["Price"] =
                (double)order.Price;

            entity["TotalAmount"] =
                (double)order.TotalAmount;

            entity["Status"] =
                order.Status;

            entity["DateCreated"] =
                order.DateCreated;

            await _tableClient.AddEntityAsync(entity);
        }

        public async Task UpdateOrderStatusAsync(
            string orderId,
            string status)
        {
            TableEntity entity =
                await _tableClient.GetEntityAsync<TableEntity>(
                    "ORDER",
                    orderId);

            entity["Status"] = status;

            await _tableClient.UpdateEntityAsync(
                entity,
                entity.ETag);
        }
        public async Task UpdateOrderAsync(Order order)
        {
            TableEntity entity =
                new TableEntity(
                    "ORDER",
                    order.OrderId)
                {
                    ["CustomerId"] =
                        order.CustomerId,

                    ["ProductId"] =
                        order.ProductId,

                    ["ProductName"] =
                        order.ProductName,

                    ["Quantity"] =
                        order.Quantity,

                    ["Price"] =
                        (double)order.Price,

                    ["TotalAmount"] =
                        (double)order.TotalAmount,

                    ["Status"] =
                        order.Status,

                };

            await _tableClient.UpsertEntityAsync(
                entity,
                TableUpdateMode.Replace);
        }
        public async Task DeleteOrderAsync(string orderId)
        {
            await _tableClient.DeleteEntityAsync(
                "ORDER",
                orderId);
        }
        public async Task<Order?> GetOrderAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            try
            {
                TableEntity entity =
                    await _tableClient.GetEntityAsync<TableEntity>(
                        "ORDER",
                        id);

                return new Order
                {
                    OrderId = entity.RowKey,

                    CustomerId =
                        entity.GetString("CustomerId") ?? "",

                    ProductId =
                        entity.GetString("ProductId") ?? "",

                    ProductName =
                        entity.GetString("ProductName") ?? "",

                    Quantity =
                        entity.GetInt32("Quantity") ?? 0,

                    Price =
                        (decimal)(entity.GetDouble("Price") ?? 0),

                    TotalAmount =
                        (decimal)(entity.GetDouble("TotalAmount") ?? 0),

                    Status =
                        entity.GetString("Status") ?? "Pending",

                    DateCreated =
                        entity.GetDateTime("DateCreated")
                            ?? DateTime.UtcNow
                };
            }
            catch (Azure.RequestFailedException ex)
                when (ex.Status == 404)
            {
                return null;
            }
        }
    }
}
 
