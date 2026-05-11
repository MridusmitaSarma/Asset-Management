using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ITAssetManagement.Data;
using QRCoder;

namespace ITAssetManagement.Controllers
{
    [Authorize(Roles = "User,Admin")]
    public class AssetController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AssetController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Details(int id)
        {
            var asset = await _context.Assets
                .Include(a => a.Complaints)
                .FirstOrDefaultAsync(a => a.Sl_No == id);

            if (asset == null)
            {
                return NotFound();
            }

            return View(asset);
        }
        public async Task<IActionResult> DetailsByAssetId(string pcAssetId)
        {
            if (string.IsNullOrWhiteSpace(pcAssetId))
            {
                TempData["LookupError"] = "Please enter a PC Asset ID.";
                return RedirectToAction("EmployeePortal", "Home");
            }

            pcAssetId = pcAssetId.Trim();

            var asset = await _context.Assets
                .Include(a => a.Complaints)
                .FirstOrDefaultAsync(a => a.PC_ASSET_ID == pcAssetId
                                       || a.PC_ASSET_ID2 == pcAssetId);

            if (asset == null)
            {
                TempData["LookupError"] = $"No asset found with PC Asset ID '{pcAssetId}'. Please check and try again.";
                return RedirectToAction("EmployeePortal", "Home");
            }

            return View("Details", asset);
        }

        // Generates a QR code as PNG image for the given asset
        [AllowAnonymous]
        public IActionResult QR(int id)
        {
            // Look up the asset to get its PC_ASSET_ID
            var asset = _context.Assets.Find(id);
            var assetIdentifier = asset?.PC_ASSET_ID ?? id.ToString();

            // QR encodes PC Asset ID-based URL instead of Sl_No-based
            var url = $"{Request.Scheme}://{Request.Host}/Asset/DetailsByAssetId?pcAssetId={Uri.EscapeDataString(assetIdentifier)}";

            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            var qrBytes = qrCode.GetGraphic(20);

            return File(qrBytes, "image/png");
        }
    }
}