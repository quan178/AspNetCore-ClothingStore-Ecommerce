using ClothingStoreWeb.Models;

namespace ClothingStoreWeb.ViewModels
{
    public class ProductDetailViewModel
    {
        public int ProductId { get; set; }
        public int CategoryId { get; set; }
        public string ProductName { get; set; }
        public string ProductDescription { get; set; }
        public decimal BasePrice { get; set; }
        public string CategoryName { get; set; }

        public string PrimaryImageUrl { get; set; }

        // Danh sách Ảnh Phụ
        public List<string> SecondaryImageUrls { get; set; }
        public List<ProductVariant> Variants { get; set; }
        public List<ProductItemViewModel> RelatedProducts { get; set; }

    }
}
