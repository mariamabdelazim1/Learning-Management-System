using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Responses;
using eLearning.Application.DTOs.Requests;
using eLearning.Domain.Entities;
using eLearning.Domain.Enums;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Application.Services
{
    public class GetUsersService : IGetUsersService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthService _authService;

        public GetUsersService(IUnitOfWork unitOfWork, IHttpContextAccessor httpContextAccessor, IAuthService authService)
        {
            _unitOfWork = unitOfWork;
            _httpContextAccessor = httpContextAccessor;
            _authService = authService;
        }

        public async Task<IActionResult> GetTeachers()
        {
            var userRepository = _unitOfWork.GetRepository<User>();
            var teachers = await userRepository.Query()
                .OfType<Teacher>()
                .ToListAsync();

            var teacherDtos = teachers.Select(t => new GetTeacherResponse
            {
                UserId = t.UserId,
                Username = t.Username,
                Email = t.Email,
                PhoneNo = t.PhoneNo,
                FirstName = t.FirstName,
                LastName = t.LastName,
                Role = t.Role,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            }).ToList();

            return new ObjectResult(new
            {
                value = teacherDtos,
                message = "Teachers retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetTeacherByUsername(string username)
        {
            var userRepository = _unitOfWork.GetRepository<User>();

            var teacher = await userRepository.Query()
                .OfType<Teacher>()
                .FirstOrDefaultAsync(t => t.Username == username);

            if (teacher == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Teacher with username '{username}' not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            var dto = new GetTeacherResponse
            {
                UserId = teacher.UserId,
                Username = teacher.Username,
                Email = teacher.Email,
                PhoneNo = teacher.PhoneNo,
                FirstName = teacher.FirstName,
                LastName = teacher.LastName,
                Role = teacher.Role,
                CreatedAt = teacher.CreatedAt,
                UpdatedAt = teacher.UpdatedAt
            };

            return new ObjectResult(new
            {
                value = dto,
                message = "Teacher details retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetAdmins()
        {
            var userRepository = _unitOfWork.GetRepository<User>();
            var admins = await userRepository.Query()
                .OfType<Admin>()
                .ToListAsync();

            var adminDtos = admins.Select(t => new GetAdminResponse
            {
                UserId = t.UserId,
                Username = t.Username,
                Email = t.Email,
                PhoneNo = t.PhoneNo,
                FirstName = t.FirstName,
                LastName = t.LastName,
                Role = t.Role,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            }).ToList();

            return new ObjectResult(new
            {
                value = adminDtos,
                message = "Admins retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetAdminByUsername(string username)
        {
            var userRepository = _unitOfWork.GetRepository<User>();

            var admin = await userRepository.Query()
                .OfType<Admin>()
                .FirstOrDefaultAsync(t => t.Username == username);

            if (admin == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Admin with username '{username}' not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            var dto = new GetAdminResponse
            {
                UserId = admin.UserId,
                Username = admin.Username,
                Email = admin.Email,
                PhoneNo = admin.PhoneNo,
                FirstName = admin.FirstName,
                LastName = admin.LastName,
                Role = admin.Role,
                CreatedAt = admin.CreatedAt,
                UpdatedAt = admin.UpdatedAt
            };

            return new ObjectResult(new
            {
                value = dto,
                message = "Admin details retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetStudents()
        {
            var userRepository = _unitOfWork.GetRepository<User>();
            var students = await userRepository.Query()
                .OfType<Student>()
                .ToListAsync();

            var studentDtos = students.Select(t => new GetStudentResponse
            {
                UserId = t.UserId,
                Username = t.Username,
                Email = t.Email,
                PhoneNo = t.PhoneNo,
                FirstName = t.FirstName,
                LastName = t.LastName,
                Role = t.Role,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                Level = t.Level,
                LeaderboardId = t.LeaderboardId
            }).ToList();

            return new ObjectResult(new
            {
                value = studentDtos,
                message = "Students retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetStudentByUsername(string username)
        {
            var userRepository = _unitOfWork.GetRepository<User>();

            var student = await userRepository.Query()
                .OfType<Student>()
                .FirstOrDefaultAsync(t => t.Username == username);

            if (student == null)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Student with username '{username}' not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            var dto = new GetStudentResponse
            {
                UserId = student.UserId,
                Username = student.Username,
                Email = student.Email,
                PhoneNo = student.PhoneNo,
                FirstName = student.FirstName,
                LastName = student.LastName,
                Role = student.Role,
                CreatedAt = student.CreatedAt,
                UpdatedAt = student.UpdatedAt,
                Level = student.Level,
                LeaderboardId = student.LeaderboardId
            };

            return new ObjectResult(new
            {
                value = dto,
                message = "Student details retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }


        public async Task<IActionResult> GetUserDetails()
        {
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

            IActionResult dto;

            if (role == UserRole.Admin.ToString())
            {
                dto = await GetAdminByUsername(username);
            }
            else if (role == UserRole.Teacher.ToString())
            {
                dto = await GetTeacherByUsername(username);
            }
            else
            {
                dto = await GetStudentByUsername(username);
            }

            if (dto is ObjectResult objectResult && objectResult.StatusCode == 404)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"User with username '{username}' not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            return new ObjectResult(new
            {
                value = ((ObjectResult)dto).Value,
                message = "User details retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }
    }
}
