using ClothingStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CategoryController : Controller
    {
        private readonly ClothingStoreContext _db;

        public CategoryController(ClothingStoreContext context)
        {
            _db = context;
        }

        // 1. Danh sách danh mục
        public async Task<IActionResult> Index()
        {
            var categories = await _db.Categories.ToListAsync();
            return View(categories);
        }

        // 2. Thêm mới - Hiển thị Form
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // 2. Thêm mới - Xử lý dữ liệu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category category)
        {
            if (ModelState.IsValid)
            {
                _db.Categories.Add(category);
                await _db.SaveChangesAsync();
                TempData["Message"] = "Tạo danh mục mới thành công!";
                return RedirectToAction("Index");
            }
            return View(category);
        }

        // 3. Chỉnh sửa - Hiển thị Form
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _db.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }
            return View(category);
        }

        // 3. Chỉnh sửa - Xử lý dữ liệu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Category category)
        {
            if (ModelState.IsValid)
            {
                _db.Categories.Update(category);
                await _db.SaveChangesAsync();
                TempData["Message"] = "Cập nhật danh mục thành công!";
                return RedirectToAction("Index");
            }
            return View(category);
        }

        // 4. Xóa danh mục
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _db.Categories.FindAsync(id);
            if (category == null)
            {
                TempData["Error"] = "Danh mục không tồn tại!";
                return RedirectToAction("Index");
            }

            // Kiểm tra xem danh mục có đang chứa sản phẩm không?
            var hasProduct = await _db.Products.AnyAsync(p => p.CategoryId == id);
            if (hasProduct)
            {
                TempData["Error"] = "Không thể xóa danh mục này vì đang có sản phẩm bên trong!";
            }
            else
            {
                _db.Categories.Remove(category);
                await _db.SaveChangesAsync();
                TempData["Message"] = "Xóa danh mục thành công!";
            }

            return RedirectToAction("Index");
        }
    }
}
