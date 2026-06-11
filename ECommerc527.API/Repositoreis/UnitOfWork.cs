namespace ECommerce527.API.Repositoreis
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext context;

        public UnitOfWork(IRepository<Category> CategoryRepository , IRepository<Brand> BrandRepository
            ,IRepository<Product> ProductRepository , IProductColorRepository ProductColorRepository , 
            IProductSubImageRepository ProductSubImageRepository , ApplicationDbContext context)
        {
            this.CategoryRepository = CategoryRepository;
            this.BrandRepository = BrandRepository;
            this.ProductRepository = ProductRepository;
            this.ProductColorRepository = ProductColorRepository;
            this.ProductSubImageRepository = ProductSubImageRepository;
            this.context = context;
        }

        public IRepository<Category> CategoryRepository { get; }
        public IRepository<Brand> BrandRepository { get; }
        public IRepository<Product> ProductRepository { get; }
        public IProductColorRepository ProductColorRepository { get; }
        public IProductSubImageRepository ProductSubImageRepository { get; }
     
        
        public void Dispose()
        {
            context.Dispose();
        }
    }
}
