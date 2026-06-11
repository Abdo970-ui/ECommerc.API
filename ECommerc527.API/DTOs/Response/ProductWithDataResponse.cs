namespace ECommerc527.API.DTOs.Response
{
    public class ProductWithDataResponse
    {
        public IEnumerable<Product> Products { get; set; }
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
    }
}
