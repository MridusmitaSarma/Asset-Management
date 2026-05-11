using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ITAssetManagement.Data;
using ITAssetManagement.Models;
using ITAssetManagement.Areas.Identity.Data;
using ITAssetManagement.Hubs;

namespace ITAssetManagement.Controllers
{
    [Authorize]
    public class ComplaintController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ITAssetManagementUser> _userManager;
        private readonly IHubContext<NotificationHub> _hub;

        public ComplaintController(ApplicationDbContext context,
                                    UserManager<ITAssetManagementUser> userManager,
                                    IHubContext<NotificationHub> hub)
        {
            _context = context;
            _userManager = userManager;
            _hub = hub;
        }

        [HttpPost]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> Raise(int assetId, string description)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                TempData["ComplaintError"] = "Please describe the issue before submitting.";
                return RedirectToAction("Details", "Asset", new { id = assetId });
            }

            var asset = await _context.Assets.FindAsync(assetId);
            if (asset == null)
            {
                TempData["ComplaintError"] = "Asset not found.";
                return RedirectToAction("EmployeePortal", "Home");
            }

            var user = await _userManager.GetUserAsync(User);
            int empIdInt = 0;
            if (user != null && !string.IsNullOrEmpty(user.Emp_Id))
            {
                int.TryParse(user.Emp_Id.Replace("EMP", "").Trim(), out empIdInt);
            }

            var complaint = new Complaint
            {
                AssetID = assetId,
                EmpID = empIdInt,
                Description = description.Trim(),
                Status = "Pending",
                CreatedAt = DateTime.Now
            };

            _context.Complaints.Add(complaint);
            await _context.SaveChangesAsync();

            // PUSH NOTIFICATION to all connected admins
            await _hub.Clients.Group("Admins").SendAsync("NewComplaint", new
            {
                complaintId = complaint.ComplaintID,
                assetId = assetId,
                empName = user?.Emp_Name ?? "Unknown",
                description = description.Trim().Length > 80
                    ? description.Trim().Substring(0, 80) + "..."
                    : description.Trim(),
                createdAt = complaint.CreatedAt.ToString("dd-MMM HH:mm")
            });

            // Update active count for all admins
            var activeCount = await _context.Complaints.CountAsync(c => c.Status == "Pending");
            await _hub.Clients.Group("Admins").SendAsync("UpdateActiveCount", activeCount);

            TempData["ComplaintSuccess"] = $"Complaint #{complaint.ComplaintID} submitted successfully.";
            return RedirectToAction("Details", "Asset", new { id = assetId });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Resolve(int id)
        {
            var complaint = await _context.Complaints.FindAsync(id);
            if (complaint == null) return NotFound();

            complaint.Status = "Resolved";
            complaint.ResolvedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            // PUSH UPDATE to all admins - counts changed
            var activeCount = await _context.Complaints.CountAsync(c => c.Status == "Pending");
            var resolvedCount = await _context.Complaints.CountAsync(c => c.Status == "Resolved");

            await _hub.Clients.Group("Admins").SendAsync("ComplaintResolved", new
            {
                complaintId = id,
                activeCount,
                resolvedCount
            });

            TempData["ResolveSuccess"] = $"Complaint #{id} marked as resolved.";
            return RedirectToAction("ActiveComplaints", "Admin");
        }
    }
}