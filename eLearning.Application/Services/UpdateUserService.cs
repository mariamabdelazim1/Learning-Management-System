using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using eLearning.Domain.Entities;
using eLearning.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
namespace eLearning.Application.Services
{
    public class UpdateUserService : IUpdateUserService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuthService _authService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public UpdateUserService(IUnitOfWork unitOfWork, IAuthService authService, IHttpContextAccessor httpContextAccessor)
        {
            _unitOfWork = unitOfWork;
            _authService = authService;
            _httpContextAccessor = httpContextAccessor;
        }
        public async Task<IActionResult> updateUserDetails(UpdateRequest request)
        {
            var userRepository = _unitOfWork.GetRepository<User>();
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);
            var role = _authService.ExtractRoleFromToken(token);

            // Check if the new username is already taken by any user, excluding the current user
            if (!string.IsNullOrEmpty(request.Username) &&
                await userRepository.Query().AnyAsync(t => t.Username == request.Username && t.Username != username))
            {
                return new ConflictObjectResult("Username is already taken.");
            }

            // Check if the new email is already taken by any user, excluding the current user
            if (!string.IsNullOrEmpty(request.Email) &&
                await userRepository.Query().AnyAsync(t => t.Email == request.Email && t.Username != username)) // Corrected this condition
            {
                return new ConflictObjectResult("Email is already taken.");
            }

            // Update user details based on role
            if (role == UserRole.Admin.ToString())
            {
                var admin = await userRepository.Query()
                    .OfType<Admin>()
                    .FirstOrDefaultAsync(t => t.Username == username);

                if (admin == null) return new NotFoundObjectResult("Admin not found.");

                if (!string.IsNullOrEmpty(request.Username)) admin.Username = request.Username;
                if (!string.IsNullOrEmpty(request.FirstName)) admin.FirstName = request.FirstName;
                if (!string.IsNullOrEmpty(request.LastName)) admin.LastName = request.LastName;
                if (!string.IsNullOrEmpty(request.Email)) admin.Email = request.Email;
                if (!string.IsNullOrEmpty(request.PhoneNo)) admin.PhoneNo = request.PhoneNo;
            }

            if (role == UserRole.Student.ToString())
            {
                var student = await userRepository.Query()
                    .OfType<Student>()
                    .FirstOrDefaultAsync(t => t.Username == username);

                if (student == null) return new NotFoundObjectResult("Student not found.");

                if (!string.IsNullOrEmpty(request.Username)) student.Username = request.Username;
                if (!string.IsNullOrEmpty(request.FirstName)) student.FirstName = request.FirstName;
                if (!string.IsNullOrEmpty(request.LastName)) student.LastName = request.LastName;
                if (!string.IsNullOrEmpty(request.Email)) student.Email = request.Email;
                if (!string.IsNullOrEmpty(request.PhoneNo)) student.PhoneNo = request.PhoneNo;
            }

            if (role == UserRole.Teacher.ToString())
            {
                var teacher = await userRepository.Query()
                    .OfType<Teacher>()
                    .FirstOrDefaultAsync(t => t.Username == username);

                if (teacher == null) return new NotFoundObjectResult("Teacher not found.");

                if (!string.IsNullOrEmpty(request.Username)) teacher.Username = request.Username;
                if (!string.IsNullOrEmpty(request.FirstName)) teacher.FirstName = request.FirstName;
                if (!string.IsNullOrEmpty(request.LastName)) teacher.LastName = request.LastName;
                if (!string.IsNullOrEmpty(request.Email)) teacher.Email = request.Email;
                if (!string.IsNullOrEmpty(request.PhoneNo)) teacher.PhoneNo = request.PhoneNo;
            }

            // Save changes to the database
            await _unitOfWork.SaveAsync();
            return new OkObjectResult("User details updated successfully!");
        }


    }
}
