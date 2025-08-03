using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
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
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Authorization token is missing or malformed.",
                    declaredType = (object)null,
                    statusCode = 401
                })
                { StatusCode = 401 };
            }

            var username = _authService.ExtractUsernameFromToken(token);
            var role = _authService.ExtractRoleFromToken(token);

            // Check if the new username is already taken by any user, excluding the current user
            if (!string.IsNullOrEmpty(request.Username) &&
                await userRepository.Query().AnyAsync(t => t.Username == request.Username && t.Username != username))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Username is already taken.",
                    declaredType = (object)null,
                    statusCode = 409
                })
                { StatusCode = 409 };
            }

            // Check if the new email is already taken by any user, excluding the current user
            if (!string.IsNullOrEmpty(request.Email) &&
                await userRepository.Query().AnyAsync(t => t.Email == request.Email && t.Username != username))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Email is already taken.",
                    declaredType = (object)null,
                    statusCode = 409
                })
                { StatusCode = 409 };
            }

            // Update user details based on role
            if (role == UserRole.Admin.ToString())
            {
                var admin = await userRepository.Query()
                    .OfType<Admin>()
                    .FirstOrDefaultAsync(t => t.Username == username);

                if (admin == null) return new ObjectResult(new
                {
                    value = new { },
                    message = "Admin not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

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

                if (student == null) return new ObjectResult(new
                {
                    value = new { },
                    message = "Student not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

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

                if (teacher == null) return new ObjectResult(new
                {
                    value = new { },
                    message = "Teacher not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

                if (!string.IsNullOrEmpty(request.Username)) teacher.Username = request.Username;
                if (!string.IsNullOrEmpty(request.FirstName)) teacher.FirstName = request.FirstName;
                if (!string.IsNullOrEmpty(request.LastName)) teacher.LastName = request.LastName;
                if (!string.IsNullOrEmpty(request.Email)) teacher.Email = request.Email;
                if (!string.IsNullOrEmpty(request.PhoneNo)) teacher.PhoneNo = request.PhoneNo;
            }

            // Save changes to the database
            await _unitOfWork.SaveAsync();

            return new ObjectResult(new
            {
                value = new { },
                message = "User details updated successfully!",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }
    }
}
