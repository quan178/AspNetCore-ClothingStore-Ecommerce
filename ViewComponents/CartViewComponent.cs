using ClothingStoreWeb.Helpers;
using ClothingStoreWeb.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ClothingStoreWeb.ViewComponents
{
    public class CartViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            var cart = HttpContext.Session.Get<List<CartItemViewModel>>
            (MyConstant.CART_KEY) ?? new List<CartItemViewModel>();

            return View(new ShowCartViewModel
            {
                Quantity = cart.Count,
                Total = cart.Sum(p => p.TotalPrice)
            });
        }
    }
}
