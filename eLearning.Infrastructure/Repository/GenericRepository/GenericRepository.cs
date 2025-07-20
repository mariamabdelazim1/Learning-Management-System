using eLearning.Domain.Interfaces.GenericRepositoryInterfaces;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using eLearning.Infrastructure.Persistence;

namespace eLearning.Infrastructure.Repository.GenericRepository
{
    public partial class GenericRepository<T>: IGenericRepository<T> where T : class
    {
        protected readonly eLearningDbContext _context;
        protected readonly DbSet<T> _dbSet;
        protected readonly PropertyInfo[] _propertyInfos;
        protected PropertyInfo[] PropertyInfos;

        public GenericRepository(eLearningDbContext context)
        {
            _context = context;
            _dbSet = _context.Set<T>();
            _propertyInfos = typeof(T).GetProperties();
            PropertyInfos = typeof(T).GetProperties();
        }
    }
}
