using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Areas.Identity.Data
{
    public class ITAssetManagementUser : IdentityUser
    {
        [PersonalData]
        [StringLength(50)]
        public string? Emp_Id { get; set; }

        [PersonalData]
        [StringLength(100)]
        public string? Emp_Name { get; set; }

        [PersonalData]
        [StringLength(50)]
        public string? Department { get; set; }
    }
}