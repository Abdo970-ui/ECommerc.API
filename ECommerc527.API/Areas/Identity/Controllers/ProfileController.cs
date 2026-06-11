using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using static Microsoft.CodeAnalysis.CSharp.SyntaxTokenParser;

namespace ECommerc527.API.Areas.Identity.Controllers
{
    [Route("api/[area]/[controller]")]
    [ApiController]
    [Authorize]
    [Area(CD.IDENTITY_EREA)]
    public class ProfileController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ProfileController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }
        [HttpGet("GetInfo")]
        public async Task<IActionResult> GetInfo()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid User",
                });
            }
            // Mapping 

            //var applicationuserVM = new ApplicationUserVM();
            //applicationuserVM.Name = user.Name;
            //applicationuserVM.Address = user.Address;
            //applicationuserVM.PhoneNumber = user.PhoneNumber;
            //applicationuserVM.Email = user.Email;

            // أو 

            var applicationuserVM = user.Adapt<ApplicationUserResponse>();


            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "User Returned Successfuly",
                Data = applicationuserVM
            });
        }
        [HttpPost("UpdateProfile")]
        public async Task<IActionResult> UpdateProfile(ApplicationUserRequest applicationuserRequest)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid User",
                });
            }
            //var useDb = applicationuserVM.Adapt<ApplicationUser>();
            user.Name = applicationuserRequest.Name;
            user.Address = applicationuserRequest.Address;
            user.PhoneNumber = applicationuserRequest.PhoneNumber;
            // مينفعش اكتب الايميل عشان ممكن يكون متعلق بيه اي حاجة تانية ومينفعش يتغير
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "User Updated Fieald",
                    Errors = result.Errors.Select(e => e.Description)
                });
            }
            else
            {
                //_signInManager.
                return Ok(new ApiResponse<object>()
                {
                    IsSuccess = true,
                    Message = "User Updated Succsessfuly",
                });
            }
        }
        [HttpPost("UpdatePassword")]

        public async Task<IActionResult> UpdatePassword(ApplicationUserRequest applicationuserRequest)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid User",
                });
            }
            var result = await _userManager.ChangePasswordAsync(user, applicationuserRequest.CurrentPassword, applicationuserRequest.NewPassword);
            if (!result.Succeeded)
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Change Password field",
                });
            }
            else
            {
                return Ok(new ApiResponse<object>()
                {
                    IsSuccess = true,
                    Message = "Password Changed Succsessfuly",
                });

            }
        }
    }
}
