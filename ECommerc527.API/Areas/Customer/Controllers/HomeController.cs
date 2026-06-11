using ECommerce527.API.Repositoreis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using System.Diagnostics;

namespace ECommerc527.API.Areas.Customer.Controllers
{
    [Route("api/[area]/[controller]")]
    [ApiController]
    [Area(CD.CUSTOMER_AREA)]
    public class HomeController : ControllerBase
    {
        private readonly IRepository<ECommerce527.API.Models.Product> _productRepository;

        public HomeController(IRepository<ECommerce527.API.Models.Product> productRepository)
        {
            _productRepository = productRepository;
        }
        [HttpGet]
        public async Task<IActionResult> GetProducts([FromQuery] FilterProductRequest filter)
        {

            //var products = _context.Products.AsQueryable();
            //products = products.Include(p => p.Category).Include(b => b.Brand);
            var products = await _productRepository.GetAsync(includes: [p => p.Category, b => b.Brand]);
            // filter 
            if (filter.ProductName != null)
            {
                products = products.Where(p => p.Name.Contains(filter.ProductName));
            }
            if (filter.MinPrice > 0)
            {
                products = products.Where(p => p.Price - (p.Price * p.Discount / 100) >= filter.MinPrice);

            }
            if (filter.MaxPrice > 0)
            {
                products = products.Where(p => p.Price - (p.Price * p.Discount / 100) >= filter.MaxPrice);


            }
            if (filter.CategoryId > 0)
            {
                products = products.Where(p => p.CategoryId == filter.CategoryId);


            }
            if (filter.BrandId > 0)
            {
                products = products.Where(p => p.BrandId == filter.BrandId);


            }
            if (filter.IsHot)
            {
                products = products.Where(p => p.Discount >= 50);

            }
            var totalPages = (int)Math.Ceiling(products.Count() / 8.0);
            var CurrentPage = filter.Page;

            products = products.Skip((filter.Page - 1) * 8).Take(8);

            return Ok(new ApiResponse<ProductWithDataResponse>()
            {
                IsSuccess = true,
                Message = "Products Returned Successfuly",
                Data = new ProductWithDataResponse()
                {
                    TotalPages = totalPages,
                    CurrentPage = CurrentPage,
                    Products = products.AsEnumerable()
                }
            });
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> ProductDetails(int id)
        {
            var product = await _productRepository.GetOneAsync(p => p.Id == id, includes: [p => p.Category]);
            if (product is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."

                });
            }
            var relatedProducts = await _productRepository.GetAsync(p => p.CategoryId == product.CategoryId && p.Id != product.Id, includes: [p => p.Category]);
            relatedProducts = relatedProducts.Skip(0).Take(4);

            return Ok(new ApiResponse<ProductWithRelatedResponse>()
            {
                IsSuccess = true,
                Message = "Data Returned Successfuly",
                Data = new ProductWithRelatedResponse()
                {
                    Product = product,
                    RelatedProducts = relatedProducts
                }
            });
        }

        
    }
}
