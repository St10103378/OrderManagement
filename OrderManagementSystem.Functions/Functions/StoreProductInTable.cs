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
    public class StoreProductInTable
    {
        private readonly TableClient _tableClient;
        private readonly ILogger<StoreProductInTable> _logger;

        public StoreProductInTable(IConfiguration config, ILogger<StoreProductInTable> logger)
        {
            string conn = config["AzureStorage:ConnectionString"]
                          ?? Environment.GetEnvironmentVariable("AzureWebJobsStorage");

            _tableClient = new TableClient(conn, "Products");
            _tableClient.CreateIfNotExists();
            _logger = logger;
        }

        // =========================
        // CREATE (POST)
        // =========================
        [Function("StoreProductInTable")]
        public async Task<HttpResponseData> Create(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var customer = JsonSerializer.Deserialize<Products>(body);

            if (customer == null)
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid product data");
                return bad;
            }

            var entity = new TableEntity("PRODUCT", Guid.NewGuid().ToString())
            {
                ["ProductName"] = customer.ProductName,
                ["Price"] = (double)(customer.Price ?? 0),
                ["Quantity"] = (int)(customer.Quantity ?? 0),
                ["ImageUrl"] = customer.ImageUrl ?? ""

            };

            await _tableClient.AddEntityAsync(entity);
            _logger.LogInformation($"Product created: {customer.ProductName}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully stored product {customer.ProductName}");
            return response;
        }

        // =========================
        // GET ALL (GET)
        // =========================
        [Function("GetAllProducts")]
        public async Task<HttpResponseData> GetAll(
            [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
        {
            var customers = new List<Products>();

            await foreach (var entity in _tableClient.QueryAsync<TableEntity>())
            {
                customers.Add(new Products
                {
                    ProductId = entity.RowKey,
                    ProductName = entity.GetString("ProductName") ?? "",
                    Price = (decimal)(entity.GetDouble("Price") ?? 0),
                    Quantity = entity.GetInt32("Quantity") ?? 0,
                    ImageUrl = entity.GetString("ImageUrl") ?? ""
                });
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(customers);
            return response;
        }

        // =========================
        // UPDATE (PUT)
        // =========================
        [Function("UpdateProducts")]
        public async Task<HttpResponseData> Update(
            [HttpTrigger(AuthorizationLevel.Function, "put")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var customer = JsonSerializer.Deserialize<Products>(body);

            if (customer == null || string.IsNullOrWhiteSpace(customer.ProductId))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Product Id is required for update");
                return bad;
            }

            var entity = new TableEntity("PRODUCT", customer.ProductId)
            {
                ["ProductName"] = customer.ProductName,
                ["Price"] = (double)(customer.Price ?? 0),
                ["Quantity"] = (int)(customer.Quantity ?? 0),
                ["ImageUrl"] = customer.ImageUrl ?? ""
            };

            await _tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace);
            _logger.LogInformation($"Product updated: {customer.ProductName}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully updated product {customer.ProductName}");
            return response;
        }
    }
}