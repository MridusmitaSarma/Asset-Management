namespace ITAssetManagement.Models
{
    public class EmployeeRole
    {
        public int EmpID { get; set; }
        public int RoleID { get; set; }
        public bool Status { get; set; }

       
        public MasterRole Role { get; set; }
    }
}
