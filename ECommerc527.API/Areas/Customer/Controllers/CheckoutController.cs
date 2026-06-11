using ECommerc527.API.Models;
using ECommerce527.API.Repositoreis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Stripe.Checkout;
using System.Security.Cryptography;

namespace ECommerc527.API.Areas.Customer.Controllers
{
    [Route("api/[area]/[controller]")]
    [ApiController]
    [Area(CD.CUSTOMER_AREA)]
    [Authorize]
    public class CheckoutController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<OrderItem> _orderItemeRepository;
        private readonly IRepository<Cart> _cartRepository;
        private readonly IRepository<Product> _productRepository;

        public CheckoutController(UserManager<ApplicationUser> userManager, IEmailSender emailSender, IRepository<Order> orderRepository, IRepository<OrderItem> orderItemeRepository, IRepository<Cart> cartRepository, IRepository<Product> productRepository)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _orderRepository = orderRepository;
            _orderItemeRepository = orderItemeRepository;
            _cartRepository = cartRepository;
            _productRepository = productRepository;
        }

        [HttpPost("Success")]
        public async Task<IActionResult> Success(int orderId)
        {
            var order = await _orderRepository.GetOneAsync(o => o.Id == orderId);
            if (order is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });
            }

            var user = await _userManager.FindByIdAsync(order.ApplicationUserId);

            // Send Email
            string subject = "🎉 Order Confirmed - Payment Successful!";
            string body = $@"<div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; padding: 30px; background: #111827; color: white; border-radius: 16px; text-align: center; box-shadow: 0 4px 15px rgba(0,0,0,0.3);'><div style='font-size: 50px; margin-bottom: 10px;'>✅</div><h2 style='color: #22c55e; margin-bottom: 5px; font-size: 26px;'>Payment Successful!</h2><p style='color: #9ca3af; font-size: 16px; margin-top: 0;'>Thank you for your purchase, {user.UserName}!</p><hr style='border: 0; border-top: 1px solid #374151; margin: 25px 0;'><div style='background: #1f2937; padding: 20px; border-radius: 12px; text-align: left; margin-bottom: 25px;'><h3 style='margin-top: 0; color: #f3f4f6; border-bottom: 1px solid #4b5563; padding-bottom: 8px;'>Order Summary</h3><p style='font-size: 15px; margin: 10px 0; color: #d1d5db;'><strong>Order ID:</strong> <span style='color: #3b82f6;'>#{order.Id}</span></p><p style='font-size: 15px; margin: 10px 0; color: #d1d5db;'><strong>Payment Status:</strong> <span style='background: #065f46; color: #34d399; padding: 2px 8px; border-radius: 4px; font-size: 13px;'>Paid</span></p><p style='font-size: 18px; margin: 15px 0 0 0; color: #ffffff; font-weight: bold;'>Total Amount: <span style='color: #22c55e;'>{order.TotalPrice} EGP</span></p></div><p style='margin-top: 30px;'><a href='https://yourdomain.com/orders' style='background: #3b82f6; color: white; text-decoration: none; padding: 12px 25px; border-radius: 8px; font-weight: bold; display: inline-block; transition: background 0.2s;'>Track Your Order</a></p><p style='margin-top: 25px; font-size: 13px; color: #6b7280;'>If you have any questions about your order, feel free to reply to this email.</p></div>";

            await _emailSender.SendEmailAsync(user.Email, subject, body);

            // Change OrderStauts InProgress 
            order.OrderStauts = OrderStauts.InProgress;

            var service = new SessionService();
            var session = service.Get(order.SeesionId);
            order.TransactionId = session.PaymentIntentId;

            // جلب عناصر السلة لليوزر
            var carts = await _cartRepository.GetAsync(o => o.ApplicationUserId == user.Id);

            foreach (var item in carts)
            {
                // 1. تجهيز الـ OrderItem
                var orderitem = new OrderItem()
                {
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    Count = item.Count,
                    Price = item.Price
                };
                await _orderItemeRepository.AddAsync(orderitem);

                // 2. تحديث كمية المنتج في المخزن (بدون كومت جوه اللوب)
                var product = await _productRepository.GetOneAsync(p => p.Id == item.ProductId);
                if (product != null)
                {
                    product.Quantity -= item.Count;
                    _productRepository.Update(product);
                }

                // 3. تجهيز حذف العنصر من الكارت
                _cartRepository.Delete(item);
            }

            // 🔥 السطر السحري: كومت واحدة برة اللوب بتحفظ الـ Items وبتصفر الكارت وبتعدل المخزن في نفس اللحظة!
            await _orderRepository.CommitAsync();

            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Payment successful and confirmation email sent."
            });
        }
        [HttpPost("Cancel")]
        public async Task<IActionResult> Cancel(int orderId)
        {
            var order = await _orderRepository.GetOneAsync(o => o.Id == orderId);
            if (order is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });
            }

            order.OrderStauts = OrderStauts.Canceled;
            await _orderRepository.CommitAsync();

            var user = await _userManager.FindByIdAsync(order.ApplicationUserId);

            if (user != null)
            {
                string subject = "❌ Order Cancellation Confirmation";

                string body = $@"
        <div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; padding: 30px; background: #111827; color: white; border-radius: 16px; text-align: center; box-shadow: 0 4px 15px rgba(0,0,0,0.3);'>
            
            <div style='font-size: 50px; margin-bottom: 10px;'>❌</div>
            
            <h2 style='color: #ef4444; margin-bottom: 5px; font-size: 26px;'>Order Canceled</h2>
            <p style='color: #9ca3af; font-size: 16px; margin-top: 0;'>Hello {user.UserName}, your order has been successfully canceled.</p>
            
            <hr style='border: 0; border-top: 1px solid #374151; margin: 25px 0;'>
            
            <div style='background: #1f2937; padding: 20px; border-radius: 12px; text-align: left; margin-bottom: 25px;'>
                <h3 style='margin-top: 0; color: #f3f4f6; border-bottom: 1px solid #4b5563; padding-bottom: 8px;'>Cancellation Details</h3>
                
                <p style='font-size: 15px; margin: 10px 0; color: #d1d5db;'>
                    <strong>Order ID:</strong> <span style='color: #3b82f6;'>#{order.Id}</span>
                </p>
                
                <p style='font-size: 15px; margin: 10px 0; color: #d1d5db;'>
                    <strong>Status:</strong> <span style='background: #7f1d1d; color: #fca5a5; padding: 2px 8px; border-radius: 4px; font-size: 13px;'>Canceled</span>
                </p>
                
                <p style='font-size: 18px; margin: 15px 0 0 0; color: #ffffff; font-weight: bold;'>
                    Refunded Amount: <span style='color: #ef4444;'>{order.TotalPrice} EGP</span>
                </p>
            </div>
            
            <p style='margin-top: 20px; color: #9ca3af; font-size: 14px;'>
                If this cancellation was a mistake, or if you have any questions regarding your refund, please contact our support team.
            </p>
            
            <p style='margin-top: 25px;'>
                <a href='https://yourdomain.com' style='background: #374151; color: white; text-decoration: none; padding: 10px 20px; border-radius: 8px; font-weight: bold; display: inline-block;'>
                    Back to Store
                </a>
            </p>
        </div>";

                await _emailSender.SendEmailAsync(user.Email, subject, body);
            }

            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Payment Canceled and notification email sent."
            });
        }
    }
}
