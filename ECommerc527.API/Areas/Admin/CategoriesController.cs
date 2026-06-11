using ECommerce527.API.Repositoreis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ECommerc527.API.Areas.Admin
{

    [Area(CD.ADMIN_AREA)]
    [Route("api/[area]/[controller]")]
    [ApiController]
    [Authorize(Roles = $"{CD.SUPER_ADMIN_ROLE} , {CD._ADMIN_ROLE} , {CD.EMPLOYEE_ROLE}, {CD.CUSTOMER_ROLE}")]
    public class CategoriesController : ControllerBase
    {
        IRepository<Category> _categoryRepository; //= new Repositoreis.Repository<Category>();

        public CategoriesController(IRepository<Category> categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }
        [HttpGet]
        public async Task<IActionResult> GetList()
        {
            //var categories = _context.Categories.AsQueryable();
            var categories = await _categoryRepository.GetAsync();


            return Ok(new ApiResponse<IEnumerable<Category>>()
            {
                IsSuccess = true,
                Message = "Categories Returned Successfuly",
                Data = categories
            });
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            //var categories = _context.Categories.AsQueryable();
            var category = await _categoryRepository.GetOneAsync(c=>c.Id == id);
            if(category is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."

                });
            }

            return Ok(new ApiResponse<Category>()
            {
                IsSuccess = true,
                Message = "Categories Returned Successfuly",
                Data = category
            });
        }
        [HttpPost]
        public async Task<IActionResult> Create(Category category)
        {

           
            //_context.Categories.Add(category);
            //_context.SaveChanges();
          var savedcategory =  await _categoryRepository.AddAsync(category);
            await _categoryRepository.CommitAsync();
            //Response.Cookies.Append("Success-Notification", "Category Cereatd Successfuly");
            return CreatedAtAction(nameof(GetOne),new {id = savedcategory.Entity.Id} , new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Category Cereatd Successfuly",
            });
            
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id ,Category categoryRequste)
        {
            var category = await _categoryRepository.GetOneAsync(c => c.Id == id);
            if (category == null)
                return NotFound(new ApiResponse<object>()
            {
                IsSuccess = false,
                Message = "No additional data is available for this id."

                });
         
            category.Name = categoryRequste.Name;
            category.Description = categoryRequste.Description;
            category.Status = categoryRequste.Status;
            //_context.Categories.Update(category);
            //_context.SaveChanges();
            _categoryRepository.Update(category);
            await _categoryRepository.CommitAsync();

            return Ok(new ApiResponse<Category>()
            {
                IsSuccess = true,
                Message = "Categories updated Successfuly",
                Data = category
            });
        }

        [Authorize(Roles = $"{CD.SUPER_ADMIN_ROLE} , {CD._ADMIN_ROLE}")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            //var category = _context.Categories.FirstOrDefault(c => c.Id == id);
            var category = await _categoryRepository.GetOneAsync(c => c.Id == id);
            if (category == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."

                });
            }
            //_context.Categories.Remove(category);
            //_context.SaveChanges();
            _categoryRepository.Delete(category);
            await _categoryRepository.CommitAsync();
            return NoContent();
            
        }
    }
}
