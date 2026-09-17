using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OrderManagementSystem.Functions.Models;
using System.Net;
using System.Text.Json;

namespace OrderManagementSystem.Functions
{
    public class StoreCustomerInTable
    {
        private readonly TableClient _tableClient;
        private readonly ILogger<StoreCustomerInTable> _logger;

        public StoreCustomerInTable(IConfiguration config, ILogger<StoreCustomerInTable> logger)
        {
            string conn = config["AzureStorage:ConnectionString"]
                          ?? Environment.GetEnvironmentVariable("AzureWebJobsStorage");

            _tableClient = new TableClient(conn, "Customers");
            _tableClient.CreateIfNotExists();
            _logger = logger;
        }

        // =========================
        // CREATE (POST)
        // =========================
        [Function("StoreCustomerInTable")]
        public async Task<HttpResponseData> Create(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var customer = JsonSerializer.Deserialize<Customer>(body);

            if (customer == null)
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Invalid customer data");
                return bad;
            }

            var entity = new TableEntity("CUSTOMER", Guid.NewGuid().ToString())
            {
                ["Name"] = customer.Name,
                ["Email"] = customer.Email,
                ["Phone"] = customer.Phone
            };

            await _tableClient.AddEntityAsync(entity);
            _logger.LogInformation($"Customer created: {customer.Email}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully stored customer {customer.Email}");
            return response;
        }

        // =========================
        // GET ALL (GET)
        // =========================
        [Function("GetAllCustomers")]
        public async Task<HttpResponseData> GetAll(
            [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
        {
            var customers = new List<Customer>();

            await foreach (var entity in _tableClient.QueryAsync<TableEntity>())
            {
                customers.Add(new Customer
                {
                    Id = entity.RowKey,
                    Name = entity.GetString("Name") ?? "",
                    Email = entity.GetString("Email") ?? "",
                    Phone = entity.GetString("Phone") ?? ""
                });
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(customers);
            return response;
        }

        // =========================
        // UPDATE (PUT)
        // =========================
        [Function("UpdateCustomer")]
        public async Task<HttpResponseData> Update(
            [HttpTrigger(AuthorizationLevel.Function, "put")] HttpRequestData req)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var customer = JsonSerializer.Deserialize<Customer>(body);

            if (customer == null || string.IsNullOrWhiteSpace(customer.Id))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                await bad.WriteStringAsync("Customer Id is required for update");
                return bad;
            }

            var entity = new TableEntity("CUSTOMER", customer.Id)
            {
                ["Name"] = customer.Name,
                ["Email"] = customer.Email,
                ["Phone"] = customer.Phone
            };

            await _tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace);
            _logger.LogInformation($"Customer updated: {customer.Email}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully updated customer {customer.Email}");
            return response;
        }
    }
}