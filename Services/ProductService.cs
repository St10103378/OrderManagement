using Azure.Data.Tables;
using OrderManagementSystem.Models;

namespace OrderManagementSystem.Services
{
    public class ProductService
    {
        private readonly TableClient _tableClient;

        public ProductService(IConfiguration configuration)
        {
            string connectionString =
                configuration["AzureStorage:ConnectionString"];

            _tableClient = new TableClient(
                connectionString,
                "Products"
            );

            _tableClient.CreateIfNotExists();
        }

        public async Task<List<Products>> GetProductsAsync()
        {
            List<Products> products = new List<Products>();

            await foreach (TableEntity entity in
                _tableClient.QueryAsync<TableEntity>())
            {
                Products product = new Products
                {
                    ProductId = entity.RowKey,

                    ProductName = entity.GetString("ProductName") ?? "",

                    Price = (decimal)(entity.GetDouble("Price") ?? 0),

                    Quantity = entity.GetInt32("Quantity") ?? 0,

                    ImageUrl = entity.GetString("ImageUrl") ?? ""
                };

                products.Add(product);
            }

            return products;
        }

        public async Task AddProductAsync(Products product)
        {
            TableEntity entity = new TableEntity(
                "PRODUCT",
                Guid.NewGuid().ToString()
            );

            entity["ProductName"] = product.ProductName;
            entity["Price"] = (double)(product.Price ?? 0);
            entity["Quantity"] = product.Quantity;
            entity["ImageUrl"] = product.ImageUrl ?? "";

            await _tableClient.AddEntityAsync(entity);
        }
        public async Task<Products?> GetProductAsync(
               string productId)
        {
            try
            {
                TableEntity entity =
                    await _tableClient.GetEntityAsync<TableEntity>(
                        "PRODUCT",
                        productId);

                return new Products
                {
                    ProductId = entity.RowKey,

                    ProductName =
                        entity.GetString("ProductName") ?? "",

                    Price =
                        (decimal)(entity.GetDouble("Price") ?? 0),

                    Quantity =
                        entity.GetInt32("Quantity") ?? 0,

                    ImageUrl =
                        entity.GetString("ImageUrl") ?? ""
                };
            }
            catch
            {
                return null;
            }
        }

        public async Task UpdateProductAsync(
          Products product)
        {
            TableEntity entity =
                new TableEntity(
                    "PRODUCT",
                    product.ProductId)
                {
                    ["ProductName"] =
                        product.ProductName,

                    ["Price"] =
                        (double)(product.Price ?? 0),

                    ["Quantity"] =
                        product.Quantity,

                    ["ImageUrl"] =
                        product.ImageUrl ?? ""
                };

            await _tableClient.UpsertEntityAsync(
                entity,
                TableUpdateMode.Replace);
        }

        // UPDATE STOCK
        public async Task UpdateStockAsync(
            string productId,
            int newStock)
        {
            Products? product =
                await GetProductAsync(productId);

            if (product == null)
            {
                return;
            }

            product.Quantity = newStock;

            await UpdateProductAsync(product);
        }

        // DELETE PRODUCT
        public async Task DeleteProductAsync(
            string productId)
        {
            await _tableClient.DeleteEntityAsync(
                "PRODUCT",
                productId);
        }
    }
}
