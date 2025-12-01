using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using WebTechStore.Models;
using System.Data.Entity;

namespace WebTechStore.Controllers
{
    public class CartController : Controller
    {
        // GET: Cart
        private DBTECHSTOREEntities db = new DBTECHSTOREEntities();

        // GET: Cart/Index - Hiển thị giỏ hàng
        public ActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        // POST: Cart/AddToCart - Thêm sản phẩm vào giỏ
        [HttpPost]
        public JsonResult AddToCart(int productId, int quantity = 1)
        {
            try
            {
                if (quantity <= 0)
                    return Json(new { success = false, message = "Số lượng phải lớn hơn 0" });

                // Lấy sản phẩm từ database
                var product = db.Product.Find(productId);
                if (product == null)
                    return Json(new { success = false, message = "Sản phẩm không tồn tại" });

                // Lấy giỏ hàng
                var cart = GetCart();

                // Thêm vào giỏ
                cart.AddItem(product, quantity);

                // Lưu giỏ hàng
                SaveCart(cart);

                return Json(new
                {
                    success = true,
                    message = $"Đã thêm '{product.ProductName}' vào giỏ hàng",
                    cartCount = cart.TotalItems,
                    cartTotal = cart.TotalAmount.ToString("N0") + " đ"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // POST: Cart/UpdateQuantity - Cập nhật số lượng
        [HttpPost]
        public JsonResult UpdateQuantity(int productId, int quantity)
        {
            try
            {
                if (quantity <= 0)
                    return RemoveFromCart(productId);

                var cart = GetCart();
                cart.UpdateQuantity(productId, quantity);
                SaveCart(cart);

                var updatedItem = cart.Items.FirstOrDefault(i => i.ProductId == productId);

                return Json(new
                {
                    success = true,
                    cartCount = cart.TotalItems,
                    cartTotal = cart.TotalAmount.ToString("N0") + " đ",
                    itemTotal = updatedItem?.Total.ToString("N0") + " đ"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Cart/RemoveFromCart - Xóa sản phẩm
        [HttpPost]
        public JsonResult RemoveFromCart(int productId)
        {
            try
            {
                var cart = GetCart();
                cart.RemoveItem(productId);
                SaveCart(cart);

                return Json(new
                {
                    success = true,
                    message = "Đã xóa sản phẩm khỏi giỏ hàng",
                    cartCount = cart.TotalItems,
                    cartTotal = cart.TotalAmount.ToString("N0") + " đ"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Cart/ClearCart - Xóa toàn bộ giỏ
        [HttpPost]
        public JsonResult ClearCart()
        {
            try
            {
                var cart = GetCart();
                cart.Clear();
                SaveCart(cart);

                return Json(new
                {
                    success = true,
                    message = "Đã xóa toàn bộ giỏ hàng",
                    cartCount = 0,
                    cartTotal = "0 đ"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Cart/GetCartSummary - Partial View
        [ChildActionOnly]
        public ActionResult GetCartSummary()
        {
            var cart = GetCart();
            return PartialView("_CartSummary", cart);
        }

        // GET: Cart/Checkout - Trang thanh toán
        [HttpGet]
        public ActionResult Checkout()
        {
            var cart = GetCart();

            if (cart.TotalItems == 0)
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống";
                return RedirectToAction("Index");
            }

            var viewModel = new ThanhToanViewModel
            {
                Cart = cart,
                CustomerInfo = new CustomerInfoViewModel()
            };

            // Nếu đã đăng nhập, điền thông tin từ Customer
            if (Session["CustomerUsername"] != null)
            {
                string username = Session["CustomerUsername"].ToString();
                var customer = db.Customer.FirstOrDefault(c => c.Username == username);

                if (customer != null)
                {
                    viewModel.CustomerInfo = new CustomerInfoViewModel
                    {
                        FullName = customer.CustomerName,
                        Phone = customer.CustomerPhone,
                        Email = customer.CustomerEmail,
                        Address = customer.CustomerAddress
                    };
                }
            }

            return View(viewModel);
        }

        // POST: Cart/Checkout - Xử lý thanh toán
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(ThanhToanViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Cart = GetCart();
                return View(model);
            }

            try
            {
                var cart = GetCart();

                // Kiểm tra Customer
                Customer customer = null;

                if (Session["CustomerUsername"] != null)
                {
                    string username = Session["CustomerUsername"].ToString();
                    customer = db.Customer.FirstOrDefault(c => c.Username == username);
                }
                else
                {
                    // Nếu không đăng nhập, tạo khách vãng lai
                    customer = new Customer
                    {
                        CustomerName = model.CustomerInfo.FullName,
                        CustomerPhone = model.CustomerInfo.Phone,
                        CustomerEmail = model.CustomerInfo.Email,
                        CustomerAddress = model.CustomerInfo.Address,
                        Username = "GUEST_" + Guid.NewGuid().ToString().Substring(0, 8)
                    };

                    // Tạo user tạm cho khách vãng lai
                    var guestUser = new User
                    {
                        Username = customer.Username,
                        Password = "GUEST_PASSWORD",
                        UserRole = "C"
                    };

                    db.User.Add(guestUser);
                    db.Customer.Add(customer);
                }

                // Tạo Order
                var order = new Order
                {
                    CustomerID = customer.CustomerID,
                    OrderDate = DateTime.Now.Date,
                    TotalAmount = cart.TotalAmount,
                    PaymentStatus = "Chờ thanh toán",
                    AddressDelivery = model.CustomerInfo.Address
                };

                db.Order.Add(order);
                db.SaveChanges(); // Lưu để có OrderID

                // Thêm OrderDetails
                foreach (var item in cart.Items)
                {
                    var orderDetail = new OrderDetail
                    {
                        OrderID = order.OrderID,
                        ProductID = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.Price
                    };
                    db.OrderDetail.Add(orderDetail);
                }

                db.SaveChanges();

                // Xóa giỏ hàng
                cart.Clear();
                SaveCart(cart);

                TempData["SuccessMessage"] = $"Đặt hàng thành công! Mã đơn hàng: #{order.OrderID}";
                return RedirectToAction("OrderConfirmation", new { id = order.OrderID });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Có lỗi xảy ra: " + ex.Message);
                model.Cart = GetCart();
                return View(model);
            }
        }

        // GET: Cart/OrderConfirmation - Xác nhận đơn hàng
        public ActionResult OrderConfirmation(int id)
        {
            var order = db.Order.Find(id);
            if (order == null)
                return HttpNotFound();

            var orderDetails = db.OrderDetail
                .Where(od => od.OrderID == id)
                .Include(od => od.Product) 
                .ToList();

            var viewModel = new CheckoutViewModel
            {
                OrderId = order.OrderID,
                OrderDate = order.OrderDate,
                TotalAmount = order.TotalAmount,
                PaymentStatus = order.PaymentStatus,
                AddressDelivery = order.AddressDelivery,
                PaymentMethod = "COD",
                OrderItems = orderDetails.Select(od => new OrderItemViewModel
                {
                    ProductName = od.Product.ProductName,
                    Quantity = od.Quantity,
                    UnitPrice = od.UnitPrice,
                    TotalPrice = od.Quantity * od.UnitPrice
                }).ToList()
            };

            return View(viewModel);
        }


        // Helper methods
        private ShoppingCart GetCart()
        {
            var cartJson = Session["Cart"] as string;
            if (!string.IsNullOrEmpty(cartJson))
            {
                try
                {
                    return new JavaScriptSerializer().Deserialize<ShoppingCart>(cartJson);
                }
                catch
                {
                    return new ShoppingCart();
                }
            }
            return new ShoppingCart();
        }

        private void SaveCart(ShoppingCart cart)
        {
            var cartJson = new JavaScriptSerializer().Serialize(cart);
            Session["Cart"] = cartJson;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}