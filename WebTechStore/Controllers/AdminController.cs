using System;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;
using WebTechStore.Models;

public class AdminController : Controller
{
    private DBTECHSTOREEntities db = new DBTECHSTOREEntities();

    // GET: Admin/Login
    [AllowAnonymous]
    public ActionResult Login()
    {
        return View();
    }

    // POST: Admin/Login
    [HttpPost]
    [AllowAnonymous]
    public ActionResult Login(string username, string password)
    {
        var user = db.User.FirstOrDefault(u => u.Username == username && u.Password == password && u.UserRole == "A");
        if (user != null)
        {
            FormsAuthentication.SetAuthCookie(username, false);
            Session["AdminUsername"] = username;
            return RedirectToAction("Index");
        }
        else
        {
            ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không đúng!";
            return View();
        }
    }

    // GET: Admin/Index
    [Authorize]
    public ActionResult Index()
    {
        var model = new AdminDashboardViewModel
        {
            TotalUsers = db.User.Count(),
            TotalOrders = db.Order.Count(),
            TotalProducts = db.Product.Count(),
            TotalCategories = db.Category.Count()
        };
        return View(model);
    }

    // GET: Admin/Logout
    public ActionResult Logout()
    {
        FormsAuthentication.SignOut();
        Session.Clear();
        return RedirectToAction("Login");
    }

    #region Quản lý tài khoản
    // GET: Admin/QuanLyTaiKhoan
    [Authorize]
    public ActionResult QuanLyTaiKhoan()
    {
        var users = db.User.Where(u => u.UserRole == "C").ToList(); // Chỉ hiển thị customer
        return View(users);
    }

    // GET: Admin/EditTaiKhoan/username
    [Authorize]
    public ActionResult EditTaiKhoan(string id)
    {
        var user = db.User.Find(id);
        if (user == null)
        {
            return HttpNotFound();
        }
        return View(user);
    }

    // POST: Admin/EditTaiKhoan
    [HttpPost]
    [Authorize]
    public ActionResult EditTaiKhoan(User user)
    {
        if (ModelState.IsValid)
        {
            db.Entry(user).State = EntityState.Modified;
            db.SaveChanges();
            return RedirectToAction("QuanLyTaiKhoan");
        }
        return View(user);
    }

    // GET: Admin/DeleteTaiKhoan/username
    [Authorize]
    public ActionResult DeleteTaiKhoan(string id)
    {
        var user = db.User.Find(id);
        if (user == null)
        {
            return HttpNotFound();
        }
        return View(user);
    }

    // POST: Admin/DeleteTaiKhoan/username
    [HttpPost, ActionName("DeleteTaiKhoan")]
    [Authorize]
    public ActionResult DeleteTaiKhoanConfirmed(string id)
    {
        var user = db.User.Find(id);
        var customer = db.Customer.FirstOrDefault(c => c.Username == id);

        if (customer != null)
        {
            db.Customer.Remove(customer);
        }

        db.User.Remove(user);
        db.SaveChanges();
        return RedirectToAction("QuanLyTaiKhoan");
    }
    #endregion

    #region Quản lý đơn hàng
    // GET: Admin/QuanLyDonHang
    [Authorize]
    public ActionResult QuanLyDonHang()
    {
        var orders = db.Order.Include("Customer").ToList();
        return View(orders);
    }

    // GET: Admin/EditDonHang/id
    [Authorize]
    public ActionResult EditDonHang(int id)
    {
        var order = db.Order.Find(id);
        if (order == null)
        {
            return HttpNotFound();
        }
        return View(order);
    }

    // POST: Admin/EditDonHang
    [HttpPost]
    [Authorize]
    public ActionResult EditDonHang(Order order)
    {
        if (ModelState.IsValid)
        {
            db.Entry(order).State = EntityState.Modified;
            db.SaveChanges();
            return RedirectToAction("QuanLyDonHang");
        }
        return View(order);
    }

    // GET: Admin/ChiTietDonHang/id
    [Authorize]
    public ActionResult ChiTietDonHang(int id)
    {
        var orderDetails = db.OrderDetail.Where(od => od.OrderID == id).Include("Product").ToList();
        ViewBag.Order = db.Order.Find(id);
        return View(orderDetails);
    }
    #endregion

    #region Quản lý sản phẩm
    // GET: Admin/QuanLySanPham
    [Authorize]
    public ActionResult QuanLySanPham()
    {
        var products = db.Product.Include("Category").ToList();
        return View(products);
    }

    // GET: Admin/ThemSanPham
    [Authorize]
    public ActionResult ThemSanPham()
    {
        ViewBag.CategoryID = new SelectList(db.Category, "CategoryID", "CategoryName");
        return View();
    }

    // POST: Admin/ThemSanPham
    [HttpPost]
    [Authorize]
    public ActionResult ThemSanPham(Product product)
    {
        if (ModelState.IsValid)
        {
            db.Product.Add(product);
            db.SaveChanges();
            return RedirectToAction("QuanLySanPham");
        }
        ViewBag.CategoryID = new SelectList(db.Category, "CategoryID", "CategoryName", product.CategoryID);
        return View(product);
    }

    // GET: Admin/EditSanPham/id
    [Authorize]
    public ActionResult EditSanPham(int id)
    {
        var product = db.Product.Find(id);
        if (product == null)
        {
            return HttpNotFound();
        }
        ViewBag.CategoryID = new SelectList(db.Category, "CategoryID", "CategoryName", product.CategoryID);
        return View(product);
    }

    // POST: Admin/EditSanPham
    [HttpPost]
    [Authorize]
    public ActionResult EditSanPham(Product product)
    {
        if (ModelState.IsValid)
        {
            db.Entry(product).State = EntityState.Modified;
            db.SaveChanges();
            return RedirectToAction("QuanLySanPham");
        }
        ViewBag.CategoryID = new SelectList(db.Category, "CategoryID", "CategoryName", product.CategoryID);
        return View(product);
    }

    // GET: Admin/DeleteSanPham/id
    [Authorize]
    public ActionResult DeleteSanPham(int id)
    {
        var product = db.Product.Find(id);
        if (product == null)
        {
            return HttpNotFound();
        }
        return View(product);
    }

    // POST: Admin/DeleteSanPham/id
    [HttpPost, ActionName("DeleteSanPham")]
    [Authorize]
    public ActionResult DeleteSanPhamConfirmed(int id)
    {
        var product = db.Product.Find(id);
        db.Product.Remove(product);
        db.SaveChanges();
        return RedirectToAction("QuanLySanPham");
    }
    #endregion

    #region Quản lý danh mục
    // GET: Admin/QuanLyDanhMuc
    [Authorize]
    public ActionResult QuanLyDanhMuc()
    {
        var categories = db.Category.ToList();
        var model = categories.Select(c => new CategoryViewModel
        {
            CategoryID = c.CategoryID,
            CategoryName = c.CategoryName,
            ProductCount = db.Product.Count(p => p.CategoryID == c.CategoryID)
        }).ToList();

        return View(model);
    }
    [Authorize]
    public ActionResult ThemDanhMuc()
    {
        return View();
    }

    // POST: Admin/ThemDanhMuc
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public ActionResult ThemDanhMuc(Category category)
    {
        if (ModelState.IsValid)
        {
            // Kiểm tra trùng tên danh mục
            if (db.Category.Any(c => c.CategoryName.ToLower() == category.CategoryName.ToLower()))
            {
                ModelState.AddModelError("", "Tên danh mục đã tồn tại!");
                return View(category);
            }

            db.Category.Add(category);
            db.SaveChanges();
            TempData["SuccessMessage"] = "Thêm danh mục thành công!";
            return RedirectToAction("QuanLyDanhMuc");
        }
        return View(category);
    }

    // GET: Admin/SuaDanhMuc/id
    [Authorize]
    public ActionResult SuaDanhMuc(int id)
    {
        var category = db.Category.Find(id);
        if (category == null)
        {
            return HttpNotFound();
        }
        return View(category);
    }

    // POST: Admin/SuaDanhMuc
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public ActionResult SuaDanhMuc(Category category)
    {
        if (ModelState.IsValid)
        {
            
            if (db.Category.Any(c => c.CategoryName.ToLower() == category.CategoryName.ToLower() && c.CategoryID != category.CategoryID))
            {
                ModelState.AddModelError("", "Tên danh mục đã tồn tại!");
                return View(category);
            }

            db.Entry(category).State = EntityState.Modified;
            db.SaveChanges();
            TempData["SuccessMessage"] = "Cập nhật danh mục thành công!";
            return RedirectToAction("QuanLyDanhMuc");
        }
        return View(category);
    }

    // GET: Admin/XoaDanhMuc/id
    [Authorize]
    public ActionResult XoaDanhMuc(int id)
    {
        var category = db.Category.Find(id);
        if (category == null)
        {
            return HttpNotFound();
        }

        // Kiểm tra danh mục có sản phẩm không
        var productCount = db.Product.Count(p => p.CategoryID == id);
        ViewBag.ProductCount = productCount;

        return View(category);
    }

    // POST: Admin/XoaDanhMuc/id
    [HttpPost, ActionName("XoaDanhMuc")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public ActionResult XoaDanhMucConfirmed(int id)
    {
        var category = db.Category.Find(id);

        // Kiểm tra nếu danh mục có sản phẩm thì không cho xóa
        var productCount = db.Product.Count(p => p.CategoryID == id);
        if (productCount > 0)
        {
            TempData["ErrorMessage"] = "Không thể xóa danh mục vì có sản phẩm đang sử dụng!";
            return RedirectToAction("QuanLyDanhMuc");
        }

        db.Category.Remove(category);
        db.SaveChanges();
        TempData["SuccessMessage"] = "Xóa danh mục thành công!";
        return RedirectToAction("QuanLyDanhMuc");
    }
    #endregion
}
