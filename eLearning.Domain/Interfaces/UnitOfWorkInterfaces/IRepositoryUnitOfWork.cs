using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using eLearning.Domain.Interfaces.GenericRepositoryInterfaces;
namespace eLearning.Domain.Interfaces.UnitOfWorkInterfaces
{
    public interface IRepositoryUnitOfWork
    {
        IGenericRepository<T> GetRepository<T>() where T : class;
    }
}
