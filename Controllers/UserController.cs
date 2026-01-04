using ClothingStoreWeb.Models;
using ClothingStoreWeb.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ClothingStoreWeb.Controllers
{
    public class UserController : Controller
    {
        private readonly ClothingStoreContext _db;

        public UserController(ClothingStoreContext context)
        {
            _db = context;
        }
        #region Register
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Kiểm tra xem Email hoặc Username đã tồn tại chưa
                var existingUser = _db.Users.FirstOrDefault(u => u.Email == model.Email);
                if (existingUser != null)
                {
                    ModelState.AddModelError("", "Email hoặc Tên tài khoản đã được sử dụng.");
                    return View(model);
                }

                // 2. Mã hóa mật khẩu (Hashing)
                // Sử dụng BCrypt để tạo chuỗi hash từ mật khẩu người dùng nhập
                string salt = BCrypt.Net.BCrypt.GenerateSalt(12);
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(model.Password, salt);

                // 3. Tạo đối tượng User mới
                var newUser = new User
                {
                    FullName = model.FullName,
                    Email = model.Email,
                    Phone = model.Phone,
                    Address = model.Address,
                    RoleId = 3, //Xử lý sau : 1-Admin; 2-Staff; 3-Customer
                    PasswordHash = hashedPassword // Lưu chuỗi đã mã hóa
                };

                // 4. Lưu vào Database
                _db.Users.Add(newUser);
                _db.SaveChanges();

                // 5. Thông báo và chuyển hướng
                TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }

            // Nếu dữ liệu không hợp lệ (ví dụ: mật khẩu ngắn), trả về View cũ để hiện lỗi
            return View(model);
        }
        #endregion

        #region Login
        // Action Login (Ví dụ placeholder)
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1. Tìm User theo Email
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null)
            {
                ModelState.AddModelError("", "Tài khoản không tồn tại hoặc mật khẩu không đúng.");
                return View(model);
            }

            // 2. BƯỚC QUAN TRỌNG: SO SÁNH MẬT KHẨU (VERIFY)
            // BCrypt.Verify(Mật khẩu thô người dùng nhập, Hash đã lưu trong DB)
            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash);

            if (isPasswordValid)
            {
                // 3. Đăng nhập thành công (Tạo Claim và Cookie)
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.Role, user.RoleId == 1 ? "Admin" : "Customer"), // Dùng để phân quyền sau này
                };

                var claimsIdentity = new ClaimsIdentity(
                    claims, CookieAuthenticationDefaults.AuthenticationScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true, // Ghi nhớ đăng nhập
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(24)
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                // Chuyển hướng đến trang chính sau khi đăng nhập thành công
                return RedirectToAction("Index", "Product");
            }

            // 4. Mật khẩu không đúng
            ModelState.AddModelError("", "Tài khoản không tồn tại hoặc mật khẩu không đúng.");
            return View(model);
        }
        #endregion 

        [HttpPost] // Nên dùng POST để tránh lỗi bảo mật CSRF
        [ValidateAntiForgeryToken] // Bảo vệ hành động POST
        public async Task<IActionResult> Logout()
        {
            // Xóa Cookie xác thực (Logout)
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            // Chuyển hướng người dùng về trang chủ (Home)
            return RedirectToAction("Login", "User");
            // Hoặc bạn có thể chuyển về trang đăng nhập: return RedirectToAction("Login", "User");
        }

        [Authorize]
        public IActionResult OrderHistory()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr);

            // Lấy danh sách đơn hàng của User, sắp xếp giảm dần theo ngày (mới nhất lên đầu)
            var orders = _db.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();

            return View(orders);
        }

        [Authorize]
        public IActionResult OrderDetail(int id)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr);

            // Lấy chi tiết đơn hàng, kèm theo thông tin sản phẩm
            var order = _db.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Variant)
                .ThenInclude(v => v.Product)
                .ThenInclude(p => p.ProductImages)
                .FirstOrDefault(o => o.OrderId == id && o.UserId == userId);

            if (order == null)
            {
                return RedirectToAction("OrderHistory");
            }

            return View(order);
        }

        [Authorize]
        public IActionResult Profile()
        {
            // 1. Lấy ID của user đang đăng nhập từ Cookie/Session
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // 2. Chuyển đổi sang int (vì Database bạn dùng int)
            int userId = int.Parse(userIdStr);

            // 3. Tìm user trong Database
            var user = _db.Users.FirstOrDefault(u => u.UserId == userId);

            if (user == null)
            {
                return RedirectToAction("Login");
            }

            // 4. Trả về View kèm thông tin User
            return View(user);
        }

        [Authorize]
        public IActionResult CancelOrder(int id)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr);

            // 1. Tìm đơn hàng trong DB
            var order = _db.Orders
                .Include(o => o.OrderItems) // Kèm chi tiết để hoàn lại kho (nếu cần)
                .FirstOrDefault(o => o.OrderId == id && o.UserId == userId);

            if (order == null)
            {
                return RedirectToAction("OrderHistory");
            }

            // 2. Kiểm tra trạng thái: Chỉ cho hủy nếu đang "Pending"
            if (order.OrderStatus == "Pending")
            {
                order.OrderStatus = "Cancelled"; // Chuyển trạng thái thành Đã hủy

                // (Tùy chọn) Hoàn lại số lượng tồn kho nếu bạn đã trừ khi đặt hàng
                /*
                foreach (var item in order.OrderItems)
                {
                    var variant = _db.ProductVariants.Find(item.VariantId);
                    if (variant != null)
                    {
                        variant.Stock += item.Quantity;
                    }
                }
                */

                _db.SaveChanges();
                TempData["Message"] = "Đơn hàng đã được hủy thành công!";
            }
            else
            {
                TempData["Error"] = "Không thể hủy đơn hàng này (Đã xử lý hoặc đang giao).";
            }

            return RedirectToAction("OrderHistory");
        }
    }
}
