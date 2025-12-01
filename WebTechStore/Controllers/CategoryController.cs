using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebTechStore.Models;

namespace WebTechStore.Controllers
{
    public class CategoryController : Controller
    {
        private DBTECHSTOREEntities db = new DBTECHSTOREEntities();

        // GET: /Category/Products/1 - Hiển thị sản phẩm theo danh mục
        public ActionResult Products(int id, string sortOrder = "newest")
        {
            var category = db.Category.Find(id);
            if (category == null)
            {
                return HttpNotFound();
            }

            var products = db.Product.Include("Category")
                            .Where(p => p.CategoryID == id);

            switch (sortOrder)
            {
                case "price_asc":
                    products = products.OrderBy(p => p.ProductPrice);
                    break;
                case "price_desc":
                    products = products.OrderByDescending(p => p.ProductPrice);
                    break;
                case "name":
                    products = products.OrderBy(p => p.ProductName);
                    break;
                default: // newest
                    products = products.OrderByDescending(p => p.ProductID);
                    break;
            }

            var viewModel = new CategoryProductsViewModel
            {
                Category = category,
                Products = products.ToList(),
                SortOrder = sortOrder,
                RelatedCategories = db.Category.Where(c => c.CategoryID != id).Take(4).ToList()
            };

            return View(viewModel);
        }

        public ActionResult All()
        {
            var categories = db.Category.ToList();
            var viewModel = categories.Select(c => new CategoryWithCountViewModel
            {
                CategoryID = c.CategoryID,
                CategoryName = c.CategoryName,
                ProductCount = db.Product.Count(p => p.CategoryID == c.CategoryID)
            }).ToList();

            return View(viewModel);
        }
    }

 
}