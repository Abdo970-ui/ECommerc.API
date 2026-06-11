using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ECommerc527.API.DTOs.Response
{
    public class ApplicationUserResponse
    {
        public string? Id { get; set; }
        public string? Name {get;set;}
        public string? Email {get;set;}
        public string? Address {get;set;}
        public string? PhoneNumber {get;set;}
        [DataType(DataType.Password)]
        public string? NewPassword { get;set;}
        [DataType(DataType.Password)]
        public string? CurrentPassword { get;set;}


    }
}
