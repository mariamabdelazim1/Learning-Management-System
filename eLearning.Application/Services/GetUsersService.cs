using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Responses;
using eLearning.Application.DTOs.Requests;
using eLearning.Domain.Entities;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Collections;
using eLearning.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;


namespace eLearning.Application.Services
{
    public class GetUsersService :IGetUsersService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthService _authService;
        public GetUsersService(IUnitOfWork unitOfWork , IHttpContextAccessor httpContextAccessor,IAuthService authService)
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
            });


            return new OkObjectResult(teacherDtos);
        }
        public async Task<IActionResult> GetTeacherByUsername(string username)
        {
            var userRepository = _unitOfWork.GetRepository<User>();

            var teacher = await userRepository.Query()
                .OfType<Teacher>()
                .FirstOrDefaultAsync(t => t.Username == username);

            if (teacher == null)
                return new NotFoundObjectResult($"Teacher with username '{username}' not found.");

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

            return new OkObjectResult(dto);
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
            });


            return new OkObjectResult(adminDtos);
        }
        public async Task<IActionResult> GetAdminByUsername(string username)
        {
            var userRepository = _unitOfWork.GetRepository<User>();

            var admin = await userRepository.Query()
                .OfType<Admin>()
                .FirstOrDefaultAsync(t => t.Username == username);

            if (admin == null)
                return new NotFoundObjectResult($"Admin with username '{username}' not found.");

            var dto = new GetTeacherResponse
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

            return new OkObjectResult(dto);
        }


        public async Task<IActionResult> GetStudents()
        {
            var userRepository = _unitOfWork.GetRepository<User>();
            var teachers = await userRepository.Query()
                .OfType<Student>()
                .ToListAsync();

            var teacherDtos = teachers.Select(t => new GetStudentResponse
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

            });


            return new OkObjectResult(teacherDtos);
        }
        public async Task<IActionResult> GetStudentByUsername(string username)
        {
            var userRepository = _unitOfWork.GetRepository<User>();

            var admin = await userRepository.Query()
                .OfType<Student>()
                .FirstOrDefaultAsync(t => t.Username == username);
            Console.WriteLine(admin);


            if (admin == null) {
                Console.WriteLine("hi from if");
                return new NotFoundObjectResult($"Student with username '{username}' not found.");
            }
            var dto = new GetStudentResponse
            {
                UserId = admin.UserId,
                Username = admin.Username,
                Email = admin.Email,
                PhoneNo = admin.PhoneNo,
                FirstName = admin.FirstName,
                LastName = admin.LastName,
                Role = admin.Role,
                CreatedAt = admin.CreatedAt,
                UpdatedAt = admin.UpdatedAt,
                Level = admin.Level,
                LeaderboardId = admin.LeaderboardId
            };
            Console.WriteLine("hi b4 return");
            return new OkObjectResult(dto);
        }
        public async Task<IActionResult> GetUserDetails()
        {
            
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);
            Console.WriteLine(username);
            var role = _authService.ExtractRoleFromToken(token);
            Console.WriteLine(role);

            IActionResult dto;
            Console.WriteLine("hi");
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
                Console.WriteLine("hi");
                dto = await GetStudentByUsername(username);
                Console.WriteLine(dto);
            }
            if (dto == null)
            {
                return new NotFoundObjectResult($"Admin with username '{username}' not found.");
            }

            return new OkObjectResult(dto);

            
        }

        
       


    }
}
