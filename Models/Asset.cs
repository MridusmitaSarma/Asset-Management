using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ITAssetManagement.Models
{
    [Table("Asset")]
    public class Asset
    {
        [Key]
        [Column("Sl_No")]
        public int Sl_No { get; set; }

        [Column("DEPT")]
        [StringLength(50)]
        public string? DEPT { get; set; }

        [Column("AssetCustodian")]
        [StringLength(50)]
        public string? AssetCustodian { get; set; }

        [Column("PC_ASSET_ID")]
        [StringLength(50)]
        public string? PC_ASSET_ID { get; set; }

        [Column("PC_ASSET_ID2")]
        [StringLength(50)]
        public string? PC_ASSET_ID2 { get; set; }

        [Column("MAC_Address")]
        [StringLength(50)]
        public string? MAC_Address { get; set; }

        [Column("SAP_asset_ID_of_CPU_AIO")]
        [StringLength(50)]
        public string? SAP_asset_ID_of_CPU_AIO { get; set; }

        [Column("DOI")]
        [StringLength(50)]
        public string? DOI { get; set; }

        [Column("MAKE")]
        [StringLength(50)]
        public string? MAKE { get; set; }

        [Column("MONITOR")]
        [StringLength(50)]
        public string? MONITOR { get; set; }

        [Column("SAP_asset_ID_of_Monitor")]
        [StringLength(50)]
        public string? SAP_asset_ID_of_Monitor { get; set; }

        [Column("DOI2")]
        public DateTime? DOI2 { get; set; }

        [Column("MAKE2")]
        [StringLength(50)]
        public string? MAKE2 { get; set; }

        // Navigation
        public ICollection<Complaint>? Complaints { get; set; }
    }
}