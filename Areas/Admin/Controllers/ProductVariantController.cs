using ClothingStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProductVariantController : Controller
    {
        private readonly ClothingStoreContext _db;

        public ProductVariantController(ClothingStoreContext context)
        {
            _db = context;
        }

        // 1. Xem danh sách biến thể của 1 sản phẩm cụ thể
        public async Task<IActionResult> Index(int productId)
        {
            var product = await _db.Products.FindAsync(productId);
            if (product == null) return NotFound();

            ViewBag.Product = product; // Truyền thông tin sản phẩm cha sang View

            var variants = await _db.ProductVariants
                .Where(v => v.ProductId == productId)
                .OrderBy(v => v.Color)
                .ThenBy(v => v.Size)
                .ToListAsync();

            return View(variants);
        }

        // 2. Thêm biến thể mới - GET
        public async Task<IActionResult> Create(int productId)
        {
            var product = await _db.Products.FindAsync(productId);
            if (product == null) return NotFound();

            // Tạo model mới và gán sẵn ProductId
            var variant = new ProductVariant { ProductId = productId };
            ViewBag.Product = product;

            return View(variant);
        }

        // 2. Thêm biến thể mới - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductVariant variant)
        {
            // A. Xử lý lỗi "Product field is required"
            ModelState.Remove("Product");
            ModelState.Remove("Sku"); // Tạm xóa để tự sinh bên dưới

            // XỬ LÝ GIÁ: Nếu không nhập (0) -> Lấy giá gốc
            if (variant.Price == 0)
            {
                var productInfo = await _db.Products.FindAsync(variant.ProductId);
                if (productInfo != null)
                {
                    variant.Price = productInfo.BasePrice;
                }
            }

            // B. Tự động sinh SKU (Mã: P{ProductId}-{Màu}-{Size})
            // Ví dụ: P15-RED-M
            variant.Sku = $"P{variant.ProductId}-{variant.Color}-{variant.Size}"
                            .ToUpper()
                            .Replace(" ", "")
                            .Replace("/", ""); // Loại bỏ ký tự đặc biệt nếu có

            if (ModelState.IsValid)
            {
                // Kiểm tra trùng lặp (Cùng sp, cùng màu, cùng size)
                var exists = await _db.ProductVariants.AnyAsync(v =>
                    v.ProductId == variant.ProductId &&
                    v.Color == variant.Color &&
                    v.Size == variant.Size);

                if (exists)
                {
                    ModelState.AddModelError("", "Biến thể này (Màu/Size) đã tồn tại!");
                }
                else
                {
                    _db.ProductVariants.Add(variant);
                    await _db.SaveChangesAsync();
                    TempData["Message"] = "Thêm biến thể thành công!";
                    return RedirectToAction("Index", new { productId = variant.ProductId });
                }
            }

            // Nếu lỗi, load lại thông tin sản phẩm cha để hiển thị lại View
            var product = await _db.Products.FindAsync(variant.ProductId);
            ViewBag.Product = product;
            return View(variant);
        }

        // 3. Sửa biến thể - GET
        public async Task<IActionResult> Edit(int id)
        {
            var variant = await _db.ProductVariants.FindAsync(id);
            if (variant == null) return NotFound();

            // Lấy thông tin sản phẩm cha để hiển thị tên
            var product = await _db.Products.FindAsync(variant.ProductId);
            ViewBag.Product = product;

            return View(variant);
        }

        // 3. Sửa biến thể - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductVariant variant)
        {
            // Bỏ qua validate Product và Sku (nếu không cho sửa SKU)
            ModelState.Remove("Product");
            ModelState.Remove("Sku");
            if (ModelState.IsValid)
            {
                var existingVariant = await _db.ProductVariants.FindAsync(variant.VariantId);
                if (existingVariant != null)
                {
                    // Cập nhật từng trường để an toàn
                    existingVariant.Color = variant.Color;
                    existingVariant.Size = variant.Size;
                    existingVariant.Stock = variant.Stock;
                    // XỬ LÝ GIÁ: Nếu nhập 0 -> Lấy giá gốc, Ngược lại lấy giá mới nhập
                    if (variant.Price == 0)
                    {
                        var productInfo = await _db.Products.FindAsync(existingVariant.ProductId);
                        if (productInfo != null)
                        {
                            existingVariant.Price = productInfo.BasePrice;
                        }
                    }
                    else
                    {
                        existingVariant.Price = variant.Price;
                    }

                    // Cập nhật lại SKU theo thông tin mới (nếu muốn)
                    existingVariant.Sku = $"P{variant.ProductId}-{variant.Color}-{variant.Size}".ToUpper().Replace(" ", "");

                    await _db.SaveChangesAsync();
                    TempData["Message"] = "Cập nhật biến thể thành công!";
                    return RedirectToAction("Index", new { productId = existingVariant.ProductId });
                }
            }

            // Xử lý lỗi
            var product = await _db.Products.FindAsync(variant.ProductId);
            ViewBag.Product = product;
            return View(variant);
        }

        // 4. Xóa biến thể
        public async Task<IActionResult> Delete(int id)
        {
            var variant = await _db.ProductVariants.FindAsync(id);
            if (variant != null)
            {
                int productId = variant.ProductId; // Lưu lại ID để redirect về đúng chỗ

                // Kiểm tra xem biến thể này đã có trong đơn hàng chưa?
                var isOrdered = await _db.OrderItems.AnyAsync(oi => oi.VariantId == id);
                if (isOrdered)
                {
                    TempData["Error"] = "Không thể xóa! Biến thể này đã có người mua.";
                    return RedirectToAction("Index", new { productId = productId });
                }
               
                // B. Xóa khỏi GIỎ HÀNG (Cart) nếu đang tồn tại
                // (Admin xóa biến thể -> Khách hàng sẽ bị mất món này trong giỏ, điều này chấp nhận được)
                var cartItems = _db.CartItems.Where(c => c.VariantId == id);
                if (cartItems.Any())
                {
                    _db.CartItems.RemoveRange(cartItems);
                }

                // C. Xóa biến thể
                _db.ProductVariants.Remove(variant);
                await _db.SaveChangesAsync();
                TempData["Message"] = "Xóa biến thể thành công!";

                return RedirectToAction("Index", new { productId = productId });
            }
            return NotFound();
        }
    }
}
