using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NuGet.Protocol.Core.Types;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace ECommerce527.API.Repositoreis
{
    public class Repository<T> : IRepository<T> where T : class
    {
      protected ApplicationDbContext _context;
        DbSet<T> _dbset;
        public Repository(ApplicationDbContext context)
        {
            _context = context; //= new ApplicationDbContext();
            _dbset = _context.Set<T>();
           
        }

        public async Task<EntityEntry<T>> AddAsync(T entity)
        {
          return await _dbset.AddAsync(entity);

        }
        public async Task<IEnumerable<T>>GetAsync(
            Expression<Func<T ,bool >>? filter = null,
            Expression<Func<T ,object>>[]? includes = null,
            bool tracked = true
            
            )
        {
            var entites = _dbset.AsQueryable();
            // filter
            if (filter != null)
            {
                entites = entites.Where(filter);
            }
            if (includes != null)
            {
                foreach (var include in includes)
                    entites = entites.Include(include);
            }
            if (!tracked)
            {

            entites = entites.AsNoTracking();
            }
            return await entites.ToListAsync();
        }
        public async Task<T?> GetOneAsync(
           Expression<Func<T, bool>>? filter = null,
           Expression<Func<T, object>>[]? includes = null,
           bool tracked = true

           )
        {
            var entites = _dbset.AsQueryable();
            // filter
            if (filter != null)
            {
                entites = entites.Where(filter);
            }
            if (includes != null)
            {
                foreach (var include in includes)
                    entites = entites.Include(include);
            }
            if (!tracked)
            {

                entites = entites.AsNoTracking();
            }
            return await entites.FirstOrDefaultAsync();
        }
        public void Update(T entity)
        {
            _dbset.Update(entity);   
        }
        public void Delete(T entity)
        {
            _dbset.Remove(entity);
        }
        public async Task<int> CommitAsync()
        {
            try
            {
                return await _context.SaveChangesAsync();

            }
            catch (Exception ex)
            {
                return -1;
            }
        }
    }
}
