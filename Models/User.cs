using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Models
{
    [Table("Users")]
    public class User
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string Username { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        [Required]
        public string PasswordHash { get; set; }
        [Required, EmailAddress]
        public string Email { get; set; }
        public int RoleId { get; set; }
        public virtual Role Role{ get; set; }
        public int? BranchId { get; set; }
        public virtual Branch Branch { get; set; }

        public virtual ICollection<Order> Orders { get; set; }
        public virtual ICollection<CartItem> CartItems { get; set; }
        public virtual ICollection<AuditLog> AuditLogs { get; set; }

        public virtual ICollection<UserFavorite> UserFavorites { get; set; } = new HashSet<UserFavorite>();

        public string FullName => $"{LastName} {FirstName}".Trim();
    }
}
