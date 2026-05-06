using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Models
{
    public class Asset
    {
        [Key]
        public int AssetID { get; set; }
        public string Dept { get; set; }
        public string SAP_Asset_ID { get; set; }
        public string Asset_Tag { get; set; }
        public string MAC_Address { get; set; }
        public DateTime? DateOfIssue { get; set; }
        public string Username { get; set; }
        public string Status { get; set; }


        public ICollection<Complaint> Complaints { get; set; }
    }
}
