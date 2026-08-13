using Azure.Data.Tables;
using OrderManagementSystem.Models;
namespace OrderManagementSystem.Services
{
    public class CustomerService
    {
        private readonly TableClient _tableClient;

        public CustomerService(IConfiguration configuration)
        {
            string connectionString =
                configuration["AzureStorage:ConnectionString"];

            _tableClient = new TableClient(
                connectionString,
                "Customers"
            );

            _tableClient.CreateIfNotExists();
        }

        public async Task<List<Customer>> GetCustomerAsync()
        {
            List<Customer> customers = new List<Customer>();

            await foreach (TableEntity entity in
                _tableClient.QueryAsync<TableEntity>())
            {
                Customer customer = new Customer
                {
                    Id = entity.RowKey,
                    Name = entity.GetString("Name") ?? "",
                    Email = entity.GetString("Email") ?? "",
                    Phone = entity.GetString("Phone") ?? ""
                };

                customers.Add(customer);
            }

            return customers;
        }
        public async Task AddCustomerAsync(Customer customer)
        {
            TableEntity entity = new TableEntity(
                "CUSTOMER",
                Guid.NewGuid().ToString()
            );

            entity["Name"] = customer.Name;
            entity["Email"] = customer.Email;
            entity["Phone"] = customer.Phone;

            await _tableClient.AddEntityAsync(entity);
        }
        public async Task UpdateCustomerAsync(Customer customer)
        {
            TableEntity entity =
                new TableEntity(
                    "CUSTOMER",
                    customer.Id)
                {
                    ["Name"] = customer.Name,
                    ["Email"] = customer.Email,
                    ["Phone"] = customer.Phone
                };

            await _tableClient.UpsertEntityAsync(
                entity,
                TableUpdateMode.Replace);
        }
        public async Task DeleteCustomerAsync(string id)
        {
            await _tableClient.DeleteEntityAsync(
                "CUSTOMER",
                id);
        }
        // Get ONE customer
        public async Task<Customer?> GetCustomeroneAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            try
            {
                TableEntity entity =
                    await _tableClient.GetEntityAsync<TableEntity>(
                        "CUSTOMER",
                        id);

                return new Customer
                {
                    Id = entity.RowKey,
                    Name = entity.GetString("Name") ?? "",
                    Email = entity.GetString("Email") ?? "",
                    Phone = entity.GetString("Phone") ?? ""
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
