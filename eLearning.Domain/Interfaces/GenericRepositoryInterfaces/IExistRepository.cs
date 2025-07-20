using System.Linq.Expressions;
namespace eLearning.Domain.Interfaces.GenericRepositoryInterfaces
{
    public interface IExistRepository<T> where T : class
    {
        bool Exists(Expression<Func<T, bool>> filter);
    }
}
