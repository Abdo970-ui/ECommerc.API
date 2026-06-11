using ECommerc527.API.Models;
using ECommerce527.API.Repositoreis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.DotNet.Scaffolding.Shared.Messaging;
using Stripe.Checkout;

namespace ECommerc527.API.Areas.Customer.Controllers
{
    [Route("api/[area]/[controller]")]
    [ApiController]
    [Area(CD.CUSTOMER_AREA)]
    [Authorize]
    public class CartsController : ControllerBase
    {
        private readonly IRepository<Cart> _cartRepository;
        private readonly IRepository<ECommerce527.API.Models.Product> _productRepository;
        private readonly IRepository<Promotion> _promotionRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly IRepository<PromotionUsage> _promotionUsageRepository;
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<OrderItem> _orderItemeRepository;


        public CartsController(IRepository<Cart> cartRepository, UserManager<ApplicationUser> userManager, IRepository<ECommerce527.API.Models.Product> productRepository, IEmailSender emailSender, IRepository<Promotion> promotionRepository, IRepository<PromotionUsage> promotionUsageRepository, IRepository<Order> orderRepository, IRepository<OrderItem> orderItemeRepository)
        {
            _cartRepository = cartRepository;
            _userManager = userManager;
            _productRepository = productRepository;
            _emailSender = emailSender;
            _promotionRepository = promotionRepository;
            _promotionUsageRepository = promotionUsageRepository;
            _orderRepository = orderRepository;
            _orderItemeRepository = orderItemeRepository;
        }
        [HttpGet]
        public async Task<IActionResult> GetAll(string? code)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return NotFound();

            if (code != null)
            {
                var promotion = await _promotionRepository.GetOneAsync(p =>
                    p.Code == code &&
                    p.IsValid == true &&
                    DateTime.UtcNow < p.ValidTo &&
                    p.MaxUsage > 0
                );

                if (promotion != null)
                {
                    // 1. هل المستخدم الحالي استخدم هذا الكود بالتحديد قبل كدا؟
                    var alreadyUsed = await _promotionUsageRepository.GetOneAsync(pu =>
                        pu.UserId == user.Id &&
                        pu.PromotionId == promotion.Id
                    );

                    // لو لقى سجل، يعني اليوزر استخدمه قبل كدا -> ارفض العملية
                    if (alreadyUsed != null)
                    {
                        return BadRequest(new ApiResponse<object>()
                        {
                            IsSuccess = false,
                            Message = "You have already used this promotion code before!"
                        });
                    }
                    else
                    {
                        // 2. لو مستخدموش قبل كدا، بيكمل ويشوف المنتج في السلة
                        var cart = await _cartRepository.GetOneAsync(c =>
                            c.ApplicationUserId == user.Id &&
                            c.ProductId == promotion.ProductId
                        );

                        if (cart != null)
                        {
                            // تطبيق الخصم
                            cart.Price -= promotion.Discount / 100;
                            promotion.MaxUsage--;

                            // 3. حفظ عملية الاستخدام الحالية في الجدول عشان المرة الجاية يتقفش
                            var usage = new PromotionUsage
                            {
                                UserId = user.Id,
                                PromotionId = promotion.Id
                            };
                            await _promotionUsageRepository.AddAsync(usage);

                            // حفظ التغييرات كلها في الـ Database
                            await _cartRepository.CommitAsync();
                            await _promotionRepository.CommitAsync();
                            await _promotionUsageRepository.CommitAsync();

                        }
                        else
                        {
                            return BadRequest(new ApiResponse<object>()
                            {
                                IsSuccess = false,
                                Message = "there is no product here to this discount"
                            });
                        }
                    }
                }
                else
                {
                    return BadRequest(new ApiResponse<object>()
                    {
                        IsSuccess = false,
                        Message = "Invalid / Expired Promotion"
                    });
                }
            }

            var carts = await _cartRepository.GetAsync(c => c.ApplicationUserId == user.Id, includes: [c => c.Product]);
            return Ok(new ApiResponse<IEnumerable<Cart>>()
            {
                IsSuccess = true,
                Message = "Data Returned Successfuly",
                Data = carts.AsEnumerable()
            });
        }
        [HttpPost("AddToCart")]
        public async Task<IActionResult> AddToCart(int count, int productId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });

            var product = await _productRepository.GetOneAsync(p => p.Id == productId);
            if (product is null)
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });

            if (product.Quantity < count)
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = $"عذراً، الكمية المتاحة في المخزن لا تكفي! المتاح: {product.Quantity} قطع."
                });
            }

            var cartInDb = await _cartRepository.GetOneAsync(c => c.ProductId == productId && c.ApplicationUserId == user.Id);

            if (cartInDb != null)
            {
                cartInDb.Count += count;

                product.Quantity -= count;
                _productRepository.Update(product);

                await _cartRepository.CommitAsync();

                return Ok();
            }

            var cart = new Cart();
            cart.ApplicationUserId = user.Id;
            cart.ProductId = productId;
            cart.Price = product.Price - (product.Price * (product.Discount / 100));
            cart.Count = count;

            await _cartRepository.AddAsync(cart);

            product.Quantity -= count;
            _productRepository.Update(product);

            await _cartRepository.CommitAsync();

            // ببعت ايميل لما اضيف منتج 
            var totalPrice = (product.Price - (product.Price * product.Discount / 100)) * count;

            string body = $@"<div style='font-family:Arial,sans-serif; max-width:600px; margin:auto; padding:20px; background:#111827; color:white; border-radius:12px; text-align:center;'> <h2>🛒 Added to Cart</h2> <p>Hello <strong>{user.Name}</strong></p> <p style='font-size:18px; margin-top:20px;'> Product: <strong>{product.Name}</strong> </p> <p style='font-size:18px;'> Quantity Added: <strong>{count}</strong> </p> <p style='font-size:18px; color:#22c55e;'> Total Price: <strong>{totalPrice} EGP</strong> </p> <p style='margin-top:20px; color:#9ca3af;'> Thank you for shopping with us 🛍 </p></div>";

            await _emailSender.SendEmailAsync(
                user.Email,
                "🛒 Product Added to Your Cart",
                body
            );

            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Data added Successfuly"
            });
        }
        [HttpPut("{productId}/Increment")]
        public async Task<IActionResult> IncrementCount(int productId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });

            var cartInDb = await _cartRepository.GetOneAsync(c => c.ProductId == productId && c.ApplicationUserId == user.Id);
            if (cartInDb is null)
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });

            var product = await _productRepository.GetOneAsync(p => p.Id == productId);

            if (product.Quantity > cartInDb.Count)
            {
                cartInDb.Count++;

                product.Quantity--;
                _productRepository.Update(product);

                await _cartRepository.CommitAsync();
            }
            else
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "عذراً، لا توجد كمية كافية في المخزن لزيادة الطلب."
                });
            }

            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Data Increment Successfuly"
            });
        }
        [HttpPut("{productId}/Decrement")]
        public async Task<IActionResult> DecrementCount(int productId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });

            var cartInDb = await _cartRepository.GetOneAsync(c => c.ProductId == productId && c.ApplicationUserId == user.Id);
            if (cartInDb is null)
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });

            var product = await _productRepository.GetOneAsync(p => p.Id == productId);

            if (cartInDb.Count > 1)
            {
                cartInDb.Count--;

                product.Quantity++;
                _productRepository.Update(product);

                await _cartRepository.CommitAsync();
            }
            else
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "لا يمكن تقليل الكمية عن 1، يمكنك حذف المنتج من السلة بدلاً من ذلك."
                });
            }

            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Data Decrement Successfuly"
            });
        }
        [HttpDelete("{productId}/DeleteProduct")]
        public async Task<IActionResult> DeleteProduct(int productId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user is null)
                return NotFound();

            var cartInDb = await _cartRepository.GetOneAsync(
                c => c.ProductId == productId &&
                c.ApplicationUserId == user.Id,
                includes: [c => c.Product]
            );

            if (cartInDb is null)
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });

            var product = cartInDb.Product;

            // 🔥 الحتة الزيادة: رجّع كل الكمية المحجوزة في الكارت إلى المخزن تاني وحدّث المنتج
            product.Quantity += cartInDb.Count;
            _productRepository.Update(product);

            // ببعت ايميل لما امسح منتج 
            var totalPrice = (product.Price - (product.Price * product.Discount / 100)) * cartInDb.Count;

            string body = $@"<div style='font-family:Arial,sans-serif; max-width:600px; margin:auto; padding:20px; background:#111827; color:white; border-radius:12px; text-align:center;'> <h2>🗑 Product Removed</h2> <p>Hello <strong>{user.UserName}</strong></p> <p style='font-size:18px; margin-top:20px;'> Product: <strong>{product.Name}</strong> </p> <p style='font-size:18px;'> Quantity Removed: <strong>{cartInDb.Count}</strong> </p> <p style='font-size:18px; color:#ef4444;'> Removed Total: <strong>{totalPrice} EGP</strong> </p> <p style='margin-top:20px; color:#9ca3af;'> The item has been removed from your shopping cart. </p></div>";

            await _emailSender.SendEmailAsync(
                user.Email!,
                "🗑 Product Removed From Cart",
                body
            );

            _cartRepository.Delete(cartInDb);
            await _cartRepository.CommitAsync();

            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = $"{product.Name} Removed from cart"
            });
        }
        [HttpPost("Pay")]
        public async Task<IActionResult> Pay()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return NotFound(new ApiResponse<object>()
            {
                IsSuccess = false,
                Message = "No additional data is available for this id."

            });

            var userId = user.Id;

            var carts = await _cartRepository.GetAsync(c => c.ApplicationUserId == userId, includes: [p => p.Product]);

            if (carts is null || !carts.Any())
            {
                return BadRequest(new ApiResponse<object>() { IsSuccess = false, Message = "سلة المشتريات فارغة" });
            }

            var order = new Order()
            {
                ApplicationUserId = userId,
                TotalPrice = carts.Sum(c => c.Count * c.Price),
                OrderStauts = OrderStauts.Pending, // 👈 لازم تديله الحالة الابتدائية هنا
                CreateAt = DateTime.Now, // 👈 لو عندك تاريخ أوردر أمنه برضه بالوقت الحالي
                SeesionId = "temp", // 👈 قيمة مؤقتة عشان الـ DB لو مش بتقبل Null لحد ما سترايب يرد
                TransactionId = "temp"
            };

            // بنسيف الأوردر في الداتا بيز أول مرة
            await _orderRepository.AddAsync(order);
            await _orderRepository.CommitAsync();

            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = new List<SessionLineItemOptions>(),
                Mode = "payment",
                SuccessUrl = $"{Request.Scheme}://{Request.Host}/api/Customer/Checkout/Success?orderId={order.Id}", // اتأكد إن الروابط صح لـ Success و Cancel عندك
                CancelUrl = $"{Request.Scheme}://{Request.Host}/api/Customer/Checkout/Cancel?orderId={order.Id}",
            };

            foreach (var cart in carts)
            {
                if (cart.Product is null) continue;

                var sessionLineItemOptions = new SessionLineItemOptions()
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "egp",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = cart.Product.Name,
                            Description = cart.Product.Description,
                        },
                        UnitAmount = (long)(cart.Price * 100),
                    },
                    Quantity = cart.Count,
                };
                options.LineItems.Add(sessionLineItemOptions);
            }

            var service = new SessionService();
            var session = service.Create(options);

            order.SeesionId = session.Id;
            await _orderRepository.CommitAsync(); 

            return Ok(new ApiResponse<string>()
            {
                IsSuccess = true,
                Message = "Url returned successfully",
                Data = session.Url
            });
        }
    }
}
