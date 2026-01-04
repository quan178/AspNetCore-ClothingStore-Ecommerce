using ClothingStoreWeb.Models;
using ClothingStoreWeb.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStoreWeb.ViewComponents
{
    public class CategoryFooterViewComponent : ViewComponent
    {
        private readonly ClothingStoreContext _db;

        public CategoryFooterViewComponent (ClothingStoreContext context)
        {
            _db = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Lấy 4-5 danh mục để hiển thị trong footer (hoặc tùy theo yêu cầu)
            var categories = await _db.Categories
                                           .Select(c => new CategoryViewModel { CategoryId = c.CategoryId, CategoryName = c.CategoryName }) // Chỉ lấy những trường cần thiết
                                           .Take(5)
                                           .ToListAsync();

            return View(categories);
        }
    }
}
