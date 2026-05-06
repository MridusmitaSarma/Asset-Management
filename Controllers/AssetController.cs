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

        // Generates a QR code as PNG image for the given asset
        [AllowAnonymous]
        public IActionResult QR(int id)
        {
            // The QR encodes a URL to this asset's details page
            var url = $"{Request.Scheme}://{Request.Host}/Asset/Details/{id}";

            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            var qrBytes = qrCode.GetGraphic(20);

            return File(qrBytes, "image/png");
        }
    }
}