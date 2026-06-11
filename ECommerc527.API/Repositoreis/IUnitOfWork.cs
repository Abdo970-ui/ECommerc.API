namespace ECommerce527.API.Repositoreis
{
    public interface IUnitOfWork : IDisposable
    {
        IRepository<Category> CategoryRepository { get; }   
        IRepository<Brand> BrandRepository { get; }   
        IRepository<Product> ProductRepository { get; }   
        IProductColorRepository ProductColorRepository { get; }
        IProductSubImageRepository ProductSubImageRepository { get; }


    }
}
