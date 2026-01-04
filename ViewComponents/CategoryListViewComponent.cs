using ClothingStoreWeb.Models;
using ClothingStoreWeb.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStoreWeb.ViewComponents
{
    public class CategoryListViewComponent : ViewComponent
    {
        private readonly ClothingStoreContext _db;
        public CategoryListViewComponent(ClothingStoreContext db)
        {
            _db = db;
        }
        

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // 1. Truy vấn tất cả Category từ DB
            var categories = await _db.Categories
                                      .OrderBy(c => c.CategoryName)
                                      .Select(c => new CategoryViewModel // <-- Ánh xạ sang View Model
                                      {
                                          CategoryId = c.CategoryId,
                                          CategoryName = c.CategoryName
                                      })
                                      .ToListAsync();

            // 2. Tạo đối tượng giả (Dummy Object) cho "Tất cả"
            var allCategory = new CategoryViewModel
            {
                // Đặt các thuộc tính cần thiết, ví dụ: CategoryId = 0 để dễ dàng nhận biết
                CategoryId = 0,
                CategoryName = "Tất cả"
                // Nếu có các thuộc tính khác, bạn có thể gán giá trị mặc định/null
            };

            // 3. Thêm đối tượng "Tất cả" vào đầu danh sách
            categories.Insert(0, allCategory);

            // 4. Trả về danh sách đã chỉnh sửa
            return View(categories);
        }
    }
}
