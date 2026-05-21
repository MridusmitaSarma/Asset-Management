using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITAssetManagement.Data;
using ITAssetManagement.Areas.Identity.Data;
using ITAssetManagement.Models;
using ClosedXML.Excel;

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

        //DASHBOARD

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalAssets = await _context.Assets.CountAsync();
            ViewBag.ActiveComplaints = await _context.Complaints
                .CountAsync(c => c.Status == "Pending");

            // Smart 24-hour resolved count
            var last24Hours = DateTime.Now.AddHours(-24);
            ViewBag.ResolvedToday = await _context.Complaints
                .CountAsync(c => c.Status == "Resolved" && c.ResolvedAt >= last24Hours);

            // Total resolved ever for secondary context
            ViewBag.TotalResolved = await _context.Complaints
                .CountAsync(c => c.Status == "Resolved");

            // Recent activity feed
            ViewBag.RecentComplaints = await _context.Complaints
                .OrderByDescending(c => c.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View();
        }

        // ASSETS LIST (with search + department filter)

        public async Task<IActionResult> Assets(string? searchTerm, string? department)
        {
            var query = _context.Assets.AsQueryable();

            if (!string.IsNullOrWhiteSpace(department))
            {
                query = query.Where(a => a.DEPT == department);
            }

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

            var assets = await query.OrderBy(a => a.DEPT).ThenBy(a => a.Sl_No).ToListAsync();

            ViewBag.Departments = await _context.Assets
                .Where(a => a.DEPT != null)
                .Select(a => a.DEPT)
                .Distinct()
                .OrderBy(d => d)
                .ToListAsync();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.SelectedDepartment = department;
            ViewBag.ResultCount = assets.Count;

            return View(assets);
        }

        // ASSET CRUD 

        [HttpGet]
        public IActionResult AddAsset()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddAsset(
            string dept, string? assetCustodian, string? pcAssetId, string? pcAssetId2,
            string? macAddress, string? sapAssetIdCpu, string? doi, string? make,
            string? monitor, string? sapAssetIdMonitor, DateTime? doi2, string? make2)
        {
            if (string.IsNullOrWhiteSpace(dept) || string.IsNullOrWhiteSpace(pcAssetId))
            {
                ViewBag.Error = "Department and PC Asset ID are required.";
                return View();
            }

            var exists = await _context.Assets.AnyAsync(a => a.PC_ASSET_ID == pcAssetId.Trim());
            if (exists)
            {
                ViewBag.Error = $"An asset with PC Asset ID '{pcAssetId}' already exists.";
                return View();
            }

            var asset = new Asset
            {
                DEPT = dept.Trim(),
                AssetCustodian = assetCustodian?.Trim(),
                PC_ASSET_ID = pcAssetId.Trim(),
                PC_ASSET_ID2 = pcAssetId2?.Trim(),
                MAC_Address = macAddress?.Trim(),
                SAP_asset_ID_of_CPU_AIO = sapAssetIdCpu?.Trim(),
                DOI = doi?.Trim(),
                MAKE = make?.Trim(),
                MONITOR = monitor?.Trim(),
                SAP_asset_ID_of_Monitor = sapAssetIdMonitor?.Trim(),
                DOI2 = doi2,
                MAKE2 = make2?.Trim()
            };

            _context.Assets.Add(asset);
            await _context.SaveChangesAsync();

            TempData["AssetSuccess"] = $"Asset '{pcAssetId}' added successfully to {dept} department.";
            return RedirectToAction("Assets");
        }

        [HttpGet]
        public async Task<IActionResult> EditAsset(int id)
        {
            var asset = await _context.Assets.FindAsync(id);
            if (asset == null) return NotFound();
            return View(asset);
        }

        [HttpPost]
        public async Task<IActionResult> EditAsset(int id,
            string dept, string? assetCustodian, string? pcAssetId, string? pcAssetId2,
            string? macAddress, string? sapAssetIdCpu, string? doi, string? make,
            string? monitor, string? sapAssetIdMonitor, DateTime? doi2, string? make2)
        {
            var asset = await _context.Assets.FindAsync(id);
            if (asset == null) return NotFound();

            asset.DEPT = dept?.Trim();
            asset.AssetCustodian = assetCustodian?.Trim();
            asset.PC_ASSET_ID = pcAssetId?.Trim();
            asset.PC_ASSET_ID2 = pcAssetId2?.Trim();
            asset.MAC_Address = macAddress?.Trim();
            asset.SAP_asset_ID_of_CPU_AIO = sapAssetIdCpu?.Trim();
            asset.DOI = doi?.Trim();
            asset.MAKE = make?.Trim();
            asset.MONITOR = monitor?.Trim();
            asset.SAP_asset_ID_of_Monitor = sapAssetIdMonitor?.Trim();
            asset.DOI2 = doi2;
            asset.MAKE2 = make2?.Trim();

            await _context.SaveChangesAsync();

            TempData["AssetSuccess"] = $"Asset '{pcAssetId}' updated successfully.";
            return RedirectToAction("Assets");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAsset(int id)
        {
            var asset = await _context.Assets
                .Include(a => a.Complaints)
                .FirstOrDefaultAsync(a => a.Sl_No == id);

            if (asset == null) return NotFound();

            if (asset.Complaints != null && asset.Complaints.Any(c => c.Status == "Pending"))
            {
                TempData["AssetError"] = $"Cannot delete Asset '{asset.PC_ASSET_ID}' — it has active complaints. Resolve them first.";
                return RedirectToAction("Assets");
            }

            _context.Assets.Remove(asset);
            await _context.SaveChangesAsync();

            TempData["AssetSuccess"] = $"Asset '{asset.PC_ASSET_ID}' deleted successfully.";
            return RedirectToAction("Assets");
        }

        [HttpGet]
        public async Task<IActionResult> ExportAssetsToExcel(string? department)
        {
            //STEP A: Query the database 
            var query = _context.Assets.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(department))
            {
                query = query.Where(a => a.DEPT == department);
            }

            var assets = await query
                .OrderBy(a => a.DEPT)
                .ThenBy(a => a.Sl_No)
                .ToListAsync();

            //B: Build the workbook
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Assets");

            const int LastCol = 13;

            //Title row
            ws.Cell(1, 1).Value = "IT Asset Management - Asset Register";
            ws.Range(1, 1, 1, LastCol).Merge();
            ws.Cell(1, 1).Style.Font.FontSize = 14;
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontColor = XLColor.White;
            ws.Cell(1, 1).Style.Fill.BackgroundColor = XLColor.FromArgb(37, 99, 235);
            ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Row(1).Height = 28;

            //Metadata row
            var metadata = $"Generated on: {DateTime.Now:dd-MMM-yyyy HH:mm} | Total Assets: {assets.Count}";
            if (!string.IsNullOrWhiteSpace(department))
                metadata += $" | Department Filter: {department}";

            ws.Cell(2, 1).Value = metadata;
            ws.Range(2, 1, 2, LastCol).Merge();
            ws.Cell(2, 1).Style.Font.Italic = true;
            ws.Cell(2, 1).Style.Font.FontColor = XLColor.FromArgb(71, 85, 105);
            ws.Cell(2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            //Column headers
            var headers = new[] {
        "Sl No", "Department", "Asset Custodian", "PC Asset ID", "PC Asset ID 2",
        "MAC Address", "SAP ID (CPU/AIO)", "Date of Issue (CPU)", "Make (CPU)",
        "Monitor", "SAP ID (Monitor)", "Date of Issue (Monitor)", "Make (Monitor)"
    };

            for (int i = 0; i < headers.Length; i++)
            {
                var cell = ws.Cell(4, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromArgb(15, 23, 42);
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Alignment.WrapText = true;
            }
            ws.Row(4).Height = 35;

            static string SafeText(string? value)
            {
                if (string.IsNullOrEmpty(value)) return "";
                char first = value[0];
                if (first == '=' || first == '+' || first == '-' || first == '@')
                    return "'" + value;  
                return value;
            }

            //Data rows
            int row = 5;
            foreach (var a in assets)
            {
                ws.Cell(row, 1).Value = a.Sl_No;
                ws.Cell(row, 2).Value = SafeText(a.DEPT);
                ws.Cell(row, 3).Value = SafeText(a.AssetCustodian);
                ws.Cell(row, 4).Value = SafeText(a.PC_ASSET_ID);
                ws.Cell(row, 5).Value = SafeText(a.PC_ASSET_ID2);

                // Force MAC Address as text (column F) — prevents #NAME? error
                ws.Cell(row, 6).Style.NumberFormat.Format = "@";
                ws.Cell(row, 6).Value = SafeText(a.MAC_Address);

                ws.Cell(row, 7).Value = SafeText(a.SAP_asset_ID_of_CPU_AIO);
                ws.Cell(row, 8).Value = SafeText(a.DOI);
                ws.Cell(row, 9).Value = SafeText(a.MAKE);
                ws.Cell(row, 10).Value = SafeText(a.MONITOR);
                ws.Cell(row, 11).Value = SafeText(a.SAP_asset_ID_of_Monitor);

                if (a.DOI2.HasValue)
                {
                    ws.Cell(row, 12).Value = a.DOI2.Value;
                    ws.Cell(row, 12).Style.DateFormat.Format = "dd-MMM-yyyy";
                }
                else
                {
                    ws.Cell(row, 12).Value = "";
                }

                ws.Cell(row, 13).Value = SafeText(a.MAKE2);

                if (row % 2 == 0)
                {
                    ws.Range(row, 1, row, LastCol).Style.Fill.BackgroundColor =
                        XLColor.FromArgb(241, 245, 249);
                }
                row++;
            }

            //Borders
            if (assets.Any())
            {
                var dataRange = ws.Range(4, 1, row - 1, LastCol);
                dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            }

            //Auto-fit columns
            ws.Columns().AdjustToContents();

            //Add filter dropdowns
            ws.Range(4, 1, Math.Max(4, row - 1), LastCol).SetAutoFilter();

            //Footer
            ws.Cell(row + 1, 1).Value =
                $"Report exported by {User.Identity?.Name ?? "System"} from IT Asset Management System";
            ws.Range(row + 1, 1, row + 1, LastCol).Merge();
            ws.Cell(row + 1, 1).Style.Font.Italic = true;
            ws.Cell(row + 1, 1).Style.Font.FontColor = XLColor.FromArgb(100, 116, 139);

            //C: Stream the file
            var filename = string.IsNullOrWhiteSpace(department)
                ? $"AssetRegister_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
                : $"AssetRegister_{department.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                filename);
        }

        // COMPLAINTS

        public async Task<IActionResult> ActiveComplaints()
        {
            var complaints = await _context.Complaints
                .Where(c => c.Status == "Pending")
                .ToListAsync();
            return View(complaints);
        }

        public async Task<IActionResult> ResolvedComplaints(DateTime? fromDate, DateTime? toDate)
        {
            var query = _context.Complaints.Where(c => c.Status == "Resolved");

            if (!fromDate.HasValue && !toDate.HasValue)
            {
                var last24 = DateTime.Now.AddHours(-24);
                query = query.Where(c => c.ResolvedAt >= last24);
                ViewBag.FilterMode = "last24";
            }
            else
            {
                if (fromDate.HasValue)
                    query = query.Where(c => c.ResolvedAt >= fromDate.Value);
                if (toDate.HasValue)
                    query = query.Where(c => c.ResolvedAt <= toDate.Value.AddDays(1));
                ViewBag.FilterMode = "custom";
            }

            var complaints = await query
                .OrderByDescending(c => c.ResolvedAt)
                .ToListAsync();

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.ResultCount = complaints.Count;
            ViewBag.TotalResolvedEver = await _context.Complaints
                .CountAsync(c => c.Status == "Resolved");

            return View(complaints);
        }

        // USER MANAGEMENT 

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

        [HttpGet]
        public async Task<IActionResult> EditUser(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            ViewBag.UserId = user.Id;
            ViewBag.Email = user.Email;
            ViewBag.EmpId = user.Emp_Id;
            ViewBag.EmpName = user.Emp_Name;
            ViewBag.Department = user.Department;
            ViewBag.CurrentRole = roles.FirstOrDefault() ?? "User";

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> EditUser(string id, string empId, string empName,
                                                    string department, string role, string? newPassword)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            user.Emp_Id = empId;
            user.Emp_Name = empName;
            user.Department = department;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                TempData["EditError"] = string.Join(" | ", updateResult.Errors.Select(e => e.Description));
                return RedirectToAction("EditUser", new { id });
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (!currentRoles.Contains(role))
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
                await _userManager.AddToRoleAsync(user, role);
            }

            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var pwdResult = await _userManager.ResetPasswordAsync(user, token, newPassword);
                if (!pwdResult.Succeeded)
                {
                    TempData["EditError"] = "Profile updated, but password change failed: " +
                                             string.Join(" | ", pwdResult.Errors.Select(e => e.Description));
                    return RedirectToAction("ManageUsers");
                }
            }

            TempData["EditSuccess"] = $"User '{empName}' updated successfully.";
            return RedirectToAction("ManageUsers");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // Safeguard 1: Cannot delete yourself
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null && currentUser.Id == user.Id)
            {
                TempData["DeleteError"] = "You cannot delete your own account.";
                return RedirectToAction("ManageUsers");
            }

            //  2: Cannot delete the last admin
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Admin"))
            {
                var adminCount = (await _userManager.GetUsersInRoleAsync("Admin")).Count;
                if (adminCount <= 1)
                {
                    TempData["DeleteError"] = "Cannot delete the last admin account. Create another admin first.";
                    return RedirectToAction("ManageUsers");
                }
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["DeleteSuccess"] = $"User '{user.Emp_Name}' deleted successfully.";
            }
            else
            {
                TempData["DeleteError"] = string.Join(" | ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction("ManageUsers");
        }
    }
}