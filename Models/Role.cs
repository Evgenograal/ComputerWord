using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using System.Text.Json;

namespace Models
{
    [Table("Roles")]
    public class Role
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string Name { get; set; }

        public string PermissionsJson { get; set; } = "{}";

        public virtual ICollection<User> Users { get; set; }

        public Dictionary<string, bool> GetPermissions()
        {
            return string.IsNullOrWhiteSpace(PermissionsJson)
                ? new Dictionary<string, bool>()
                : JsonSerializer.Deserialize<Dictionary<string, bool>>(PermissionsJson);
        }

        public void SetPermissions(Dictionary<string, bool> permissions)
        {
            PermissionsJson = JsonSerializer.Serialize(permissions);
        }
    }
}
