namespace ClothingStoreWeb.ViewModels
{
    public class CartItemViewModel
    {
        public int ProductId { get; set; }
        public int VariantId { get; set; }
        public string ProductName { get; set; }
        public string? Color { get; set; }
        public string? Size { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal TotalPrice => Price * Quantity;
        public string ImageUrls { get; set; } = null!;

    }
}
