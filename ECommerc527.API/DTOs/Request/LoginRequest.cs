using System.ComponentModel.DataAnnotations;

namespace ECommerc527.API.DTOs.Request
{
    public class LoginRequest
    {
        public string UserNameOrEmail { get; set; }
        [DataType(DataType.Password), Compare(nameof(Password))]
        public string Password { get; set; }
        public bool RememberMe { get; set; }

    }
}
