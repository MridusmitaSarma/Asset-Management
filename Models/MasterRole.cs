using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Models
{
    public class MasterRole
    {
        [Key]
        public int RoleID { get; set; }
        public string RoleName { get; set; }
        public bool Status { get; set; }

        public ICollection<EmployeeRole> EmployeeRoles { get; set; }
    } 
}
