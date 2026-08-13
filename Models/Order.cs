namespace OrderManagementSystem.Models
{
    public class Order
    {
       
            public string OrderId { get; set; } = string.Empty;

            public string CustomerId { get; set; } = string.Empty;

            public string ProductId { get; set; } = string.Empty;

            public string ProductName { get; set; } = string.Empty;

            public int Quantity { get; set; }

            public decimal Price { get; set; }

            public decimal TotalAmount { get; set; }

            public string Status { get; set; } = "Pending";

            public DateTime DateCreated { get; set; }
        }
    }

