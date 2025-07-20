namespace eLearning.Domain.Interfaces.GenericRepositoryInterfaces
{
    public interface IGenericRepository<T> :
          IAddRepository<T>,
          IDeleteRepository<T>,
          IUpdateRepository<T>,
          IRetrieveRepository<T>,
          IExistRepository<T>
          where T : class
    {
    }
}
