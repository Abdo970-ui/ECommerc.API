using ECommerce527.API.Repositoreis;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ECommerc527.API.Areas.Admin
{
    [Authorize(Roles = $"{CD.SUPER_ADMIN_ROLE} , {CD._ADMIN_ROLE} , {CD.EMPLOYEE_ROLE}")]
    [Area(CD.ADMIN_AREA)]
    [Route("api/[area]/[controller]")]
    [ApiController]
    public class BrandsController : ControllerBase
    {
        IRepository<Brand> _brandRepository;

        public BrandsController(IRepository<Brand> brandRepository)
        {
            _brandRepository = brandRepository;
        }
        [HttpGet("GetAll")]
        public async Task<IActionResult> Getlist()
        {
            //var brands = _context.Brands.AsQueryable();
            var brands = await _brandRepository.GetAsync();
            return Ok(new ApiResponse<IEnumerable<Brand>>()
            {
                IsSuccess = true,
                Message = "Brands Returned Successfuly",
                Data = brands.AsEnumerable()
            });
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            //var brands = _context.Brands.AsQueryable();
            var brand = await _brandRepository.GetOneAsync(b => b.Id == id);
            if (brand is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."

                });
            }
            return Ok(new ApiResponse<Brand>()
            {
                IsSuccess = true,
                Message = "Brand Returned",
                Data = brand
            });
        }
        [HttpPost]
        public async Task<IActionResult> Create([FromForm] CreateUpdateBrandRequset createUpdateBrandRequset)
        {
            //var brand = new Brand();
            // Manual Mapping

            //brand.Name = createUpdateBrandRequset.Name;
            //brand.Description = createUpdateBrandRequset.Description;
            //brand.Status = createUpdateBrandRequset.Status;

            // Auto Mapping
            var brand = createUpdateBrandRequset.Adapt<Brand>();

            if (createUpdateBrandRequset.ImgFile != null && createUpdateBrandRequset.ImgFile.Length > 0)
            {
                var fileName = Guid.NewGuid().ToString() + "_" + createUpdateBrandRequset.ImgFile.FileName;
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\brand_images", fileName);
                using (var stream = System.IO.File.Create(filePath))
                {
                    createUpdateBrandRequset.ImgFile.CopyTo(stream);
                }
                brand.Img = fileName;
            }
            //_context.Brands.Add(brand);
            //_context.SaveChanges();
            await _brandRepository.AddAsync(brand);
            await _brandRepository.CommitAsync();
            return CreatedAtAction(nameof(GetOne), new { id = brand.Id }, new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Brand Created Successfuly"
            });
        }
        [Authorize(Roles = $"{CD.SUPER_ADMIN_ROLE} , {CD._ADMIN_ROLE} ")]

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromForm] CreateUpdateBrandRequset createUpdateBrandRequset)
        {
            //var brandinDB = _context.Brands.AsNoTracking().FirstOrDefault(b => b.Id == brand.Id);
            var brand = await _brandRepository.GetOneAsync(b => b.Id == id);

            //brand.Name = createUpdateBrandRequset.Name;
            //brand.Description = createUpdateBrandRequset.Description;
            //brand.Status = createUpdateBrandRequset.Status;
            brand = createUpdateBrandRequset.Adapt(brand);


            if (createUpdateBrandRequset.ImgFile != null && createUpdateBrandRequset.ImgFile.Length > 0)
            {
                var fileName = Guid.NewGuid().ToString() + "_" + createUpdateBrandRequset.ImgFile.FileName;
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\brand_images", fileName);
                using (var stream = System.IO.File.Create(filePath))
                {
                    createUpdateBrandRequset.ImgFile.CopyTo(stream);
                }
                var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", brand.Img);
                if (System.IO.File.Exists(oldPath))
                {
                    System.IO.File.Delete(oldPath);
                }
                brand.Img = fileName;
            }
            //_context.Brands.Update(brand);
            //_context.SaveChanges();
            _brandRepository.Update(brand);
            await _brandRepository.CommitAsync();
            return Ok(new ApiResponse<object>
            {
                 IsSuccess = true,
                 Message ="Brand Updated Successfuly",
                
            });
        }
        [Authorize(Roles = $"{CD.SUPER_ADMIN_ROLE} , {CD._ADMIN_ROLE} ")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            //var brand = _context.Brands.FirstOrDefault(c => c.Id == id);
            var brand = await _brandRepository.GetOneAsync(c => c.Id == id);
            if (brand == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess =false,
                    Message = "No additional data is available for this id."

                });
            }
            var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images\\brand_images", brand.Img);
            if (System.IO.File.Exists(oldPath))
            {
                System.IO.File.Delete(oldPath);
            }
            //_context.Brands.Remove(brand);
            //_context.SaveChanges();
            _brandRepository.Delete(brand);
            await _brandRepository.CommitAsync();
            return NoContent();
        }
    }
}
