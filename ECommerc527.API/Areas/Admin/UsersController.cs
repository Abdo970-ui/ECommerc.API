using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ECommerc527.API.Areas.Admin
{
    [Route("api[area]/[controller]")]
    [ApiController]
    [Authorize(Roles = $"{CD.SUPER_ADMIN_ROLE} , {CD._ADMIN_ROLE} ")]
    [Area(CD.ADMIN_AREA)]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UsersController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }
        [HttpGet]
        public IActionResult Get()
        {
            var users = _userManager.Users;
            return Ok(new ApiResponse<IEnumerable<ApplicationUser>>()
            {
                IsSuccess = true,
                Message = "Users Returned",
                Data = users.AsEnumerable()
            });
        }
        [HttpPut("{id}/LockUnLock")]
        public async Task<IActionResult> LockUnLock(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "No additional data is available for this id."

                });
            }
            bool isSuperAdmin = await _userManager.IsInRoleAsync(user, CD.SUPER_ADMIN_ROLE);
            if (isSuperAdmin)
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "مينفعش تعمل لوك للسوبر أدمن ينجم"

                });
            }
            bool Lock = false;
            // user is unLoked
            if (user.LockoutEnd is null || DateTime.UtcNow > user.LockoutEnd)
            {
                await _userManager.SetLockoutEndDateAsync(user, DateTime.UtcNow.AddMinutes(5));
                Lock = true;
              
            }
            else
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
            
            }
            return Ok(new ApiResponse<object>()
            {
                IsSuccess = false,
                Message = Lock? "User Locked Succsessfuly !!" : "User UnLocked Succsessfuly"

            });
        }
    }
}
