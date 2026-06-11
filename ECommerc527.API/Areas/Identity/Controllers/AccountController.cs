using ECommerc527.API.JwtFeatures;
using ECommerce527.API.Repositoreis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using NuGet.Protocol.Core.Types;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ECommerc527.API.Areas.Identity.Controllers
{

    [Area(CD.IDENTITY_EREA)]
    [Route("api/[area]/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailSender _emailSender;
        private readonly IRepository<ApplicationUserOtp> _applicationUserOtpRepository;
        private readonly IConfiguration _config;
        private readonly IJwtHandler _jwtHandler;


        public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IEmailSender emailSender, IRepository<ApplicationUserOtp> applicationUserOtpRepository, IConfiguration config, IJwtHandler jwtHandler)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
            _applicationUserOtpRepository = applicationUserOtpRepository;
            _config = config;
            _jwtHandler = jwtHandler;
        }

        [HttpPost("Register")]
        public async Task<IActionResult> Register(RegisterRequest registerRequest)
        {
            ApplicationUser user = new ApplicationUser()
            {
                Name = registerRequest.Name,
                Address = registerRequest.Address,
                Email = registerRequest.Email,
                UserName = registerRequest.UserName,

            };

            var result = await _userManager.CreateAsync(user, registerRequest.Password);
            if (!result.Succeeded)
            {

                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid Data",
                    Errors = result.Errors.Select(e => e.Description)
                });
            }
            
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = Url.Action(nameof(ConfirmEmail), "Account", new { area = "Identity", userId = user.Id, token }, Request.Scheme);
            await _emailSender.SendEmailAsync(
                registerRequest.Email,
                "Ecommerce527 Confirm Email",
                $"<h1>click <a href={link}> here </a> to confirm Your Email </h1>");
            await _userManager.AddToRoleAsync(user, CD.CUSTOMER_ROLE);
            return CreatedAtAction(nameof(Login), new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "User Registered Successfully",
            });
                

        }
        [HttpPost("Login")]
        public async Task<IActionResult> Login(LoginRequest loginRequest)
        {
            var user = await _userManager.FindByEmailAsync(loginRequest.UserNameOrEmail)
                ?? await _userManager.FindByNameAsync(loginRequest.UserNameOrEmail);
            if (user is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid UserName Or Password",
                });
            }
            var result = await _signInManager.CheckPasswordSignInAsync(user, loginRequest.Password, true);

            if (!result.Succeeded)
            {
                List<string> errors = new List<string>();
                if (result.IsLockedOut)
                {
                    errors.Add("You are loked now try again to later");

                }
                else if (result.IsNotAllowed)
                {
                    errors.Add("Please Confirm Your Email First");

                }
                else
                {
                    errors.Add("Invalid User Or Password");
                }
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid Data",
                    Errors = errors
                });
            }

            var token = await _jwtHandler.GenerateAccessTokenAsync(user);
            var refreshToken = _jwtHandler.GenerateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(14);
           await _userManager.UpdateAsync(user);

            return Ok(new AuthenticatedResponse()
            {
                AccessToken = token,
                RefreshToken = refreshToken

            });
        }



        [HttpPost]
        [Route("refresh")]
        public async Task<IActionResult> Refresh(TokenApiModel tokenApiModel)
        {
            if (tokenApiModel is null)
                return BadRequest("Invalid client request");
            string accessToken = tokenApiModel.AccessToken;
            string refreshToken = tokenApiModel.RefreshToken;
            var principal = _jwtHandler.GetPrincipalFromExpiredToken(accessToken);
            var username = principal.Identity.Name; //this is mapped to the Name claim by default
            var user =await _userManager.FindByNameAsync(username);
            if (user is null || user.RefreshToken != refreshToken || user.RefreshTokenExpiryTime <= DateTime.Now)
                return BadRequest("Invalid client request");
            var newAccessToken =await _jwtHandler.GenerateAccessTokenAsync(user);
            var newRefreshToken = _jwtHandler.GenerateRefreshToken();
            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(10);
           await _userManager.UpdateAsync(user);
            return Ok(new AuthenticatedResponse()
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken
            });
        }



        [HttpGet("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid User",
                });
            }
            var result = await _userManager.ConfirmEmailAsync(user, token);
            if (!result.Succeeded)
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Can't Confirmed Email",
                    Errors = result.Errors.Select(e=>e.Description),
                });
            }
            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Confirmed Email Successfuly",
            });


        }
        [HttpPost("ResendEmailConfairmation")]
        public async Task<IActionResult> ResendEmailConfairmation(ResendEmailConfairmationRequest resendEmailConfairmationRequest)
        {
            var user = await _userManager.FindByEmailAsync(resendEmailConfairmationRequest.UserNameOrEmail)
              ?? await _userManager.FindByNameAsync(resendEmailConfairmationRequest.UserNameOrEmail);
            if (user is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid User",
                });
            }
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = Url.Action(nameof(ConfirmEmail), "Account", new { area = "Identity", userId = user.Id, token }, Request.Scheme);
            await _emailSender.SendEmailAsync(
                user.Email,
                "Ecommerce527 Confirm Email",
                $"<h1>click <a href={link}> here </a> to confirm Your Email </h1>");
            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Resend Email Confairmation Successfully",
            });

        }
        [HttpPost("ForgetPassword")]
        public async Task<IActionResult> ForgetPassword(ForgetPasswordRequest forgetPasswordRequest)
        {
            var user = await _userManager.FindByEmailAsync(forgetPasswordRequest.UserNameOrEmail)
              ?? await _userManager.FindByNameAsync(forgetPasswordRequest.UserNameOrEmail);
            if (user is null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid UserName Or Password",
                });
            }
            var applicationUserOtps = await _applicationUserOtpRepository.GetAsync(e => e.ApplicationUserId == user.Id);
            var count = applicationUserOtps.Count(e => (DateTime.UtcNow - e.CreatedAt).TotalHours <= 24);
            if (count >= 5)
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "To many attmpes please try again later",
                });
            }
            var otp = new Random().Next(1000, 9999).ToString();
            var applicationUserOtp = new ApplicationUserOtp(user.Id, otp);
            await _applicationUserOtpRepository.AddAsync(applicationUserOtp);
            await _applicationUserOtpRepository.CommitAsync();
            await _emailSender.SendEmailAsync(
               user.Email,
               "Ecommerce527 Forget Password",
               $"<h1>use this otp <span style =\"color: red\">{otp}</span> to reset your password </h1>");
            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Otp Send Successfuly",
            });
        }
        [HttpPost("ValidateOtp")]
        public async Task<IActionResult> ValidateOtp(ValidateOtpRequest validateOtpRequest)
        {
            
            var user = await _userManager.FindByIdAsync(validateOtpRequest.userId);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid User",
                });

            }
            var otps = await _applicationUserOtpRepository.GetAsync(e =>
               e.ApplicationUserId == user.Id &&
               e.IsValid == true &&
               e.ValidTo >= DateTime.UtcNow
                );
            var otp = otps.OrderByDescending(e => e.CreatedAt).FirstOrDefault();
            if (otp is null || otp.OTP != validateOtpRequest.OTP)
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "invalid / Expired OTP",
                });
            }
            otp.IsValid = false;
            await _applicationUserOtpRepository.CommitAsync();

            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Otp Confirmed",
            });
        }
        [HttpPost("NewPassword")]
        public async Task<IActionResult> NewPassword(NewPasswordRequest newPasswordVM)
        {
          
            var user = await _userManager.FindByIdAsync(newPasswordVM.UserId);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid User",
                });

            }
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token , newPasswordVM.Password);
            if (!result.Succeeded)
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid User",
                    Errors = result.Errors.Select(e=>e.Description),
                });
            }
            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Reset Password Successfuly",
            });
        }
    }
}
