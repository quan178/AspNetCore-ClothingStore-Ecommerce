using ClothingStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClothingStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProductController : Controller
    {
        private readonly ClothingStoreContext _db;
        private readonly IWebHostEnvironment _webHostEnvironment; // Dùng để lấy đường dẫn lưu ảnh

        public ProductController(ClothingStoreContext context, IWebHostEnvironment webHostEnvironment)
        {
            _db = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // 1. Danh sách sản phẩm
        public async Task<IActionResult> Index()
        {
            var products = await _db.Products
                .Include(p => p.Category)
                .Include(p => p.ProductImages) // Load ảnh để hiển thị thumbnail
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            return View(products);
        }

        // 2. Thêm mới - GET
        public IActionResult Create()
        {
            ViewBag.CategoryId = new SelectList(_db.Categories, "CategoryId", "CategoryName");
            return View();
        }

        // 2. Thêm mới - POST (Xử lý cả thông tin & upload ảnh)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, List<IFormFile> images)
        {
            // Bỏ qua lỗi validate của các bảng liên kết (tránh lỗi ModelState.IsValid luôn false)
            ModelState.Remove("Category");
            ModelState.Remove("ProductImages");
            ModelState.Remove("ProductVariants");
            if (ModelState.IsValid)
            {
                // A. Lưu thông tin sản phẩm trước để lấy ProductId
                product.CreatedAt = DateTime.Now;
                _db.Products.Add(product);
                await _db.SaveChangesAsync();

                // B. Xử lý upload ảnh
                if (images != null && images.Count > 0)
                {
                    string uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "products");
                    // Tạo thư mục nếu chưa có
                    if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);

                    bool isFirstImage = true; // Ảnh đầu tiên sẽ là ảnh chính (IsPrimary = true)

                    foreach (var file in images)
                    {
                        string fileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                        string filePath = Path.Combine(uploadFolder, fileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(fileStream);
                        }

                        // Lưu vào bảng ProductImage
                        var productImage = new ProductImage
                        {
                            ProductId = product.ProductId,
                            ImageUrl = "/images/products/" + fileName,
                            IsPrimary = isFirstImage
                        };
                        _db.ProductImages.Add(productImage);

                        // Chỉ ảnh đầu tiên là Primary, các ảnh sau là false
                        if (isFirstImage) isFirstImage = false;
                    }
                    await _db.SaveChangesAsync();
                }

                TempData["Message"] = "Thêm sản phẩm thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.CategoryId = new SelectList(_db.Categories, "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        // 3. Sửa sản phẩm - GET
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _db.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null) return NotFound();

            ViewBag.CategoryId = new SelectList(_db.Categories, "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        // 3. Sửa sản phẩm - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product, List<IFormFile> newImages)
        {
            //if (id != product.ProductId) return NotFound();

            //if (ModelState.IsValid)
            //{
            //    try
            //    {
            //        // Cập nhật thông tin cơ bản
            //        _db.Update(product);

            //        // Xử lý thêm ảnh mới (nếu có)
            //        if (newImages != null && newImages.Count > 0)
            //        {
            //            string uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "products");
            //            foreach (var file in newImages)
            //            {
            //                string fileName = Guid.NewGuid().ToString() + "_" + file.FileName;
            //                string filePath = Path.Combine(uploadFolder, fileName);

            //                using (var fileStream = new FileStream(filePath, FileMode.Create))
            //                {
            //                    await file.CopyToAsync(fileStream);
            //                }

            //                var productImage = new ProductImage
            //                {
            //                    ProductId = product.ProductId,
            //                    ImageUrl = "/images/products/" + fileName,
            //                    IsPrimary = false // Ảnh thêm sau mặc định là ảnh phụ
            //                };
            //                _db.ProductImages.Add(productImage);
            //            }
            //        }

            //        await _db.SaveChangesAsync();
            //        TempData["Message"] = "Cập nhật sản phẩm thành công!";
            //    }
            //    catch (DbUpdateConcurrencyException)
            //    {
            //        if (!_db.Products.Any(e => e.ProductId == id)) return NotFound();
            //        else throw;
            //    }
            //    return RedirectToAction("Index");
            //}
            //ViewBag.CategoryId = new SelectList(_db.Categories, "CategoryId", "CategoryName", product.CategoryId);
            //return View(product);

            if (id != product.ProductId) return NotFound();

            // A. Bỏ qua validate các bảng liên kết để tránh lỗi ModelState.IsValid luôn False
            ModelState.Remove("Category");
            ModelState.Remove("ProductImages");
            ModelState.Remove("ProductVariants");

            if (ModelState.IsValid)
            {
                try
                {
                    // B. Lấy sản phẩm hiện tại từ Database ra
                    var existingProduct = await _db.Products.FindAsync(id);
                    if (existingProduct == null) return NotFound();

                    // C. Cập nhật từng trường thông tin (Cách an toàn nhất)
                    existingProduct.ProductName = product.ProductName;
                    existingProduct.Description = product.Description;
                    existingProduct.BasePrice = product.BasePrice;
                    existingProduct.CategoryId = product.CategoryId;
                    // Lưu ý: Không cập nhật CreatedAt để giữ nguyên ngày tạo ban đầu

                    // D. Xử lý upload thêm ảnh (nếu có)
                    if (newImages != null && newImages.Count > 0)
                    {
                        string uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "products");
                        // Đảm bảo thư mục tồn tại
                        if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);

                        foreach (var file in newImages)
                        {
                            string fileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                            string filePath = Path.Combine(uploadFolder, fileName);

                            using (var fileStream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.CopyToAsync(fileStream);
                            }

                            var productImage = new ProductImage
                            {
                                ProductId = existingProduct.ProductId,
                                ImageUrl = "/images/products/" + fileName,
                                IsPrimary = false // Ảnh thêm sau mặc định là ảnh phụ
                            };
                            _db.ProductImages.Add(productImage);
                        }
                    }

                    // E. Lưu thay đổi
                    _db.Products.Update(existingProduct);
                    await _db.SaveChangesAsync();

                    TempData["Message"] = "Cập nhật sản phẩm thành công!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    // Nếu có lỗi hệ thống, hiển thị ra màn hình
                    ModelState.AddModelError("", "Lỗi hệ thống: " + ex.Message);
                }
            }

            // Nếu validation thất bại, nạp lại danh mục để hiển thị lại form
            ViewBag.CategoryId = new SelectList(_db.Categories, "CategoryId", "CategoryName", product.CategoryId);

            // Load lại danh sách ảnh cũ để không bị mất hiển thị khi reload trang lỗi
            var productWithImages = await _db.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.ProductId == id);
            if (productWithImages != null)
            {
                product.ProductImages = productWithImages.ProductImages;
            }

            return View(product);
        }

        // 4. Xóa ảnh (Dùng AJAX hoặc gọi trực tiếp từ View Edit)
        [HttpPost]
        public async Task<IActionResult> DeleteImage(int imageId)
        {
            var image = await _db.ProductImages.FindAsync(imageId);
            if (image != null)
            {
                // Xóa file vật lý (Optional - nên làm để dọn rác server)
                /*
                var filePath = Path.Combine(_webHostEnvironment.WebRootPath, image.ImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);
                */

                _db.ProductImages.Remove(image);
                await _db.SaveChangesAsync();
            }
            return Ok(); // Trả về HTTP 200
        }

        // 5. Xóa sản phẩm
        public async Task<IActionResult> Delete(int id)
        {
            //var product = await _db.Products.FindAsync(id);
            //if (product == null) return NotFound();

            //// Kiểm tra ràng buộc (đã có đơn hàng chưa, v.v) - Tạm thời cho xóa
            //_db.Products.Remove(product);
            //await _db.SaveChangesAsync();
            //TempData["Message"] = "Xóa sản phẩm thành công";
            //return RedirectToAction("Index");
            // Bước 1: Lấy sản phẩm KÈM THEO danh sách ảnh và biến thể
            var product = await _db.Products
                .Include(p => p.ProductImages)
                .Include(p => p.ProductVariants) // Load luôn biến thể để xóa (tránh lỗi FK tiếp theo)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại!";
                return RedirectToAction("Index");
            }

            // Bước 2: (QUAN TRỌNG) Kiểm tra xem sản phẩm đã từng được đặt hàng chưa?
            // Nếu xóa sản phẩm đã có đơn hàng -> Lịch sử đơn hàng sẽ bị lỗi hoặc Database lại báo lỗi FK OrderItems.
            var isOrdered = await _db.OrderItems
                .Include(oi => oi.Variant)
                .AnyAsync(oi => oi.Variant.ProductId == id);

            if (isOrdered)
            {
                TempData["Error"] = "Không thể xóa! Sản phẩm này đã có trong đơn hàng của khách.";
                return RedirectToAction("Index");
            }

            try
            {
                // Bước 3: Xóa file ảnh vật lý trong thư mục wwwroot (Optional - Nên làm để sạch server)
                foreach (var img in product.ProductImages)
                {
                    var filePath = Path.Combine(_webHostEnvironment.WebRootPath, img.ImageUrl.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                // Bước 4: Xóa dữ liệu trong bảng ProductImages
                _db.ProductImages.RemoveRange(product.ProductImages);

                // Bước 5: Xóa dữ liệu trong bảng ProductVariants (Size/Màu)
                _db.ProductVariants.RemoveRange(product.ProductVariants);

                // Bước 6: Cuối cùng mới xóa Sản phẩm
                _db.Products.Remove(product);

                await _db.SaveChangesAsync();
                TempData["Message"] = "Xóa sản phẩm thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}
