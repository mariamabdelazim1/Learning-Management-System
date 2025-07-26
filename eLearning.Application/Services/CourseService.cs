using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using eLearning.Domain.Entities;
using eLearning.Domain.Enums;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Mvc;

namespace eLearning.Application.Services
{
    public class CourseService : ICourseService
    {
        private readonly IUnitOfWork _unitOfWork;
        public CourseService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public async Task<IActionResult> CreateCourse(CreateCourseRequest request)
        {
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var userRepository = _unitOfWork.GetRepository<User>();

            // Check if user exists
            var user = await userRepository.GetAsync(u => u.UserId == request.UserId);
            if (user == null)
                return new NotFoundObjectResult("User with the given ID does not exist.");

            // Optional: Check if user is a teacher
            if (user.Role != UserRole.Teacher)
                return new BadRequestObjectResult("Only users with the 'Teacher' role can be assigned to a  course.");

            // Check for duplicate course name
            var existingCourse = await courseRepository.GetAsync(u => u.CourseName == request.CourseName);
            if (existingCourse != null)
                return new ConflictObjectResult("Course name is already taken.");

            // Create course
            var course = new Course
            {
                CourseName = request.CourseName,
                RelatedDepartment = request.RelatedDepartment,
                UserId = request.UserId
            };

            await courseRepository.AddAsync(course);
            await _unitOfWork.SaveAsync();

            return new OkObjectResult("Course registered successfully!");
        }

    }
}
