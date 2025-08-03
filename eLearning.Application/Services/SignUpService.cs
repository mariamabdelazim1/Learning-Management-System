using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using eLearning.Domain.Entities;
using eLearning.Domain.Enums;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace eLearning.Application.Services
{
    public class SignUpService : ISignUpService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly PasswordHasher<User> _passwordHasher;

        public SignUpService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
            _passwordHasher = new PasswordHasher<User>();
        }

        public async Task<IActionResult> SignUpAsync(SignUpRequest request)
        {
            var userRepository = _unitOfWork.GetRepository<User>();

            // Check if username already exists
            var existingUser = await userRepository.GetAsync(u => u.Username == request.Username);
            if (existingUser != null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Username is already taken.",
                    declaredType = (object)null,
                    statusCode = 409
                })
                { StatusCode = 409 };

            // Create user based on role
            User user = request.Role switch
            {
                UserRole.Admin => new Admin(),
                UserRole.Teacher => new Teacher(),
                UserRole.Student => new Student(),
                _ => new User()
            };

            // Set user properties
            user.FirstName = request.FirstName;
            user.LastName = request.LastName;
            user.Username = request.Username;
            user.Email = request.Email;
            user.PhoneNo = request.PhoneNo;
            user.Role = request.Role;
            user.Password = _passwordHasher.HashPassword(user, request.Password);

            // Add the user to the repository
            await userRepository.AddAsync(user);
            await _unitOfWork.SaveAsync();

            // Return success response
            return new ObjectResult(new
            {
                value = new { },
                message = "User registered successfully!",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }
    }
}
