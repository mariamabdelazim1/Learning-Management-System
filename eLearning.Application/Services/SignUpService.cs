using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using eLearning.Domain.Entities;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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

            // Check if user already exists
            var existingUser = await userRepository.GetAsync(u => u.Username == request.Username);
            if (existingUser != null)
                return new ConflictObjectResult("Username is already taken.");

            // Create a new user object
            var user = new User
            {
                Username = request.Username,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                PhoneNo = request.PhoneNo,
                Role = request.Role 
            };

            // Hash the password before saving it
            user.Password = _passwordHasher.HashPassword(user, request.Password);

            // Add the user to the repository
            await userRepository.AddAsync(user);
            await _unitOfWork.SaveAsync();

            return new OkObjectResult("User registered successfully!");
        }
    }
}
