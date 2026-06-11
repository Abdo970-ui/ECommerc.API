namespace ECommerce527.API.Repositoreis
{
    public class ProductColorRepository : Repository<ProductColor>  , IProductColorRepository
    {
        public ProductColorRepository(ApplicationDbContext context) : base(context)
        {
        }

        public void RemoveRange(IEnumerable<ProductColor> ProductColors)
        {
            _context.ProductColors.RemoveRange(ProductColors);
        }
    }
    
}
