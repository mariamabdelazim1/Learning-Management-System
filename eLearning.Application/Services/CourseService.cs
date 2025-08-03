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

        public CourseService(IUnitOfWork unitOfWork, IAuthService authService, IHttpContextAccessor httpContextAccessor, IGetUsersService getUsersService)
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
                return new ObjectResult(new
                {
                    value = new { },
                    message = "User with the given ID does not exist.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            // Optional: Check if user is a teacher
            if (user.Role != UserRole.Teacher)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Only users with the 'Teacher' role can be assigned to a course.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };

            // Check for duplicate course name
            var existingCourse = await courseRepository.GetAsync(u => u.CourseName == request.CourseName);
            if (existingCourse != null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Course name is already taken.",
                    declaredType = (object)null,
                    statusCode = 409
                })
                { StatusCode = 409 };

            // Ensure UserId is not null before assigning
            if (!request.UserId.HasValue)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "UserId cannot be null.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };

            // Create course
            var course = new Course
            {
                CourseName = request.CourseName,
                RelatedDepartment = request.RelatedDepartment,
                UserId = request.UserId.Value // Ensure UserId is not null before assigning
            };

            await courseRepository.AddAsync(course);
            await _unitOfWork.SaveAsync();

            return new ObjectResult(new
            {
                value = new { },
                message = "Course registered successfully!",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetCourses()
        {
            var courseRepository = _unitOfWork.GetRepository<Course>();

            // Load the related user (teacher) information for each course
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

            return new ObjectResult(new
            {
                value = courseDtos,
                message = "Courses retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetCourseByName(string courseName)
        {
            var userRepository = _unitOfWork.GetRepository<Course>();

            var course = await userRepository.Query()
                .Include(c => c.user)
                .FirstOrDefaultAsync(t => t.CourseName == courseName);

            if (course == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Course with course name '{courseName}' not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            var dto = new GetCourseResponse
            {
                CourseId = course.CourseId,
                CourseName = course.CourseName,
                RelatedDepartment = course.RelatedDepartment,
                TeacherName = $"{course.user.FirstName} {course.user.LastName}"
            };

            return new ObjectResult(new
            {
                value = dto,
                message = "Course details retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> UpdateCourse(UpdateCourseRequest request)
        {
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var userRepository = _unitOfWork.GetRepository<User>();  // User repository to check the UserId

            // Fetch the course by CourseId 
            var course = await courseRepository.Query()
                .FirstOrDefaultAsync(t => t.CourseId == request.CourseId);

            if (course == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Course not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            // Validate if UserId is provided and exists
            if (request.UserId.HasValue)  // Check if UserId is not null
            {
                var user = await userRepository.GetAsync(u => u.UserId == request.UserId.Value);  // Access the Value property

                if (user == null)
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"User with UserId {request.UserId.Value} not found.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };

                // Ensure that the user is a teacher
                if (user.Role != UserRole.Teacher)
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "User must have 'Teacher' role to be assigned to a course.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };

                course.UserId = request.UserId.Value;  // Assign the non-nullable UserId value
            }

            // Update the course details
            if (!string.IsNullOrEmpty(request.CourseName))
                course.CourseName = request.CourseName;

            if (!string.IsNullOrEmpty(request.RelatedDepartment))
                course.RelatedDepartment = request.RelatedDepartment;

            // Save changes to the database
            await _unitOfWork.SaveAsync();

            return new ObjectResult(new
            {
                value = new { },
                message = "Course details updated successfully!",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> DeleteCourse(DeleteCourseRequest request)
        {
            var courseRepository = _unitOfWork.GetRepository<Course>();

            var course = await courseRepository.GetAsync(u => u.CourseId == request.CourseId);

            if (course == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Course does not exist",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            await courseRepository.DeleteAsync(course);
            await _unitOfWork.SaveAsync();

            return new ObjectResult(new
            {
                value = new { },
                message = $"Course with id '{request.CourseId}' deleted successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> getCoursesRegistered()
        {
            // Extract the authorization token
            var token = _authService.ExtractToken();
            if (string.IsNullOrEmpty(token))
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
            if (string.IsNullOrEmpty(username))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Unable to extract username from token.",
                    declaredType = (object)null,
                    statusCode = 401
                })
                { StatusCode = 401 };
            }

            // Fetch the student by username
            var studentResult = await _getUsersService.GetStudentByUsername(username);

            // Handle NotFoundObjectResult (404)
            if (studentResult is NotFoundObjectResult notFoundResult)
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

            // Handle ObjectResult (200)
            if (studentResult is ObjectResult result && result.StatusCode == 200)
            {
                // Extract the nested response
                var dynamicValue = result.Value as dynamic;
                var studentDTO = dynamicValue?.value as GetStudentResponse;

                if (studentDTO == null)
                {
                    var resultType = result.Value?.GetType()?.FullName ?? "null";
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error extracting student information. Expected GetStudentResponse in 'value' property, but got {resultType}.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                // Get the student ID from the returned DTO
                var studentId = studentDTO.UserId;

                // Retrieve the list of courses the student is enrolled in
                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
                var enrolledCourses = await enrollmentRepository.Query()
                    .Where(e => e.UserId == studentId)
                    .Include(e => e.Course)
                    .ThenInclude(c => c.user)
                    .ToListAsync();

                // If no enrolled courses are found, return a 404 response
                if (enrolledCourses == null || !enrolledCourses.Any())
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "No courses found for this student.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                // Map the courses to response DTOs
                var courseDtos = enrolledCourses.Select(e => new GetCourseResponse
                {
                    CourseId = e.Course.CourseId,
                    CourseName = e.Course.CourseName,
                    RelatedDepartment = e.Course.RelatedDepartment,
                    TeacherName = e.Course.user != null ? $"{e.Course.user.FirstName} {e.Course.user.LastName}" : "Teacher not assigned"
                }).ToList();

                // Return the course details
                return new ObjectResult(new
                {
                    value = courseDtos,
                    message = "Courses registered retrieved successfully.",
                    declaredType = (object)null,
                    statusCode = 200
                })
                { StatusCode = 200 };
            }

            // Handle other ObjectResult cases
            return new ObjectResult(new
            {
                value = new { },
                message = $"Unexpected ObjectResult from GetStudentByUsername. StatusCode: {((ObjectResult)studentResult)?.StatusCode ?? 500}, Value: {((ObjectResult)studentResult)?.Value?.ToString() ?? "null"}.",
                declaredType = (object)null,
                statusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500
            })
            { StatusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500 };
        }






        public async Task<IActionResult> GetCoursesTaught()
        {
            // Extract the authorization token
            var token = _authService.ExtractToken();
            if (string.IsNullOrEmpty(token))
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
            if (string.IsNullOrEmpty(username))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Unable to extract username from token.",
                    declaredType = (object)null,
                    statusCode = 401
                })
                { StatusCode = 401 };
            }

            // Fetch the teacher by username
            var teacherResult = await _getUsersService.GetTeacherByUsername(username);

            // Handle NotFoundObjectResult (404)
            if (teacherResult is NotFoundObjectResult)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Teacher with username '{username}' not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Handle ObjectResult (200)
            if (teacherResult is ObjectResult result && result.StatusCode == 200)
            {
                // Extract the nested response
                var dynamicValue = result.Value as dynamic;
                var teacherDTO = dynamicValue?.value as GetTeacherResponse;

                if (teacherDTO == null)
                {
                    var resultType = result.Value?.GetType()?.FullName ?? "null";
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error extracting teacher information. Expected GetTeacherResponse in 'value' property, but got {resultType}.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                // Get the teacher ID from the returned DTO
                var teacherId = teacherDTO.UserId;

                // Retrieve the list of courses the teacher is teaching
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var coursesTaught = await courseRepository.Query()
                    .Where(c => c.UserId == teacherId)
                    .Include(c => c.user)
                    .ToListAsync();

                // If no courses are found, return a 404 response
                if (coursesTaught == null || !coursesTaught.Any())
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "No courses found for this teacher.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                // Map the courses to response DTOs
                var courseDtos = coursesTaught.Select(c => new GetCourseResponse
                {
                    CourseId = c.CourseId,
                    CourseName = c.CourseName,
                    RelatedDepartment = c.RelatedDepartment,
                    TeacherName = c.user != null ? $"{c.user.FirstName} {c.user.LastName}" : "Teacher not assigned"
                }).ToList();

                // Return the course details
                return new ObjectResult(new
                {
                    value = courseDtos,
                    message = "Courses taught retrieved successfully.",
                    declaredType = (object)null,
                    statusCode = 200
                })
                { StatusCode = 200 };
            }

            // Handle other ObjectResult cases
            return new ObjectResult(new
            {
                value = new { },
                message = $"Unexpected ObjectResult from GetTeacherByUsername. StatusCode: {((ObjectResult)teacherResult)?.StatusCode ?? 500}, Value: {((ObjectResult)teacherResult)?.Value?.ToString() ?? "null"}.",
                declaredType = (object)null,
                statusCode = ((ObjectResult)teacherResult)?.StatusCode ?? 500
            })
            { StatusCode = ((ObjectResult)teacherResult)?.StatusCode ?? 500 };
        }
    }
}
