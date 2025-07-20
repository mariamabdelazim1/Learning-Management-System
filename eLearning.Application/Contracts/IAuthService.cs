using eLearning.Domain.Entities;

namespace eLearning.Application.Contracts
{
    public interface IAuthService
    {
        string GenerateToken(User user);
    }
}