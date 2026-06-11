using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace ECommerce527.API.Validation
{
    public class MinMaxCustomAttribute : ValidationAttribute
    {
        private int MinLength;
        private int MaxLength;
        public MinMaxCustomAttribute(int minLength, int maxLength)
        {
         this.MinLength = minLength;
         this.MaxLength = maxLength;
      
        }
        public override string FormatErrorMessage(string name)
        {
           return $"the { name } is must be between { MinLength } and { MaxLength } ";
        } 

        public override bool IsValid(object? value)
        {
            if(value is string name)
            {
                return name.Length > MinLength && name.Length <= MaxLength;
            }
            return false;
        }
    }
}
