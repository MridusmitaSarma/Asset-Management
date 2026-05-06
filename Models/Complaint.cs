using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Models
{
    public class Complaint
    {
        [Key]
        public int ComplaintID { get; set; }
        public int AssetID { get; set; }
        public int EmpID { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }

       
        public Asset Asset { get; set; }
    }
}
