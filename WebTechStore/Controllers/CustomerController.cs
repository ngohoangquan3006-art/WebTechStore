using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;
using WebTechStore.Models;

public class CustomerController : Controller
{
    private DBTECHSTOREEntities db = new DBTECHSTOREEntities();

    // GET: Customer/Login
    public ActionResult Login()
    {
        return View();
    }

    // POST: Customer/Login
    [HttpPost]
    public ActionResult Login(string username, string password, string returnUrl)
    {
        var user = db.User.FirstOrDefault(u => u.Username == username && u.Password == password && u.UserRole == "C");

        if (user != null)
        {
            // Đăng nhập thành công
            FormsAuthentication.SetAuthCookie(username, false);
            Session["CustomerUsername"] = username;
            Session["CustomerID"] = db.Customer.FirstOrDefault(c => c.Username == username)?.CustomerID;

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }
        else
        {
            ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không đúng!";
            return View();
        }
    }

    // GET: Customer/Register
    public ActionResult Register()
    {
        return View();
    }

    // POST: Customer/Register
    [HttpPost]
    public ActionResult Register(RegisterViewModel model)
    {
        if (ModelState.IsValid)
        {
            // Kiểm tra username đã tồn tại chưa
            if (db.User.Any(u => u.Username == model.Username))
            {
                ModelState.AddModelError("", "Tên đăng nhập đã tồn tại!");
                return View(model);
            }

            // Kiểm tra email đã tồn tại chưa
            if (db.Customer.Any(c => c.CustomerEmail == model.Email))
            {
                ModelState.AddModelError("", "Email đã được sử dụng!");
                return View(model);
            }

            try
            {
                // Thêm User
                var user = new User
                {
                    Username = model.Username,
                    Password = model.Password,
                    UserRole = "C" // Customer
                };
                db.User.Add(user);

                // Thêm Customer
                var customer = new Customer
                {
                    CustomerName = model.FullName,
                    CustomerPhone = model.Phone,
                    CustomerEmail = model.Email,
                    CustomerAddress = model.Address,
                    Username = model.Username
                };
                db.Customer.Add(customer);

                db.SaveChanges();

                // Tự động đăng nhập sau khi đăng ký
                FormsAuthentication.SetAuthCookie(model.Username, false);
                Session["CustomerUsername"] = model.Username;
                Session["CustomerID"] = customer.CustomerID;

                TempData["SuccessMessage"] = "Đăng ký thành công!";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi hệ thống: " + ex.Message;
                return View(model);
            }
        }
        return View(model);
    }

    // GET: Customer/Profile
    [Authorize]
    public ActionResult Profile()
    {
        var username = User.Identity.Name;
        var customer = db.Customer.FirstOrDefault(c => c.Username == username);

        if (customer == null)
        {
            return HttpNotFound();
        }

        var model = new ProfileViewModel
        {
            FullName = customer.CustomerName,
            Phone = customer.CustomerPhone,
            Email = customer.CustomerEmail,
            Address = customer.CustomerAddress
        };

        return View(model);
    }

    // POST: Customer/Profile
    [HttpPost]
    [Authorize]
    public ActionResult Profile(ProfileViewModel model)
    {
        if (ModelState.IsValid)
        {
            var username = User.Identity.Name;
            var customer = db.Customer.FirstOrDefault(c => c.Username == username);

            if (customer != null)
            {
                customer.CustomerName = model.FullName;
                customer.CustomerPhone = model.Phone;
                customer.CustomerEmail = model.Email;
                customer.CustomerAddress = model.Address;

                db.SaveChanges();
                ViewBag.SuccessMessage = "Cập nhật thông tin thành công!";
            }
        }
        return View(model);
    }

    // GET: Customer/Logout
    public ActionResult Logout()
    {
        FormsAuthentication.SignOut();
        Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    // GET: Customer/OrderHistory
    [Authorize]
    public ActionResult OrderHistory()
    {
        var username = User.Identity.Name;
        var customer = db.Customer.FirstOrDefault(c => c.Username == username);

        if (customer == null)
        {
            return HttpNotFound();
        }

        var orders = db.Order.Where(o => o.CustomerID == customer.CustomerID)
                           .OrderByDescending(o => o.OrderDate)
                           .ToList();

        return View(orders);
    }

    [Authorize]
    public ActionResult OrderHistory1()
    {
        try
        {
            var username = User.Identity.Name;
            var customer = db.Customer.FirstOrDefault(c => c.Username == username);

            if (customer == null)
            {
                return HttpNotFound();
            }

            // Lấy tất cả đơn hàng của customer với chi tiết
            var orders = db.Order
                .Where(o => o.CustomerID == customer.CustomerID)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new OrderHistoryViewModel
                {
                    OrderID = o.OrderID,
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    PaymentStatus = o.PaymentStatus,
                    AddressDelivery = o.AddressDelivery,
                    OrderDetails = db.OrderDetail
                        .Where(od => od.OrderID == o.OrderID)
                        .Select(od => new OrderDetailViewModel
                        {
                            ProductID = od.ProductID,
                            ProductName = od.Product.ProductName,
                            Quantity = od.Quantity,
                            UnitPrice = od.UnitPrice,
                            TotalPrice = od.Quantity * od.UnitPrice
                        }).ToList()
                }).ToList();

            return View(orders);
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Lỗi khi tải lịch sử đơn hàng: " + ex.Message;
            return View(new List<OrderHistoryViewModel>());
        }
    }

    // GET: Customer/OrderDetail/{id} - Chi tiết đơn hàng
    [Authorize]
    public ActionResult OrderDetail(int id)
    {
        var username = User.Identity.Name;
        var customer = db.Customer.FirstOrDefault(c => c.Username == username);

        if (customer == null)
        {
            return HttpNotFound();
        }

        // Kiểm tra đơn hàng có thuộc về customer không
        var order = db.Order.FirstOrDefault(o => o.OrderID == id && o.CustomerID == customer.CustomerID);

        if (order == null)
        {
            return HttpNotFound();
        }

        var viewModel = new OrderDetailFullViewModel
        {
            OrderID = order.OrderID,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            PaymentStatus = order.PaymentStatus,
            AddressDelivery = order.AddressDelivery,
            OrderDetails = db.OrderDetail
                .Where(od => od.OrderID == id)
                .Select(od => new OrderDetailViewModel
                {
                    ProductID = od.ProductID,
                    ProductName = od.Product.ProductName,
                    ProductImage = od.Product.ProductImage,
                    Quantity = od.Quantity,
                    UnitPrice = od.UnitPrice,
                    TotalPrice = od.Quantity * od.UnitPrice
                }).ToList()
        };

        return View(viewModel);
    }

    // GET: Customer/CancelOrder/{id} - Hủy đơn hàng
    [Authorize]
    public ActionResult CancelOrder(int id)
    {
        var username = User.Identity.Name;
        var customer = db.Customer.FirstOrDefault(c => c.Username == username);

        if (customer == null)
        {
            return HttpNotFound();
        }

        var order = db.Order.FirstOrDefault(o => o.OrderID == id && o.CustomerID == customer.CustomerID);

        if (order == null)
        {
            return HttpNotFound();
        }

        // Chỉ cho hủy đơn hàng có trạng thái "Đang chờ"
        if (order.PaymentStatus != "Đang chờ" && order.PaymentStatus != "Chờ xác nhận")
        {
            TempData["ErrorMessage"] = "Không thể hủy đơn hàng này!";
            return RedirectToAction("OrderHistory");
        }

        return View(order);
    }

    // POST: Customer/CancelOrder/{id}
    [HttpPost, ActionName("CancelOrder")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public ActionResult CancelOrderConfirmed(int id)
    {
        try
        {
            var username = User.Identity.Name;
            var customer = db.Customer.FirstOrDefault(c => c.Username == username);

            if (customer == null)
            {
                return HttpNotFound();
            }

            var order = db.Order.FirstOrDefault(o => o.OrderID == id && o.CustomerID == customer.CustomerID);

            if (order != null)
            {
                order.PaymentStatus = "Đã hủy";
                db.SaveChanges();

                TempData["SuccessMessage"] = "Đã hủy đơn hàng #" + id + " thành công!";
            }
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Lỗi khi hủy đơn hàng!";
        }

        return RedirectToAction("OrderHistory");
    }
}

