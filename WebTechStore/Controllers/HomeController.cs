using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebTechStore.Models;

namespace WebTechStore.Controllers
{
    public class HomeController : Controller
    {
        private DBTECHSTOREEntities db = new DBTECHSTOREEntities();

        // GET: /Home/Index - Trang chủ
        public ActionResult Index()
        {
            // Tạo đối tượng HomeViewModel
            var viewModel = new HomeViewModel
            {
                FeaturedProducts = db.Product.Include("Category")
                                            .OrderByDescending(p => p.ProductID)
                                            .Take(8)
                                            .ToList(),
                Categories = db.Category.ToList()
            };

            return View(viewModel); // Truyền HomeViewModel
        }

        // GET: /Home/About - Giới thiệu
        public ActionResult About()
        {
            return View();
        }

        // GET: /Home/Contact - Liên hệ
        public ActionResult Contact()
        {
            return View();
        }


        [HttpPost]
        [Authorize]
        public JsonResult ToggleWishlist(int productId)
        {
            try
            {
                var username = User.Identity.Name;
                // Logic thêm/xóa wishlist (cần tạo bảng Wishlist nếu cần)
                // Tạm thời trả về success
                return Json(new
                {
                    success = true,
                    isInWishlist = true
                });
            }
            catch
            {
                return Json(new { success = false });
            }
        }

    }
}