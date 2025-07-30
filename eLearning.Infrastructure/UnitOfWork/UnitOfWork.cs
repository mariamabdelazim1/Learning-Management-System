using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using eLearning.Infrastructure.Persistence;

using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Infrastructure.UnitOfWork
{
    public partial class UnitOfWorkImpl : IUnitOfWork
    {
        private readonly eLearningDbContext _context;
       // private readonly IHttpContextAccessor _httpContextAccessor;
        private bool _disposed;

        private readonly Dictionary<Type, object> _repositories = new();

        public UnitOfWorkImpl(eLearningDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            //_httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));

           // SetUserContext();
        }
        
        public DbContext GetDbContext()
        {
            return _context;
        }

        /*private void SetUserContext()
        {
            var userIdClaim = _httpContextAccessor.HttpContext?.User?.Claims?.FirstOrDefault()?.Value;
            if (!string.IsNullOrWhiteSpace(userIdClaim))
            {
                _context._userId = userIdClaim;
            }
        }*/
    }
}
