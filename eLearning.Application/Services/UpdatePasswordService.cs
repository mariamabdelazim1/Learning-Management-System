using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using eLearning.Domain.Entities;
using eLearning.Domain.Enums;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace eLearning.Application.Services
{
    public class UpdatePasswordService : IUpdatePasswordService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthService _authService;

        public UpdatePasswordService(IUnitOfWork unitOfWork, IHttpContextAccessor httpContextAccessor, IAuthService authService)
        {
            _unitOfWork = unitOfWork;
            _passwordHasher = new PasswordHasher<User>();
            _httpContextAccessor = httpContextAccessor;
            _authService = authService;
        }

        public async Task<IActionResult> updatePassword(UpdatePasswordRequest request)
        {
            // Get the user repository
            var userRepository = _unitOfWork.GetRepository<User>();

            // Extract the authorization token from the request
            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Authorization token is missing or malformed.",
                    declaredType = (object)null,
                    statusCode = 401
                })
                { StatusCode = 401 };
            }

            // Extract the username and role from the token
            var username = _authService.ExtractUsernameFromToken(token);
            var role = _authService.ExtractRoleFromToken(token);

            // Retrieve the user based on the username
            var user = await userRepository.Query().FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "User not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Verify the old password
            var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(user, user.Password, request.OldPassword);
            if (passwordVerificationResult == PasswordVerificationResult.Failed)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Old password is incorrect.",
                    declaredType = (object)null,
                    statusCode = 401
                })
                { StatusCode = 401 };
            }

            // Hash the new password
            var hashedNewPassword = _passwordHasher.HashPassword(user, request.NewPassword);

            // Update the password field
            user.Password = hashedNewPassword;

            // Save the updated user
            await _unitOfWork.SaveAsync();

            return new ObjectResult(new
            {
                value = new { },
                message = "Password updated successfully!",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }
    }
}
