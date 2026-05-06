using ITAssetManagement.Areas.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ITAssetManagement.Controllers
{
    public class HomeController : Controller
    {
        [Authorize]
        public IActionResult EmployeePortal()
        {
            return View();
        }
        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var userManager = HttpContext.RequestServices
                    .GetRequiredService<UserManager<ITAssetManagementUser>>();
                var user = await userManager.GetUserAsync(User);

                if (user != null)
                {
                    var roles = await userManager.GetRolesAsync(user);
                    if (roles.Contains("Admin"))
                        return RedirectToAction("Dashboard", "Admin");
                    else
                        return RedirectToAction("EmployeePortal", "Home");
                }
            }

            return View();
        }
    }
}