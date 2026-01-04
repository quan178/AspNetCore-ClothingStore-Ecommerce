using ClothingStoreWeb.Helpers;
using ClothingStoreWeb.Models;
using ClothingStoreWeb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Drawing;
using System.Security.Claims;

namespace ClothingStoreWeb.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ClothingStoreContext _db;

        public CartController(ClothingStoreContext context)
        {
            _db = context;
        }

        // Hàm lấy Cart của User hiện tại
        private Cart GetCart()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr);// Lấy ID user đã đăng nhập
            var cart = _db.Carts.FirstOrDefault(c => c.UserId == userId);

            // Nếu chưa có giỏ hàng thì tạo mới
            if (cart == null)
            {
                cart = new Cart { UserId = userId };
                _db.Carts.Add(cart);
                _db.SaveChanges();
            }
            return cart;
        }
        public IActionResult Index()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr);
            // Lấy dữ liệu từ Database và map sang ViewModel
            // Query: Cart -> CartItem -> Variant -> Product -> Images
            var cartItems = _db.CartItems
                .Include(ci => ci.Cart)
                .Include(ci => ci.Variant).ThenInclude(v => v.Product).ThenInclude(p => p.ProductImages)
                .Where(ci => ci.Cart.UserId == userId)
                .Select(ci => new CartItemViewModel
                {
                    ProductId = ci.Variant.ProductId,
                    ProductName = ci.Variant.Product.ProductName,
                    // Lấy giá của biến thể
                    Price = ci.Variant.Price,
                    // Lấy ảnh chính
                    ImageUrls = ci.Variant.Product.ProductImages
                                .FirstOrDefault(img => img.IsPrimary == true) != null
                                ? ci.Variant.Product.ProductImages.FirstOrDefault(img => img.IsPrimary == true).ImageUrl
                                : "",
                    Quantity = ci.Quantity,
                    // Thông tin biến thể
                    VariantId = ci.VariantId,
                    Color = ci.Variant.Color,
                    Size = ci.Variant.Size
                })
                .ToList();

            return View(cartItems);
        }
        [HttpPost]
        public IActionResult AddToCart(int id, int quantity, string color, string size)
        {
            // Chuẩn hóa tham số: Nếu size là null thì gán bằng rỗng để dễ so sánh
            size = size ?? string.Empty;

            // 1. KIỂM TRA MÀU (Bắt buộc phải chọn màu)
            if (string.IsNullOrEmpty(color))
            {
                TempData["Message"] = "Vui lòng chọn Màu sắc!";
                return RedirectToAction("Detail", "Product", new { id = id });
            }

            // 2. TÌM BIẾN THỂ TRONG DATABASE
            // Logic: Tìm variant khớp ID, khớp Màu. 
            // Về Size: Nếu DB là null/rỗng thì so với input rỗng. Nếu DB có size thì so với size input.
            var variant = _db.ProductVariants.FirstOrDefault(pv =>
                pv.ProductId == id &&
                pv.Color == color &&
                (pv.Size == size || (pv.Size == null && size == "")) // Xử lý cả trường hợp Size trong DB là null
            );

            // 3. XỬ LÝ KẾT QUẢ TÌM KIẾM
            if (variant == null)
            {
                // Nếu không tìm thấy, có thể do người dùng quên chọn Size (đối với áo)
                // Kiểm tra xem sản phẩm này có biến thể nào CÓ Size không?
                bool productHasSize = _db.ProductVariants.Any(pv => pv.ProductId == id && !string.IsNullOrEmpty(pv.Size));

                if (productHasSize && string.IsNullOrEmpty(size))
                {
                    TempData["Message"] = "Sản phẩm này yêu cầu chọn Kích cỡ!";
                }
                else
                {
                    TempData["Message"] = "Sản phẩm phiên bản này hiện không có sẵn!";
                }

                return RedirectToAction("Detail", "Product", new { id = id });
            }

            // 3. LẤY GIỎ HÀNG CỦA USER
            var cart = GetCart();

            // 4. KIỂM TRA SẢN PHẨM ĐÃ CÓ TRONG GIỎ CHƯA (Dựa vào Database)
            var cartItem = _db.CartItems.SingleOrDefault(ci =>
                ci.CartId == cart.CartId &&
                ci.VariantId == variant.VariantId);

            if (cartItem == null)
            {
                // Nếu chưa có -> Tạo mới
                cartItem = new CartItem
                {
                    CartId = cart.CartId,
                    VariantId = variant.VariantId,
                    Quantity = quantity
                };
                _db.CartItems.Add(cartItem);
            }
            else
            {
                // Nếu có rồi -> Cộng dồn số lượng
                cartItem.Quantity += quantity;
            }

            // 5. LƯU VÀO DATABASE
            _db.SaveChanges();

            return RedirectToAction("Index");
            //var cart = cartItems;
            //var item = cart.SingleOrDefault(p => p.ProductId == id && p.Color == color && p.Size == size);
            //if (item == null)
            //{
            //    var product = _db.Products
            //        .Include(p => p.ProductImages)
            //        .SingleOrDefault(p => p.ProductId == id);
            //    if (product == null)
            //    {
            //        return Redirect("/404");
            //    }
            //    item = new CartItemViewModel
            //    {
            //        ProductId = product.ProductId,
            //        ProductName = product.ProductName,
            //        Price = variant.Price > 0 ? variant.Price : product.BasePrice,
            //        ImageUrls = product.ProductImages
            //            .Where(p => p.IsPrimary == true)
            //            .Select(p => p.ImageUrl)
            //            .FirstOrDefault() ?? "",
            //        Quantity = quantity,
            //        // Lưu thông tin biến thể
            //        VariantId = variant.VariantId,
            //        Color = color,
            //        Size = size
            //    };
            //    cart.Add(item);
            //}
            //else
            //{
            //    item.Quantity += quantity;
            //}
            //HttpContext.Session.Set(MyConstant.CART_KEY, cart);
            //return RedirectToAction("Index");
        }

        public IActionResult RemoveToCart(int id, string color, string size)
        {
            // Để xóa chính xác, ta cần tìm theo VariantId (hoặc ProductId + Color + Size)
            // Vì CartItem lưu VariantId, ta nên tìm Variant trước

            size = size ?? string.Empty;
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr);
            // Tìm biến thể tương ứng
            var variant = _db.ProductVariants.FirstOrDefault(pv =>
                pv.ProductId == id &&
                pv.Color == color &&
                (pv.Size == size || (pv.Size == null && size == ""))
            );

            if (variant != null)
            {
                // Tìm CartItem trong DB của User này
                var cartItem = _db.CartItems
                    .Include(c => c.Cart)
                    .FirstOrDefault(ci =>
                        ci.Cart.UserId == userId &&
                        ci.VariantId == variant.VariantId);

                if (cartItem != null)
                {
                    _db.CartItems.Remove(cartItem);
                    _db.SaveChanges();
                }
            }

            return RedirectToAction("Index");
            //var cart = cartItems;
            //var item = cart.SingleOrDefault(p => p.ProductId == id);
            //if (item != null)
            //{
            //    cart.Remove(item);
            //    HttpContext.Session.Set(MyConstant.CART_KEY, cart);
            //}
            //return RedirectToAction("Index");
        }
        // Cập nhật số lượng (AJAX hoặc Form Post)
        [HttpPost]
        public IActionResult UpdateQuantity(int variantId, int quantity)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr);
            var cartItem = _db.CartItems
                    .Include(c => c.Cart)
                    .FirstOrDefault(ci => ci.Cart.UserId == userId && ci.VariantId == variantId);

            if (cartItem != null)
            {
                cartItem.Quantity = quantity;
                _db.SaveChanges();
            }
            return RedirectToAction("Index");
        }
        [HttpGet]
        public IActionResult Checkout()
        {
            var cart = GetCart(); // Hàm GetCart() bạn đã viết ở bước trước
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr);

            // Lấy chi tiết sản phẩm trong giỏ
            var cartItems = _db.CartItems
                .Include(ci => ci.Variant).ThenInclude(v => v.Product)
                .Where(ci => ci.Cart.UserId == userId)
                .Select(ci => new CartItemViewModel
                {
                    ProductId = ci.Variant.ProductId,
                    ProductName = ci.Variant.Product.ProductName,
                    Price = ci.Variant.Price,
                    Quantity = ci.Quantity,
                    VariantId = ci.VariantId,
                    Color = ci.Variant.Color,
                    Size = ci.Variant.Size
                }).ToList();

            // Nếu giỏ hàng rỗng, không cho vào trang thanh toán
            if (cartItems.Count == 0)
            {
                return RedirectToAction("Index");
            }

            var checkoutVM = new CheckoutViewModel
            {
                CartItems = cartItems,
                GrandTotal = cartItems.Sum(x => x.TotalPrice)
            };

            return View(checkoutVM);
        }

        [HttpPost]
        public IActionResult Checkout(CheckoutViewModel model)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr);

            // Lấy lại danh sách hàng để tính toán lại (tránh hack giá từ client)
            var cartItems = _db.CartItems
                .Include(ci => ci.Variant)
                .Where(ci => ci.Cart.UserId == userId).ToList();

            if (cartItems.Count == 0) return RedirectToAction("Index");

            // 1. Tạo đơn hàng (Order)
            var order = new Order
            {
                UserId = userId,
                // Lưu thông tin giao hàng vào cột ShippingAddress (hoặc tách cột nếu DB có)
                ShippingAddress = $"{model.FullName}, {model.Address}, Tel: {model.PhoneNumber}, Note: {model.Note}",
                TotalAmount = cartItems.Sum(c => c.Quantity * c.Variant.Price),
                OrderStatus = "Pending", // Trạng thái chờ xử lý
                CreatedAt = DateTime.Now
            };

            _db.Orders.Add(order);
            _db.SaveChanges(); // Lưu để lấy OrderId

            // 2. Tạo chi tiết đơn hàng (OrderItems)
            foreach (var item in cartItems)
            {
                var orderItem = new OrderItem
                {
                    OrderId = order.OrderId,
                    VariantId = item.VariantId,
                    Quantity = item.Quantity,
                    UnitPrice = item.Variant.Price
                };
                _db.OrderItems.Add(orderItem);

                // Trừ tồn kho (Optional - nên làm)
                // item.Variant.Stock -= item.Quantity;
            }

            // 3. Xóa giỏ hàng sau khi đặt thành công
            _db.CartItems.RemoveRange(cartItems);
            _db.SaveChanges();

            TempData["Message 2"] = "Đặt hàng thành công!";
            return RedirectToAction("OrderSuccess", new {id = order.OrderId} ); // Hoặc trang OrderSuccess
        }

        public IActionResult OrderSuccess(int id)
        {
            // Truyền OrderId sang View để hiển thị cho khách biết
            return View(id);
        }
    }
}
