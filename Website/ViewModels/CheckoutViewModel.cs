using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Models;

namespace Website.ViewModels
{
    public class CheckoutViewModel
    {
        public List<CheckoutItemViewModel> Items { get; set; } = new List<CheckoutItemViewModel>();
        public decimal TotalAmount => Items.Sum(i => i.UnitPrice * i.Quantity);

        [Required(ErrorMessage = "Выберите филиал")]
        public int? BranchId { get; set; }
        public List<BranchViewModel> AvailableBranches { get; set; } = new List<BranchViewModel>();

        [Required(ErrorMessage = "Введите email")]
        [EmailAddress(ErrorMessage = "Неверный формат email")]
        public string Email { get; set; } = "";

        // Для быстрого заказа
        public bool IsQuickOrder { get; set; } = false;

        public DateTime StorageEndTime { get; set; }
    }

    public class BranchViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Address { get; set; } = "";
        public string WorkTime { get; set; } = "";
        public string DisplayName => $"{Name} ({Address})";
    }

    public class CheckoutItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public string ImageUrl { get; set; } = "";
    }
}