using ITAssetManagement.Areas.Identity.Data;
using ITAssetManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

public class AccountController : Controller
{
    private readonly SignInManager<ITAssetManagementUser> _signInManager;
    private readonly UserManager<ITAssetManagementUser> _userManager;

    public AccountController(SignInManager<ITAssetManagementUser> signInManager,
                             UserManager<ITAssetManagementUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpGet]
    public IActionResult AdminLogin()
    {
        return View();
    }

    [HttpGet]
    public IActionResult UserLogin()
    {
        return View();
    }

    // REGISTER
    [HttpPost]
    public async Task<IActionResult> Register(string username, string password, string role)
    {
        var user = new ITAssetManagementUser { UserName = username };

        var result = await _userManager.CreateAsync(user, password);

        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(user, role);
            return RedirectToAction("Login");
        }

        return View();
    }

    // LOGIN
    [HttpPost]
    public async Task<IActionResult> Login(string username, string password)
    {
        var result = await _signInManager.PasswordSignInAsync(username, password, false, false);

        if (result.Succeeded)
        {
            var user = await _userManager.FindByNameAsync(username);

            if (await _userManager.IsInRoleAsync(user, "Admin"))
                return RedirectToAction("Dashboard", "Admin");

            return RedirectToAction("Index", "Home");
        }

        return View();
    }

    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}