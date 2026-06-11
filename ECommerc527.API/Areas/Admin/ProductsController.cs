using ECommerce527.API.Repositoreis;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Stripe;

namespace ECommerc527.API.Areas.Admin
{
    [Authorize(Roles = $"{CD.SUPER_ADMIN_ROLE} , {CD._ADMIN_ROLE} , {CD.EMPLOYEE_ROLE}")]
    [Route("api/[area]/[controller]")]
    [ApiController]
    [Area(CD.ADMIN_AREA)]
    public class ProductsController : ControllerBase
    {

        //ApplicationDbContext _context = new ApplicationDbContext();
        IRepository<Brand> _brandRepository; //= new Repository<Brand>();
        IRepository<ECommerce527.API.Models.Product> _productRepository;// = new Repository<Product>();
        IRepository<Category> _categoryRepository;// = new Repository<Category>();
        IProductSubImageRepository _productSubImageRepository;// = new ProductSubImageRepository();
        IProductColorRepository _productColorRepository;// = new ProductColorRepository();

        public ProductsController(IRepository<Brand> brandRepository, IRepository<ECommerce527.API.Models.Product> productRepository, IRepository<Category> categoryRepository, IProductSubImageRepository productSubImageRepository, IProductColorRepository productColorRepository)
        {
            _brandRepository = brandRepository;
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _productSubImageRepository = productSubImageRepository;
            _productColorRepository = productColorRepository;
        }
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll([FromQuery] FilterProductRequest filter)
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
            if (filter.IsLowQuantity)
            {
                products = products.OrderBy(p => p.Quantity);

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

        [HttpPost]
        public async Task<IActionResult> Create(CreateUpdateProductRequste createUpdateProductRequste)
        {
          var product = createUpdateProductRequste.Adapt<ECommerce527.API.Models.Product>();

            if (createUpdateProductRequste.MainImgFile != null && createUpdateProductRequste.MainImgFile.Length > 0)
            {
                var fileName = Guid.NewGuid().ToString() + "_" + createUpdateProductRequste.MainImgFile.FileName;
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\product_Images", fileName);
                using (var stream = System.IO.File.Create(filePath))
                {
                    createUpdateProductRequste.MainImgFile.CopyTo(stream);
                }
                product.MainImg = fileName;
            }
            //var SavedProduct = _context.Products.Add(product);
            var SavedProduct = await _productRepository.AddAsync(product);
            //_context.SaveChanges();
            await _productRepository.CommitAsync();
            if (createUpdateProductRequste.SubImgFiles is not null && createUpdateProductRequste.SubImgFiles.Count > 0)
            {
                foreach (var image in createUpdateProductRequste.SubImgFiles)
                {
                    if (image != null && image.Length > 0)
                    {
                        var fileName = Guid.NewGuid().ToString() + "_" + image.FileName;
                        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\productSubImages", fileName);
                        using (var stream = System.IO.File.Create(filePath))
                        {
                            image.CopyTo(stream);
                        }
                        //product.MainImg = fileName;
                        //_context.ProductSubImages.Add(new ProductSubImage()
                        await _productSubImageRepository.AddAsync(new ProductSubImage
                        {
                            ProductId = SavedProduct.Entity.Id,
                            Img = fileName
                        });
                    }
                    await _productSubImageRepository.CommitAsync();
                }
            }
            if (createUpdateProductRequste.Colors is not null && createUpdateProductRequste.Colors.Count > 0)
            {
                foreach (var coler in createUpdateProductRequste.Colors)
                {
                    //_context.ProductColors.Add(new ProductColor()
                    await _productColorRepository.AddAsync(new ProductColor()
                    {
                        ProductId = SavedProduct.Entity.Id,
                        Color = coler
                    });
                }

            }
            //_context.SaveChanges();
            await _productColorRepository.CommitAsync();

            return CreatedAtAction(nameof(GetOne),new {id = product.Id },new ApiResponse<object>()
            { 
              IsSuccess = true,
              Message = "Product Created Successfuly"
            
            });
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            //var brands = _context.Brands.AsQueryable();
            var product = await _productRepository.GetOneAsync(b => b.Id == id);
            if (product is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });
            }
            return Ok(new ApiResponse<ECommerce527.API.Models.Product>()
            {
                IsSuccess = true,
                Message = "Product Returned",
                Data = product
            });
        }
        [Authorize(Roles = $"{CD.SUPER_ADMIN_ROLE} , {CD._ADMIN_ROLE} ")]

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id,CreateUpdateProductRequste createUpdateProductRequste)
    {
        //var productinDB = _context.Products.AsNoTracking().FirstOrDefault(b => b.Id == product.Id);
        var product = await _productRepository.GetOneAsync(b => b.Id == id);
            product = createUpdateProductRequste.Adapt(product);
        if (createUpdateProductRequste.MainImgFile != null && createUpdateProductRequste.MainImgFile.Length > 0)
        {
            var fileName = Guid.NewGuid().ToString() + "_" + createUpdateProductRequste.MainImgFile.FileName;
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\product_Images", fileName);
            using (var stream = System.IO.File.Create(filePath))
            {
               createUpdateProductRequste.MainImgFile.CopyTo(stream);
            }
            var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\product_Images", product.MainImg);
            if (System.IO.File.Exists(oldPath))
            {
                System.IO.File.Delete(oldPath);
            }
            product.MainImg = fileName;
        }
        _productRepository.Update(product);
        await _productRepository.CommitAsync();
        if (createUpdateProductRequste.SubImgFiles is not null && createUpdateProductRequste.SubImgFiles.Count > 0)
        {
            //var oldimages = _context.ProductSubImages.Where(ps => ps.ProductId == productinDB.Id);
            var oldimages = await _productSubImageRepository.GetAsync(ps => ps.ProductId == product.Id);
            //_context.ProductSubImages.RemoveRange(oldimages);
            _productSubImageRepository.RemoveRange(oldimages);
            foreach (var item in oldimages)
            {
                var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\productSubImages", item.Img);
                if (System.IO.File.Exists(oldPath))
                {
                    System.IO.File.Delete(oldPath);
                }

            }
            foreach (var image in createUpdateProductRequste.SubImgFiles)
            {
                if (image != null && image.Length > 0)
                {
                    var fileName = Guid.NewGuid().ToString() + "_" + image.FileName;
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\productSubImages", fileName);
                    using (var stream = System.IO.File.Create(filePath))
                    {
                        image.CopyTo(stream);
                    }
                    //product.MainImg = fileName;
                    //_context.ProductSubImages.Add(new ProductSubImage()
                    await _productSubImageRepository.AddAsync(new ProductSubImage()
                    {
                        ProductId = product.Id,
                        Img = fileName
                    });
                }
                await _productSubImageRepository.CommitAsync();
            }
        }
        if (createUpdateProductRequste.Colors is not null && createUpdateProductRequste.Colors.Count > 0)
        {
            //var oldcolors = _context.ProductColors.Where(pc => pc.ProductId == productinDB.Id);
            var oldcolors = await _productColorRepository.GetAsync(pc => pc.ProductId == product.Id);
            //_context.ProductColors.RemoveRange(oldcolors);
            _productColorRepository.RemoveRange(oldcolors);
            foreach (var coler in createUpdateProductRequste.Colors)
            {
                //_context.ProductColors.Add(new ProductColor()
                await _productColorRepository.AddAsync(new ProductColor()
                {
                    ProductId = product.Id,
                    Color = coler
                });
            }

        }
        //_context.SaveChanges();
        await _productColorRepository.CommitAsync();
            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message ="product Updated successfuly"
            });
    }
        [Authorize(Roles = $"{CD.SUPER_ADMIN_ROLE} , {CD._ADMIN_ROLE} ")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            //var product = _context.Products.FirstOrDefault(c => c.Id == id);
            var product = await _productRepository.GetOneAsync(c => c.Id == id);
            if (product == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."
                });
            }
            var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\product_Images", product.MainImg);
            if (System.IO.File.Exists(oldPath))
            {
                System.IO.File.Delete(oldPath);
            }
            //var oldimages = _context.ProductSubImages.Where(ps => ps.ProductId == id);
            var oldimages = await _productSubImageRepository.GetAsync(ps => ps.ProductId == id);
            _productSubImageRepository.RemoveRange(oldimages);
            foreach (var item in oldimages)
            {
                var oldsubPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\productSubImages", item.Img);
                if (System.IO.File.Exists(oldsubPath))
                {
                    System.IO.File.Delete(oldsubPath);
                }

            }
            //_context.Products.Remove(product);
            //_context.SaveChanges();
            _productRepository.Delete(product);
            await _productRepository.CommitAsync();
            return NoContent();
        }
    }
}
