using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using eLearning.Application.DTOs.Responses;
using eLearning.Domain.Entities;
using eLearning.Domain.Enums;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

        public async Task<IActionResult> GetCourses()
        {
            var courseRepository = _unitOfWork.GetRepository<Course>();

            //  load the related user (teacher) information for each course
            var courses = await courseRepository.Query()
                .Include(c => c.user)  // Include the user (teacher) data in the query
                .ToListAsync();

            // Map courses to response DTOs
            var courseDtos = courses.Select(t => new GetCourseResponse
            {
                CourseId = t.CourseId,  // Assuming you want the CourseId, not UserId
                CourseName = t.CourseName,
                RelatedDepartment = t.RelatedDepartment,
                TeacherName = $"{t.user.FirstName} {t.user.LastName}"  // Combine FirstName and LastName
            }).ToList();

            return new OkObjectResult(courseDtos);
        }

        public async Task<IActionResult> GetCourseByName(string courseName)
        {
            var userRepository = _unitOfWork.GetRepository<Course>();

            var course = await userRepository.Query().Include(c => c.user)

                .FirstOrDefaultAsync(t => t.CourseName == courseName);

            if (course == null)
                return new NotFoundObjectResult($"Course with course name '{courseName}' not found.");

            var dto = new GetCourseResponse
            {
                CourseId = course.CourseId,
                CourseName = course.CourseName,
                RelatedDepartment = course.RelatedDepartment,
                TeacherName = $"{course.user.FirstName} {course.user.LastName}"
            };

            return new OkObjectResult(dto);
        }

    }
}
