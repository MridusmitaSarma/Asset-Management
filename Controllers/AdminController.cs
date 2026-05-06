using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITAssetManagement.Data;
using ITAssetManagement.Areas.Identity.Data;

namespace ITAssetManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ITAssetManagementUser> _userManager;

        public AdminController(ApplicationDbContext context,
                                UserManager<ITAssetManagementUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalAssets = await _context.Assets.CountAsync();
            ViewBag.ActiveComplaints = await _context.Complaints
                .CountAsync(c => c.Status == "Pending");
            ViewBag.Resolved = await _context.Complaints
                .CountAsync(c => c.Status == "Resolved");

            // Real-time notifications from the last 5 complaint events
            ViewBag.RecentComplaints = await _context.Complaints
                .OrderByDescending(c => c.ResolvedAt ?? c.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View();
        }

        public async Task<IActionResult> Assets(string? searchTerm)
        {
            var query = _context.Assets.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();
                query = query.Where(a =>
                    (a.PC_ASSET_ID != null && a.PC_ASSET_ID.Contains(searchTerm)) ||
                    (a.PC_ASSET_ID2 != null && a.PC_ASSET_ID2.Contains(searchTerm)) ||
                    (a.DEPT != null && a.DEPT.Contains(searchTerm)) ||
                    (a.AssetCustodian != null && a.AssetCustodian.Contains(searchTerm)) ||
                    (a.MAC_Address != null && a.MAC_Address.Contains(searchTerm)) ||
                    (a.SAP_asset_ID_of_CPU_AIO != null && a.SAP_asset_ID_of_CPU_AIO.Contains(searchTerm)) ||
                    (a.MAKE != null && a.MAKE.Contains(searchTerm)) ||
                    (a.MONITOR != null && a.MONITOR.Contains(searchTerm))
                );
            }

            ViewBag.SearchTerm = searchTerm;
            ViewBag.ResultCount = await query.CountAsync();

            var assets = await query.ToListAsync();
            return View(assets);
        }

        public async Task<IActionResult> ActiveComplaints()
        {
            var complaints = await _context.Complaints
                .Where(c => c.Status == "Pending")
                .ToListAsync();
            return View(complaints);
        }

        public async Task<IActionResult> ResolvedComplaints()
        {
            var complaints = await _context.Complaints
                .Where(c => c.Status == "Resolved")
                .ToListAsync();
            return View(complaints);
        }

        // =====  Add User =====

        [HttpGet]
        public IActionResult AddUser()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddUser(string email, string empId, string empName,
                                                  string department, string role, string tempPassword)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(tempPassword) ||
                string.IsNullOrWhiteSpace(empId) || string.IsNullOrWhiteSpace(empName))
            {
                ViewBag.Error = "All fields are required.";
                return View();
            }

            // Check if user already exists
            var existing = await _userManager.FindByEmailAsync(email);
            if (existing != null)
            {
                ViewBag.Error = $"A user with email '{email}' already exists.";
                return View();
            }

            var user = new ITAssetManagementUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Emp_Id = empId,
                Emp_Name = empName,
                Department = department
            };

            var result = await _userManager.CreateAsync(user, tempPassword);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, role ?? "User");
                ViewBag.Success = $"User '{empName}' ({empId}) created successfully with role '{role}'. " +
                                  $"Share the temporary password securely. They should change it after first login.";
                return View();
            }

            ViewBag.Error = string.Join(" | ", result.Errors.Select(e => e.Description));
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ManageUsers()
        {
            var users = await _userManager.Users.ToListAsync();
            var userList = new List<dynamic>();

            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                userList.Add(new
                {
                    u.Id,
                    u.Email,
                    u.Emp_Id,
                    u.Emp_Name,
                    u.Department,
                    Roles = string.Join(", ", roles)
                });
            }

            ViewBag.Users = userList;
            return View();
        }
    }
}