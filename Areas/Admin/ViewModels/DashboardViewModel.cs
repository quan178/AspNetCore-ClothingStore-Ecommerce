using ClothingStoreWeb.Models;

namespace ClothingStoreWeb.Areas.Admin.ViewModels
{
    public class DashboardViewModel
    {
        // Các con số thống kê
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public int TotalProducts { get; set; }
        public int TotalUsers { get; set; }
        public decimal MonthlyRevenue { get; set; }

        // Các danh sách hiển thị
        public List<Order> RecentOrders { get; set; }
        public List<ProductVariant> LowStockProducts { get; set; }
    }
}
