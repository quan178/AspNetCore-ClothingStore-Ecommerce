using ClothingStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrderController : Controller
    {
        private readonly ClothingStoreContext _db;

        public OrderController(ClothingStoreContext context)
        {
            _db = context;
        }

        // 1. Danh sách đơn hàng
        public async Task<IActionResult> Index()
        {
            var orders = await _db.Orders
                .Include(o => o.User) // Kèm thông tin người mua
                .OrderByDescending(o => o.CreatedAt) // Mới nhất lên đầu
                .ToListAsync();

            return View(orders);
        }

        // 2. Xem chi tiết đơn hàng
        public async Task<IActionResult> ViewOrder(int id)
        {
            var order = await _db.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Variant)
                .ThenInclude(v => v.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // 3. Cập nhật trạng thái đơn hàng
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int orderId, string status)
        {
            var order = await _db.Orders.FindAsync(orderId);
            if (order != null)
            {
                order.OrderStatus = status;
                await _db.SaveChangesAsync();
                TempData["Message"] = "Cập nhật trạng thái đơn hàng thành công!";
            }
            return RedirectToAction("ViewOrder", new { id = orderId });
        }

    }
}
