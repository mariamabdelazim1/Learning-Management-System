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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Application.Services
{
    public class CourseService : ICourseService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuthService _authService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IGetUsersService _getUsersService;
        public CourseService(IUnitOfWork unitOfWork,IAuthService authService,IHttpContextAccessor httpContextAccessor,IGetUsersService getUsersService)
        {
            _unitOfWork = unitOfWork;
            _authService = authService;
            _httpContextAccessor = httpContextAccessor;
            _getUsersService = getUsersService;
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
                return new BadRequestObjectResult("Only users with the 'Teacher' role can be assigned to a course.");

            // Check for duplicate course name
            var existingCourse = await courseRepository.GetAsync(u => u.CourseName == request.CourseName);
            if (existingCourse != null)
                return new ConflictObjectResult("Course name is already taken.");

            // Ensure UserId is not null before assigning
            if (!request.UserId.HasValue)
                return new BadRequestObjectResult("UserId cannot be null.");

            // Create course
            var course = new Course
            {
                CourseName = request.CourseName,
                RelatedDepartment = request.RelatedDepartment,
                UserId = request.UserId.Value // Ensure UserId is not null before assigning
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

        public async Task<IActionResult> UpdateCourse(UpdateCourseRequest request)
        {
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var userRepository = _unitOfWork.GetRepository<User>();  // User repository to check the UserId

            // Fetch the course by CourseId 
            var course = await courseRepository.Query()
                .FirstOrDefaultAsync(t => t.CourseId == request.CourseId);  

            if (course == null) return new NotFoundObjectResult("Course not found.");

            // Validate if UserId is provided and exists
            if (request.UserId.HasValue)  // Check if UserId is not null
            {
                var user = await userRepository.GetAsync(u => u.UserId == request.UserId.Value);  // Access the Value property

                if (user == null)
                    return new NotFoundObjectResult($"User with UserId {request.UserId.Value} not found.");

                // Ensure that the user is a teacher
                if (user.Role != UserRole.Teacher)
                    return new BadRequestObjectResult("User must have 'Teacher' role to be assigned to a course.");

                course.UserId = request.UserId.Value;  // Assign the non-nullable UserId value
            }

            // Update the course details
            if (!string.IsNullOrEmpty(request.CourseName))
                course.CourseName = request.CourseName;

            if (!string.IsNullOrEmpty(request.RelatedDepartment))
                course.RelatedDepartment = request.RelatedDepartment;

            // Save changes to the database
            await _unitOfWork.SaveAsync();
            return new OkObjectResult("Course details updated successfully!");
        }

        public async Task<IActionResult> DeleteCourse(DeleteCourseRequest request)
        {
            var courseRepository = _unitOfWork.GetRepository<Course>();

            var course = await courseRepository.GetAsync(u => u.CourseId == request.CourseId);

            if (course == null)
                return new UnauthorizedObjectResult("Course does not exist");

            await courseRepository.DeleteAsync(course); // actually deletes the user
            await _unitOfWork.SaveAsync(); // saves the change to the DB

            return new OkObjectResult($"Course with id  '{request.CourseId}' deleted successfully");

        }

        public async Task<IActionResult> getCoursesRegistered()
        {
            // Extract the authorization token from the request header
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Fetch the student by username from GetStudentByUsername method
            var studentResult = await _getUsersService.GetStudentByUsername(username);

            if (studentResult is NotFoundObjectResult notFound)
            {
                return new NotFoundObjectResult($"Student with username '{username}' not found.");
            }

            var studentDTO = (studentResult as OkObjectResult)?.Value as GetTeacherResponse;  // Extract student data from the response

            if (studentDTO == null)
            {
                return new BadRequestObjectResult("Error extracting student information.");
            }

            // Get the student ID from the returned DTO
            var studentId = studentDTO.UserId;

            // Retrieve the list of courses the student is enrolled in
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();  // Assuming EnrollmentPivot links students to courses

            var enrolledCourses = await enrollmentRepository.Query()
                .Where(e => e.UserId == studentId)  // Filter by studentId
                .Include(e => e.Course)  // Include the related Course details
                .ThenInclude(c => c.user)  // Ensure Course's teacher (user) is included
                .ToListAsync();

            if (enrolledCourses == null || !enrolledCourses.Any())
            {
                return new NotFoundObjectResult("No courses found for this student.");
            }

            // Map the courses to response DTOs
            var courseDtos = enrolledCourses.Select(e => new GetCourseResponse
            {
                CourseId = e.Course.CourseId,
                CourseName = e.Course.CourseName,
                RelatedDepartment = e.Course.RelatedDepartment,
                // Ensure user (teacher) is not null before accessing
                TeacherName = e.Course.user != null ? $"{e.Course.user.FirstName} {e.Course.user.LastName}" : "Teacher not assigned"
            }).ToList();

            return new OkObjectResult(courseDtos);
        }

        public async Task<IActionResult> GetCoursesTaught()
        {
            // Extract the authorization token from the request header
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            var teacherResult = await _getUsersService.GetTeacherByUsername(username);

            if (teacherResult is NotFoundObjectResult notFound)
            {
                return new NotFoundObjectResult($"Teacher with username '{username}' not found.");
            }

            var teacherDTO = (teacherResult as OkObjectResult)?.Value as GetTeacherResponse;  // Extract teacher data from the response

            if (teacherDTO == null)
            {
                return new BadRequestObjectResult("Error extracting teacher information.");
            }

            // Get the teacher ID from the returned DTO
            var teacherId = teacherDTO.UserId;

            // Retrieve the list of courses the teacher is teaching
            var courseRepository = _unitOfWork.GetRepository<Course>();

            var coursesTaught = await courseRepository.Query()
                .Where(c => c.UserId == teacherId)  // Filter by teacher's UserId (teacher is assigned to the course)
                .ToListAsync();

            if (coursesTaught == null || !coursesTaught.Any())
            {
                return new NotFoundObjectResult("No courses found for this teacher.");
            }

            // Map the courses to response DTOs
            var courseDtos = coursesTaught.Select(c => new GetCourseResponse
            {
                CourseId = c.CourseId,
                CourseName = c.CourseName,
                RelatedDepartment = c.RelatedDepartment,
                TeacherName = $"{c.user.FirstName} {c.user.LastName}"  // Assuming Course has a reference to the teacher (user)
            }).ToList();

            return new OkObjectResult(courseDtos);
        }







    }
}
