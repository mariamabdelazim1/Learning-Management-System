using eLearning.Domain.Entities;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using eLearning.Application.DTOs.Requests;
using eLearning.Application.Contracts;

namespace eLearning.Application.Services
{
    public class LoginService : ILoginService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly IAuthService _authService;

        public LoginService(IUnitOfWork unitOfWork, IAuthService authService)
        {
            _unitOfWork = unitOfWork;
            _passwordHasher = new PasswordHasher<User>();
            _authService = authService;
        }

        public async Task<IActionResult> LoginAsync(LoginRequest request)
        {
            var userRepository = _unitOfWork.GetRepository<User>();

            // Attempt to retrieve the user
            var user = await userRepository.GetAsync(u => u.Username == request.Username);

            if (user == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Invalid username or password",
                    declaredType = (object)null,
                    statusCode = 401
                })
                { StatusCode = 401 };

            // Check if the password matches
            var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(user, user.Password, request.Password);

            if (passwordVerificationResult != PasswordVerificationResult.Success)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Invalid username or password",
                    declaredType = (object)null,
                    statusCode = 401
                })
                { StatusCode = 401 };

            // Generate the JWT token
            var token = _authService.GenerateToken(user);

            return new ObjectResult(new
            {
                value = new { token },
                message = "Login successful",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }
    }
}
