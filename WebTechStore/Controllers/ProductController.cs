using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebTechStore.Models;

namespace WebTechStore.Controllers
{
    public class ProductController : Controller
    {
        private DBTECHSTOREEntities db = new DBTECHSTOREEntities();
        public ActionResult Details(int id)
        {
            var product = db.Product.Include("Category").FirstOrDefault(p => p.ProductID == id);
            if (product == null)
            {
                return HttpNotFound();
            }

            var relatedProducts = db.Product.Include("Category")
                                   .Where(p => p.CategoryID == product.CategoryID && p.ProductID != id)
                                   .Take(4)
                                   .ToList();

            var viewModel = new ProductDetailsViewModel
            {
                Product = product,
                RelatedProducts = relatedProducts
            };

            return View(viewModel);
        }

        public ActionResult Search(string keyword, int? categoryId)
        {
            var products = db.Product.Include("Category").AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
            {
                products = products.Where(p => p.ProductName.Contains(keyword) ||
                                              p.ProductDecription.Contains(keyword));
            }

            if (categoryId.HasValue)
            {
                products = products.Where(p => p.CategoryID == categoryId);
            }

            var viewModel = new SearchViewModel
            {
                Products = products.ToList(),
                SearchKeyword = keyword,
                Categories = db.Category.ToList(),
                SelectedCategoryId = categoryId
            };

            return View(viewModel);
        }
    }
}