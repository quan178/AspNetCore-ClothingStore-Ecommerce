using ClothingStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ClothingStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly ClothingStoreContext _db;

        public UserController(ClothingStoreContext context)
        {
            _db = context;
        }

        // 1. Danh sách người dùng
        public async Task<IActionResult> Index()
        {
            // Lấy danh sách user kèm theo tên Role
            var users = await _db.Users
                .Include(u => u.Role)
                .OrderByDescending(u => u.UserId)
                .ToListAsync();

            return View(users);
        }

        // 2. Chỉnh sửa quyền / Khóa tài khoản - GET
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            // Load danh sách Role để chọn (Admin, Customer...)
            ViewBag.RoleId = new SelectList(_db.UserRoles, "RoleId", "RoleName", user.RoleId);

            return View(user);
        }

        // 3. Chỉnh sửa quyền / Khóa tài khoản - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User user)
        {

            // --- SỬA ĐOẠN NÀY ---
            // 1. Lấy ID người đang đăng nhập dựa trên Claim chuẩn (NameIdentifier)
            var currentUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            // 2. Chuyển đổi sang số int để so sánh
            if (int.TryParse(currentUserIdStr, out int currentUserId))
            {
                // 3. Kiểm tra: Nếu ID trùng nhau VÀ Role bị đổi khác 1 (Admin)
                if (user.UserId == currentUserId && user.RoleId != 1)
                {
                    TempData["Error"] = "CẢNH BÁO: Bạn không thể tự gỡ quyền Admin của chính mình!";

                    return RedirectToAction("Index");
                }
            }
            // Chỉ cập nhật Role và Trạng thái (Không cho đổi pass/email ở đây để bảo mật)
            var existingUser = await _db.Users.FindAsync(user.UserId);

            if (existingUser != null)
            {
                // Cập nhật Role (Quyền hạn)
                existingUser.RoleId = user.RoleId;

                // Cập nhật các thông tin khác nếu cần (Ví dụ khóa tài khoản thì đổi mật khẩu ngẫu nhiên hoặc có cột IsActive)
                // Hiện tại Model User của bạn chưa có cột "IsBlocked" nên ta tạm chỉ quản lý Role.

                // Logic mở rộng: Nếu bạn thêm cột IsActive vào DB thì gán tại đây:
                // existingUser.IsActive = user.IsActive;

                await _db.SaveChangesAsync();
                TempData["Message"] = $"Cập nhật tài khoản {existingUser.Email} thành công!";
                return RedirectToAction("Index");
            }

            TempData["Error"] = "Không tìm thấy người dùng!";
            return RedirectToAction("Index");
        }

        // 4. Xóa tài khoản (Cần cân nhắc kỹ)
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            // Kiểm tra xem user này có đơn hàng không?
            var hasOrders = await _db.Orders.AnyAsync(o => o.UserId == id);
            if (hasOrders)
            {
                TempData["Error"] = "Không thể xóa tài khoản này vì họ đã có lịch sử đơn hàng. Chỉ nên hạ quyền hoặc khóa.";
                return RedirectToAction("Index");
            }

            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
            TempData["Message"] = "Xóa tài khoản thành công!";
            return RedirectToAction("Index");
        }
    }
}
