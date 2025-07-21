using eLearning.Domain.Entities;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
                return new UnauthorizedObjectResult("Invalid username or password");

            // Check if the password matches
            var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(user, user.Password, request.Password);

            if (passwordVerificationResult != PasswordVerificationResult.Success)
                return new UnauthorizedObjectResult("Invalid username or password");

            // Generate the JWT token
            var token = _authService.GenerateToken(user);
            return new OkObjectResult(new { token });
        }
    }
}
