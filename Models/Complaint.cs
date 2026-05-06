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

        public int EmpID { get; set; }

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? ResolvedAt { get; set; }

        // Navigation - links AssetID to Asset.Sl_No
        [ForeignKey("AssetID")]
        public Asset? Asset { get; set; }
    }
}