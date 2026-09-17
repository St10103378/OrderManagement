using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OrderManagementSystem.Functions.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace OrderManagementSystem.Functions.Functions
{
    public class StoreOrderInTable
    {
        private readonly TableClient _tableClient;
        private readonly ILogger<StoreOrderInTable> _logger;

        public StoreOrderInTable(IConfiguration config, ILogger<StoreOrderInTable> logger)
        {
            string conn = config["AzureStorage:ConnectionString"]
                          ?? Environment.GetEnvironmentVariable("AzureWebJobsStorage");

            _tableClient = new TableClient(conn, "Orders");
            _tableClient.CreateIfNotExists();
            _logger = logger;
        }

        // =========================
        // CREATE (POST)
        // =========================
        [Function("StoreOrderInTable")]
        public async Task<HttpResponseData> Create(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var customer = JsonSerializer.Deserialize<Orders>(body);

            if (customer == null)
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid order data");
                return bad;
            }

            var entity = new TableEntity("ORDER", Guid.NewGuid().ToString())
            {
                ["CustomerId"] = customer.CustomerId,
                ["ProductId"] = customer.ProductId ,
                ["ProductName"] = customer.ProductName,
                ["Quantity"] = (int)(customer.Quantity),
                ["Price"] = (double)(customer.Price),
                ["TotalAmount"] = (double)(customer.TotalAmount),
                ["Status"] = customer.Status,
                ["DateCreated"] = customer.DateCreated

            };

            await _tableClient.AddEntityAsync(entity);
            _logger.LogInformation($"Order created: {customer.ProductName}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully stored order {customer.ProductName}");
            return response;
        }

        // =========================
        // GET ALL (GET)
        // =========================
        [Function("GetAllOrders")]
        public async Task<HttpResponseData> GetAll(
            [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
        {
            var customers = new List<Orders>();

            await foreach (var entity in _tableClient.QueryAsync<TableEntity>())
            {
                customers.Add(new Orders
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
                });
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(customers);
            return response;
        }

        // =========================
        // UPDATE (PUT)
        // =========================
        [Function("UpdateOrder")]
        public async Task<HttpResponseData> Update(
            [HttpTrigger(AuthorizationLevel.Function, "put")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var customer = JsonSerializer.Deserialize<Orders>(body);

            if (customer == null || string.IsNullOrWhiteSpace(customer.OrderId))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Order Id is required for update");
                return bad;
            }

            var entity = new TableEntity("ORDER", customer.OrderId)
            {
                ["CustomerId"] = customer.CustomerId,
                ["ProductId"] = customer.ProductId,
                ["ProductName"] = customer.ProductName,
                ["Quantity"] = (int)(customer.Quantity),
                ["Price"] = (double)(customer.Price),
                ["TotalAmount"] = (double)(customer.TotalAmount),
                ["Status"] = customer.Status,
                ["DateCreated"] = customer.DateCreated
            };

            await _tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace);
            _logger.LogInformation($"Order updated: {customer.ProductName}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully updated order {customer.ProductName}");
            return response;
        }
    }
}