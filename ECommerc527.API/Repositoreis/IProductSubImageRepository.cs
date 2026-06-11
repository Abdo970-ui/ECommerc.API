namespace ECommerce527.API.Repositoreis
{
    public interface IProductSubImageRepository : IRepository<ProductSubImage> 
    {
        public void RemoveRange(IEnumerable<ProductSubImage> productSubImages);
    }
}
