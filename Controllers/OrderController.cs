using Azure.Storage.Queues.Models;
using Microsoft.AspNetCore.Mvc;
using OrderManagementSystem.Models;
using OrderManagementSystem.Services;
using System.Text.Json;

namespace OrderManagementSystem.Controllers
{
    public class OrderController : Controller
    {
        private readonly OrderService _orderService;
        private readonly ProductService _productService;
        private readonly QueueStorageService _queueStorageService;
        private readonly FileStorageService _fileStorageService;


        public OrderController(
            OrderService orderService,
            ProductService productService,
            QueueStorageService queueStorageService ,FileStorageService fileStorageService)
        {
            _orderService = orderService;
            _productService = productService;
            _queueStorageService = queueStorageService;
            _fileStorageService = fileStorageService;
        }

        // GET: /Order
        public async Task<IActionResult> Index()
        {
            var orders =
                await _orderService.GetOrdersAsync();

            var queueMessages =
      await _queueStorageService.GetQueueMessagesAsync();

            ViewBag.QueueMessages = queueMessages;

            return View(orders);
        }

        // GET: /Order/AddOrder
        [HttpGet]
        public async Task<IActionResult> AddOrder()
        {
            var products =
                await _productService.GetProductsAsync();

            return View(products);
        }

        // POST: /Order/AddOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddOrder(
            string customerId,
            string productId,
            int quantity)
        {
            if (string.IsNullOrWhiteSpace(customerId))
            {
                ModelState.AddModelError(
                    "",
                    "Customer is required.");
            }

            if (string.IsNullOrWhiteSpace(productId))
            {
                ModelState.AddModelError(
                    "",
                    "Product is required.");
            }

            if (quantity <= 0)
            {
                ModelState.AddModelError(
                    "",
                    "Quantity must be greater than zero.");
            }

            if (!ModelState.IsValid)
            {
                var products =
                    await _productService.GetProductsAsync();

                return View(products);
            }

            
            var product =
                await _productService.GetProductAsync(
                    productId);

            if (product == null)
            {
                ModelState.AddModelError(
                    "",
                    "Product could not be found.");

                var products =
                    await _productService.GetProductsAsync();

                return View(products);
            }

            // Check stock
            if (quantity > product.Quantity)
            {
                ModelState.AddModelError(
                    "",
                    $"Only {product.Quantity} units available.");

                var products =
                    await _productService.GetProductsAsync();

                return View(products);
            }

            // Calculate total
            decimal price =
                (decimal)(product.Price ?? 0);

            decimal total =
                price * quantity;

            // Create order
            Order order = new Order
            {
                OrderId =
                    Guid.NewGuid().ToString(),

                CustomerId =
                    customerId,

                ProductId =
                    product.ProductId,

                ProductName =
                    product.ProductName,

                Quantity =
                    quantity,

                Price =
                    price,

                TotalAmount =
                    total,

                Status =
                    "Pending",

                DateCreated =
                    DateTime.UtcNow
            };

            // Save order
            await _orderService.AddOrderAsync(
                order);

            // Reduce stock
            int newStock =
                product.Quantity - quantity;

            await _productService.UpdateStockAsync(
                product.ProductId,
                newStock);

            // Queue message
            OrderQueueMessage queueMessage =
                new OrderQueueMessage
                {
                    OrderId =
                        order.OrderId,

                    CustomerId =
                        order.CustomerId,

                    ProductId =
                        order.ProductId,

                    Quantity =
                        order.Quantity,

                    TotalAmount =
                        order.TotalAmount
                };

            // Send to queue
            await _queueStorageService
                .AddOrderToQueueAsync(
                    queueMessage);
            await _fileStorageService.WriteOrderLogAsync(
                    $"Order added: {order.OrderId}"
                );

            return RedirectToAction(
                nameof(Index));
        }

        // POST: /Order/ProcessOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessOrder()
        {
            QueueMessage? message =
                await _queueStorageService
                    .GetNextOrderAsync();

            if (message == null)
            {
                TempData["Message"] =
                    "There are no orders waiting for processing.";

                return RedirectToAction(
                    nameof(Index));
            }

            OrderQueueMessage? order =
                JsonSerializer.Deserialize<OrderQueueMessage>(
                    message.MessageText);

            if (order == null)
            {
                TempData["Message"] =
                    "Invalid order message.";

                return RedirectToAction(
                    nameof(Index));
            }

            // Update order status
            await _orderService
                .UpdateOrderStatusAsync(
                    order.OrderId,
                    "Processed");

            await _fileStorageService.WriteOrderLogAsync(
                    $"Order processed: {order.OrderId}"
                );
            // Delete the actual message
            await _queueStorageService
                .DeleteMessageAsync(
                    message);

            TempData["Message"] =
                $"Order {order.OrderId} processed successfully.";

            return RedirectToAction(
                nameof(Index));
        }
        // GET: /Order/UpdateOrder/{id}
        [HttpGet]
        public async Task<IActionResult> UpdateOrder(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var order =
                await _orderService.GetOrderAsync(id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
        // POST: /Order/UpdateOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrder(
            Order order)
        {
            if (!ModelState.IsValid)
            {
                return View(order);
            }

            await _orderService.UpdateOrderAsync(order);
            await _fileStorageService.WriteOrderLogAsync(
                  $"Order updated: {order.OrderId}"
              );

            TempData["SuccessMessage"] =
                "Order updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        // POST: /Order/DeleteOrder/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOrder(
            string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            try
            {
                var order =
                    await _orderService.GetOrderAsync(id);

                if (order == null)
                {
                    TempData["ErrorMessage"] =
                        "Order not found.";

                    return RedirectToAction(nameof(Index));
                }

                await _orderService.DeleteOrderAsync(id);
                await _fileStorageService.WriteOrderLogAsync(
                  $"Order deleted: {order.OrderId}"
              );

                TempData["SuccessMessage"] =
                    $"Order {order.OrderId} deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] =
                    $"Error deleting order: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

    }
}