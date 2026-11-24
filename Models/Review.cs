using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Models
{
    [Table("Reviews")]
    public class Review
    {
        [Key]
        public int Id { get; set; }

        public int? ProductId { get; set; }
        public virtual Product Product { get; set; }

        public int? UserId { get; set; }
        public virtual User User { get; set; }

        [Required]
        public string AuthorName { get; set; }

        public string Content { get; set; }

        public int Rating { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsApproved { get; set; } = true;
    }
}
