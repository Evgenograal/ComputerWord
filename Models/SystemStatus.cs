using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Models
{
    [Table("SystemStatus")]
    public class SystemStatus
    {
        [Key]
        public int Id { get; set; }
        public SystemMode Mode { get; set; } = SystemMode.Normal;

        [Required]
        public string EmployeeMessage { get; set; } = string.Empty;

        public string? ClientMessage { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public int? UpdatedByUserId { get; set; }
        public virtual User? UpdatedByUser { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public enum SystemMode
    {
        Normal = 0,
        Inventory = 1,
        Maintenance = 2
    }
}
