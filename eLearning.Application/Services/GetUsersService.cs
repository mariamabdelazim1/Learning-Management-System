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


namespace eLearning.Application.Services
{
    public class GetUsersService :IGetUsersService
    {
        private readonly IUnitOfWork _unitOfWork;
        public GetUsersService(IUnitOfWork unitOfWork )
        {
            _unitOfWork = unitOfWork;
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


    }
}
