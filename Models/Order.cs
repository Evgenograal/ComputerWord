using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection.Metadata;
using System.Text;

namespace Models
{
    [Table("Orders")]
    public class Order
    {
        [Key]
        public int Id { get; set; }

        public string Code { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int UserId { get; set; }
        public virtual User User { get; set; }

        public int BranchId { get; set; }
        public virtual Branch Branch { get; set; }

        public string Status { get; set; } = "Processing";

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        public DateTime StorageTime { get; set; }

        public virtual ICollection<OrderItem> Items { get; set; }
        public virtual Sale Sale { get; set; }

        [NotMapped]
        public bool IsExpired => StorageTime < DateTime.Now && Status != "Completed";

        [NotMapped]
        public string StatusText => Status switch
        {
            "Processing" => "В обработке", 
            "Ready" => "Готов к выдаче",
            "Shipped" => "В доставке",
            "Completed" => "Выдан клиенту",
            "Cancelled" => "Отменен",
            _ => Status
        };
    }
}
