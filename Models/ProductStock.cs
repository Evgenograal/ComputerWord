using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Models
{
    [Table("ProductStock")]
    public class ProductStock
    {
        [Key]
        public int Id { get; set; }
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }
        public int BranchId { get; set; }
        public virtual Branch Branch { get; set; }
        public int Quantity { get; set; } = 0;
    }
}
