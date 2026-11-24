using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Models
{
    [Table("Products")]
    public class Product
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string Name { get; set; }
        public string Description { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        [MaxLength(50)]
        public string Sku { get; set; }
        public int CategoryId { get; set; }
        public virtual Category Category { get; set; }

        public bool IsVisible { get; set; } = true;
        public bool IsProductOfTheDay { get; set; }

        public string? ImageUrl { get; set; }

        [NotMapped]
        public int TotalStockQuantity { get; set; }

        [NotMapped]
        public string StockStatusText => TotalStockQuantity > 10 ? "✅ В наличии" :
                                         TotalStockQuantity > 0 ? "⚠️ Мало" : "❌ Нет";

        public virtual ICollection<OrderItem> OrderItems { get; set; }
        public virtual ICollection<ProductStock> Stocks { get; set; }
        public virtual ICollection<Sale> Sales { get; set; }
        public virtual ICollection<PriceHistory> PriceHistory { get; set; }
        public virtual ICollection<Review> Reviews { get; set; }
        public virtual ICollection<UserFavorite> UserFavorites { get; set; }
    }
}
