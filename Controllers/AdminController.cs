using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    public IActionResult Dashboard()
    {
        return View();
    }

    public IActionResult Assets()
    {
        return View();
    }

    public IActionResult ActiveComplaints()
    {
        return View();
    }

    public IActionResult ResolvedComplaints()
    {
        return View();
    }
}