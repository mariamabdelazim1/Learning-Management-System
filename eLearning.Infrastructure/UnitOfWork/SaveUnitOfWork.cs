using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;

namespace eLearning.Infrastructure.UnitOfWork
{
    public partial class UnitOfWorkImpl : ISaveUnitOfWork
    {
        public int Save()
        {
            return _context.SaveChanges();
        }

        public async Task<int> SaveAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
