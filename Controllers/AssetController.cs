using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ITAssetManagement.Data;
using System.Linq;

[Authorize(Roles = "User,Admin")] 
public class AssetController : Controller
{
    private readonly ApplicationDbContext _context;

    public AssetController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Details(int assetId)
    {
        var asset = _context.Assets
            .FirstOrDefault(a => a.AssetID == assetId);

        if (asset == null)
        {
            return NotFound();
        }

        return View(asset);
    }

    public IActionResult TestDB()
    {
        var data = _context.Assets.ToList();
        return View(data);
    }
}