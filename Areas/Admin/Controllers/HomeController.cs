using ClothingStoreWeb.Areas.Admin.ViewModels;
using ClothingStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HomeController : Controller
    {
        private readonly ClothingStoreContext _db;

        public HomeController(ClothingStoreContext context)
        {
            _db = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Tính toán các số liệu thống kê
            var totalOrders = await _db.Orders.CountAsync();
            var pendingOrders = await _db.Orders.CountAsync(o => o.OrderStatus == "Pending");
            var totalProducts = await _db.Products.CountAsync();
            var totalUsers = await _db.Users.CountAsync(u => u.RoleId == 3); // Giả sử 3 là Khách hàng

            // Doanh thu tháng hiện tại (Chỉ tính đơn đã hoàn thành hoặc đang giao)
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            var monthlyRevenue = await _db.Orders
                .Where(o => o.CreatedAt.HasValue
                            && o.CreatedAt.Value.Month == currentMonth
                            && o.CreatedAt.Value.Year == currentYear
                            && o.OrderStatus != "Cancelled") // Không tính đơn hủy
                .SumAsync(o => o.TotalAmount);

            // 2. Lấy 5 đơn hàng mới nhất
            var recentOrders = await _db.Orders
                .Include(o => o.User)
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .ToListAsync();

            // 3. Lấy danh sách sản phẩm sắp hết hàng (Stock <= 5)
            // Cần Include ngược lên Product để lấy tên sản phẩm
            var lowStockProducts = await _db.ProductVariants
                .Include(v => v.Product)
                .Where(v => v.Stock <= 5)
                .OrderBy(v => v.Stock)
                .Take(5)
                .ToListAsync();

            // 4. Đóng gói vào ViewModel
            var dashboardData = new DashboardViewModel
            {
                TotalOrders = totalOrders,
                PendingOrders = pendingOrders,
                TotalProducts = totalProducts,
                TotalUsers = totalUsers,
                MonthlyRevenue = monthlyRevenue,
                RecentOrders = recentOrders,
                LowStockProducts = lowStockProducts
            };

            return View(dashboardData);
        }
    }
}
