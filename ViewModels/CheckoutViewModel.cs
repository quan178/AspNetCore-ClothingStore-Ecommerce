namespace ClothingStoreWeb.ViewModels
{
    public class CheckoutViewModel
    {
        // Danh sách sản phẩm để hiển thị bên phải màn hình
        public List<CartItemViewModel> CartItems { get; set; }
        public decimal GrandTotal { get; set; }

        // Thông tin người mua hàng (Form bên trái)
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string Address { get; set; }
        public string Note { get; set; }
    }
}
