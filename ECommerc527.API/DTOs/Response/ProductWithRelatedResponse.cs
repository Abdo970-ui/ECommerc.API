namespace ECommerc527.API.DTOs.Response
{
    public class ProductWithRelatedResponse
    {
        public Product Product { get; set; }
        public IEnumerable<Product> RelatedProducts { get; set; }
    }
}
