using eLearning.Domain.Interfaces.GenericRepositoryInterfaces;
using System.Linq.Expressions;

namespace eLearning.Infrastructure.Repository.GenericRepository
{
    public partial class GenericRepository<T>: IExistRepository<T>
    {
        public bool Exists(Expression<Func<T, bool>> filter)
        {
            return _dbSet.Any(filter);
        }
    }
}
