namespace ECommerce527.API.Repositoreis
{
    public interface IProductColorRepository : IRepository<ProductColor>
    {
        public void RemoveRange(IEnumerable<ProductColor> ProductColors);
    }
}
