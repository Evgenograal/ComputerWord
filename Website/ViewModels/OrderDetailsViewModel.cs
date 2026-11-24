using System.Collections.Generic;
using System.Linq;
using Models;

namespace Website.ViewModels
{
    public class OrderDetailsViewModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; } = "";
        public string StatusText => GetStatusText(Status);
        public decimal TotalAmount { get; set; }
        public DateTime StorageTime { get; set; }
        public DateTime DeliveryDate => CreatedAt.AddDays(1);
        public int BranchId { get; set; }
        public string BranchName { get; set; } = "";
        public string BranchAddress { get; set; } = "";
        public List<OrderItemViewModel> Items { get; set; } = new();

        private string GetStatusText(string status)
        {
            return status switch
            {
                "Processing" => "В обработке",
                "Ready" => "Готов к выдаче",
                "Shipped" => "В доставке",
                "Completed" => "Выдан клиенту",
                "Cancelled" => "Отменен",
                _ => status
            };
        }
    }

    public class OrderItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice => UnitPrice * Quantity;
        public string ImageUrl { get; set; } = "";
    }
}