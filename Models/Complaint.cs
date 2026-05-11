using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ITAssetManagement.Models
{
    [Table("Complaint")]
    public class Complaint
    {
        [Key]
        public int ComplaintID { get; set; }

        public int AssetID { get; set; }

        [StringLength(50)]
        public string? EmpID { get; set; }

        [StringLength(255)]
        public string Description { get; set; } = string.Empty;

        [StringLength(50)]
        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? ResolvedAt { get; set; }

        [ForeignKey("AssetID")]
        public Asset? Asset { get; set; }
    }
}