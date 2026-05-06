using Microsoft.AspNetCore.Mvc;

public class ComplaintController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}