using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITAssetManagement.Data;
using ITAssetManagement.Models;
using ITAssetManagement.Areas.Identity.Data;

namespace ITAssetManagement.Controllers
{
    [Authorize]
    public class ComplaintController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ITAssetManagementUser> _userManager;

        public ComplaintController(ApplicationDbContext context,
                                    UserManager<ITAssetManagementUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // User raises a new complaint
        [HttpPost]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> Raise(int assetId, string description)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                TempData["ComplaintError"] = "Please describe the issue before submitting.";
                return RedirectToAction("Details", "Asset", new { id = assetId });
            }

            // Verify asset exists
            var asset = await _context.Assets.FindAsync(assetId);
            if (asset == null)
            {
                TempData["ComplaintError"] = "Asset not found.";
                return RedirectToAction("EmployeePortal", "Home");
            }

            // Get the current user's Emp_Id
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

            TempData["ComplaintSuccess"] = $"Complaint #{complaint.ComplaintID} submitted successfully. " +
                                            "An admin will review it shortly.";
            return RedirectToAction("Details", "Asset", new { id = assetId });
        }

        // Admin resolves a complaint
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Resolve(int id)
        {
            var complaint = await _context.Complaints.FindAsync(id);
            if (complaint == null)
            {
                return NotFound();
            }

            complaint.Status = "Resolved";
            complaint.ResolvedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["ResolveSuccess"] = $"Complaint #{id} marked as resolved.";
            return RedirectToAction("ActiveComplaints", "Admin");
        }
    }
}