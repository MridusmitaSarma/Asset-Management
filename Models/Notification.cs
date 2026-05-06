namespace ITAssetManagement.Models
{
    public class Notification
    {
        public int NotificationID { get; set; }
        public int EmpID { get; set; }
        public int AssetID { get; set; }
        public string Message { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
