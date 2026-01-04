using ClothingStoreWeb.Models;
using ClothingStoreWeb.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClothingStoreWeb.Controllers
{
    public class ProductController : Controller
    {
        private readonly ClothingStoreContext _db;

        public ProductController(ClothingStoreContext context) {
            _db = context;
        }
        public IActionResult Index(int? categoryid)
        {
            var product = _db.Products.AsQueryable();
            if (categoryid.HasValue)
            { 
                product = product.Where(p => p.CategoryId == categoryid.Value);
            }
            var result = product.Select(p => new ProductItemViewModel
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                Description = p.Description ?? "",
                BasePrice = p.BasePrice,
                ImageUrls = p.ProductImages
                    .Where(p => p.IsPrimary == true)
                    .Select(p => p.ImageUrl)
                    .FirstOrDefault() ?? ""
            });
            return View(result);
        }

        public IActionResult Search(string? query)
        {
            var product = _db.Products.AsQueryable();
            if (query != null)
            {
                product = product.Where(p => p.ProductName.Contains(query));
            }
            var result = product.Select(p => new ProductItemViewModel
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                Description = p.Description ?? "",
                BasePrice = p.BasePrice,
                ImageUrls = p.ProductImages
                    .Where(p => p.IsPrimary == true)
                    .Select(p => p.ImageUrl)
                    .FirstOrDefault() ?? ""
            });
            return View(result);
        }

        public IActionResult Detail(int id)
        {
            var data = _db.Products
                .Include(p => p.ProductVariants)
                .Include(p => p.ProductImages)
                .Include (p => p.Category)
                .SingleOrDefault(p => p.ProductId == id);

            if(data == null)
            {
                return Redirect("/404");
            }


            // --- Bổ sung: Lấy danh sách sản phẩm liên quan ---
            var relatedProductsData = _db.Products
                .Where(p => p.CategoryId == data.CategoryId) // Cùng Category
                .Where(p => p.ProductId != data.ProductId)   // Loại bỏ sản phẩm hiện tại
                .Include(p => p.ProductImages)
                .Take(4) // Lấy tối đa 4 sản phẩm (hoặc số lượng tùy ý)
                .ToList();

            var relatedProducts = relatedProductsData.Select(p => new ProductItemViewModel
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                BasePrice = p.BasePrice,
                // Lấy ảnh chính đầu tiên (hoặc ảnh bất kỳ nếu không có ảnh chính)
                ImageUrls = p.ProductImages
                    .Where(p => p.IsPrimary == true)
                    .Select(p => p.ImageUrl)
                    .FirstOrDefault() ?? ""
            }).ToList();

            // Lọc và chuyển đổi dữ liệu ảnh
            var allImages = data.ProductImages;
            var result = new ProductDetailViewModel
            {
                ProductId = data.ProductId,
                ProductName = data.ProductName,
                ProductDescription = data.Description ?? string.Empty,
                BasePrice = data.BasePrice,
                CategoryName = data.Category.CategoryName,
                CategoryId = data.Category.CategoryId,
                Variants = data.ProductVariants.Select(v => new ProductVariant {
                    VariantId = v.VariantId,
                    Color = v.Color,
                    Size = v.Size,
                    Price = v.Price,
                    Stock = v.Stock,
                    Sku = v.Sku,
                }).ToList(),


                //ImageUrls = data.ProductImages.Select(i => i.ImageUrl).ToList()
                // 1. Lấy Ảnh Chính (IsPrimary == 1)
                PrimaryImageUrl = allImages
                    .FirstOrDefault(img => img.IsPrimary == true)?.ImageUrl ?? "",
                // ?.ImageUrl: Đảm bảo không bị lỗi nếu không tìm thấy ảnh chính nào

                // 2. Lấy Danh sách Ảnh Phụ (IsPrimary == 0)
                SecondaryImageUrls = allImages
                    .Where(img => img.IsPrimary == false)
                    .Select(img => img.ImageUrl)
                    .ToList(),
                // **Gán danh sách sản phẩm liên quan vào ViewModel**
                RelatedProducts = relatedProducts
            };
            return View(result);
        }
    }
}
