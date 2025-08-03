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
using eLearning.Domain.Interfaces.UtilityInterfaces.FileHandlerInterfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Application.Services
{
    public class WeekService : IWeekService

    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileHandler _fileHandler;
        private readonly IAuthService _authService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IGetUsersService _getUsersService;
        public WeekService(IUnitOfWork unitOfWork,IFileHandler fileHandler, IAuthService authService, IHttpContextAccessor httpContextAccessor, IGetUsersService getUsersService)
        {
            _unitOfWork = unitOfWork;
            _fileHandler = fileHandler;
            _authService = authService;
            _httpContextAccessor = httpContextAccessor;
            _getUsersService = getUsersService;
        }

        public async Task<IActionResult> AddWeek(AddWeekRequest request)
        {
            var weekRepository = _unitOfWork.GetRepository<Week>();
            var userRepository = _unitOfWork.GetRepository<User>();  // Repository to check if teacher exists
            var courseRepository = _unitOfWork.GetRepository<Course>();  // Repository to check if course exists

            // Check if the week exists for this course
            var week = await weekRepository.GetAsync(u => u.WeekNumber == request.WeekNumber && u.CourseId == request.CourseId);
            if (week != null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Week already registered for this course",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            // Check if the user exists and is a Teacher
            var user = await userRepository.GetAsync(u => u.UserId == request.UserId);
            if (user == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Teacher does not exist.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            // Ensure the user is a teacher
            if (user.Role != UserRole.Teacher)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Only Teachers can be registered in a week.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };

            // Check if the course exists
            var course = await courseRepository.GetAsync(c => c.CourseId == request.CourseId);
            if (course == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Course does not exist.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            // Check if the teacher is already registered in the course
            var existingEnrollment = await weekRepository.GetAsync(e => e.UserId == request.UserId && e.CourseId == request.CourseId && e.WeekNumber == request.WeekNumber);
            if (existingEnrollment != null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Teacher is already registered in this course.",
                    declaredType = (object)null,
                    statusCode = 409
                })
                { StatusCode = 409 };

            // Create the week record
            Week weekRecord = new Week
            {
                UserId = request.UserId,
                CourseId = request.CourseId,
                WeekNumber = request.WeekNumber,
            };

            // Add the week record and save to the database
            await weekRepository.AddAsync(weekRecord);
            await _unitOfWork.SaveAsync();

            return new ObjectResult(new
            {
                value = new { },
                message = "Week is registered successfully!",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }


        public async Task<IActionResult> UploadLecture(FileRequest file)
        {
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

            // Retrieve the teacher by username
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
                var dynamicValue = result.Value as dynamic;
                var teacher = dynamicValue?.value as GetTeacherResponse;

                if (teacher == null)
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

                // Get the Course Name and Week Number from the request
                string courseName = file.CourseName;
                int weekNumber = file.WeekNumber;

                // Validate that weekNumber is between 1 and 16 (inclusive)
                if (weekNumber < 1 || weekNumber > 16)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Week number must be between 1 and 16.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                // Check if the course exists
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseName == courseName);

                if (course == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Course not found.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                // Check if the teacher is assigned to the course
                if (course.UserId != teacher.UserId)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Teacher is not assigned to this course.",
                        declaredType = (object)null,
                        statusCode = 403
                    })
                    { StatusCode = 403 };
                }

                if (file == null || file.File.Length == 0)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "No file uploaded.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                if (string.IsNullOrEmpty(file.FileName))
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "File name is required.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                try
                {
                    // Sanitize the course name for use in directory structure
                    string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");

                    // Define the directory where files will be uploaded
                    string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Lectures");

                    // Ensure the directory exists
                    Directory.CreateDirectory(uploadDir);

                    // Delete existing files in the directory
                    var existingFiles = Directory.GetFiles(uploadDir);
                    if (existingFiles.Length > 0)
                    {
                        foreach (var filePath in existingFiles)
                        {
                            System.IO.File.Delete(filePath);
                        }
                    }

                    // Define the full path for the new file
                    string newFilePath = Path.Combine(uploadDir, file.FileName);

                    // Call FileHandler to upload the new file
                    await _fileHandler.UploadAsync(file.File, uploadDir);

                    // Return the file path after successful upload
                    return new ObjectResult(new
                    {
                        value = new { filePath = newFilePath },
                        message = "File uploaded successfully.",
                        declaredType = (object)null,
                        statusCode = 200
                    })
                    { StatusCode = 200 };
                }
                catch (Exception ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error while uploading the file: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }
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

        public async Task<IActionResult> UploadAssignment(FileRequest file)
        {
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

            // Retrieve the teacher by username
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
                var dynamicValue = result.Value as dynamic;
                var teacher = dynamicValue?.value as GetTeacherResponse;

                if (teacher == null)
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

                // Get the Course Name and Week Number from the request
                string courseName = file.CourseName;
                int weekNumber = file.WeekNumber;

                // Validate that weekNumber is between 1 and 16 (inclusive)
                if (weekNumber < 1 || weekNumber > 16)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Week number must be between 1 and 16.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                // Check if the course exists
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseName == courseName);

                if (course == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Course not found.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                // Check if the teacher is assigned to the course
                if (course.UserId != teacher.UserId)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Teacher is not assigned to this course.",
                        declaredType = (object)null,
                        statusCode = 403
                    })
                    { StatusCode = 403 };
                }

                if (file == null || file.File.Length == 0)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "No file uploaded.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                if (string.IsNullOrEmpty(file.FileName))
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "File name is required.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                try
                {
                    // Sanitize the course name for use in directory structure
                    string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");

                    // Define the directory where files will be uploaded
                    string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Assignment");

                    // Ensure the directory exists
                    Directory.CreateDirectory(uploadDir);

                    // Delete existing files in the directory
                    var existingFiles = Directory.GetFiles(uploadDir);
                    if (existingFiles.Length > 0)
                    {
                        foreach (var filePath in existingFiles)
                        {
                            System.IO.File.Delete(filePath);
                        }
                    }

                    // Define the full path for the new file
                    string newFilePath = Path.Combine(uploadDir, file.FileName);

                    // Call FileHandler to upload the new file
                    await _fileHandler.UploadAsync(file.File, uploadDir);

                    // Return the file path after successful upload
                    return new ObjectResult(new
                    {
                        value = new { filePath = newFilePath },
                        message = "File uploaded successfully.",
                        declaredType = (object)null,
                        statusCode = 200
                    })
                    { StatusCode = 200 };
                }
                catch (Exception ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error while uploading the file: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }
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

        public async Task<IActionResult> UploadQuiz(FileRequest file)
        {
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

            // Retrieve the teacher by username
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
                var dynamicValue = result.Value as dynamic;
                var teacher = dynamicValue?.value as GetTeacherResponse;

                if (teacher == null)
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

                // Get the Course Name and Week Number from the request
                string courseName = file.CourseName;
                int weekNumber = file.WeekNumber;

                // Validate that weekNumber is between 1 and 16 (inclusive)
                if (weekNumber < 1 || weekNumber > 16)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Week number must be between 1 and 16.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                // Check if the course exists
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseName == courseName);

                if (course == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Course not found.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                // Check if the teacher is assigned to the course
                if (course.UserId != teacher.UserId)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Teacher is not assigned to this course.",
                        declaredType = (object)null,
                        statusCode = 403
                    })
                    { StatusCode = 403 };
                }

                if (file == null || file.File.Length == 0)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "No file uploaded.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                if (string.IsNullOrEmpty(file.FileName))
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "File name is required.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                try
                {
                    // Sanitize the course name for use in directory structure
                    string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");

                    // Define the directory where files will be uploaded
                    string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Quiz");

                    // Ensure the directory exists
                    Directory.CreateDirectory(uploadDir);

                    // Delete existing files in the directory
                    var existingFiles = Directory.GetFiles(uploadDir);
                    if (existingFiles.Length > 0)
                    {
                        foreach (var filePath in existingFiles)
                        {
                            System.IO.File.Delete(filePath);
                        }
                    }

                    // Define the full path for the new file
                    string newFilePath = Path.Combine(uploadDir, file.FileName);

                    // Call FileHandler to upload the new file
                    await _fileHandler.UploadAsync(file.File, uploadDir);

                    // Return the file path after successful upload
                    return new ObjectResult(new
                    {
                        value = new { filePath = newFilePath },
                        message = "File uploaded successfully.",
                        declaredType = (object)null,
                        statusCode = 200
                    })
                    { StatusCode = 200 };
                }
                catch (Exception ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error while uploading the file: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }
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

        public async Task<IActionResult> GetLecture(string courseName, int weekNumber)
        {
            // Check if the weekNumber is valid
            if (weekNumber < 1 || weekNumber > 16)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Week number must be between 1 and 16.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }

            // Check if the course exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == courseName);
            if (course == null)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Course '{courseName}' not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Retrieve the specific lecture for the given course and week number
            string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string lectureDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Lectures");

            // Check if the directory exists
            if (!Directory.Exists(lectureDir))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No directory found for {courseName} - Week {weekNumber}. Lecture directory does not exist.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Check if any lecture file exists for the given week
            var lectureFiles = Directory.GetFiles(lectureDir);
            if (lectureFiles.Length == 0)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No lecture available for {courseName} - Week {weekNumber}.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Get the first lecture file
            string lectureFilePath = lectureFiles.First();

            // Ensure the file exists
            if (!System.IO.File.Exists(lectureFilePath))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Lecture file not found for {courseName} - Week {weekNumber}.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Return the file path
            return new ObjectResult(new
            {
                value = new { filePath = lectureFilePath },
                message = "Lecture file retrieved successfully.",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetAsmnt(string courseName, int weekNumber)
        {
            // Check if the weekNumber is valid
            if (weekNumber < 1 || weekNumber > 16)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Week number must be between 1 and 16.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }

            // Check if the course exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == courseName);
            if (course == null)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Course '{courseName}' not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Retrieve the specific assignment for the given course and week number
            string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string asmntDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Assignment");

            // Check if the directory exists
            if (!Directory.Exists(asmntDir))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No directory found for {courseName} - Week {weekNumber}. Assignment directory does not exist.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Check if any assignment file exists for the given week
            var asmntFiles = Directory.GetFiles(asmntDir);
            if (asmntFiles.Length == 0)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No assignment available for {courseName} - Week {weekNumber}.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Get the first assignment file
            string asmntFilePath = asmntFiles.First();

            // Ensure the file exists
            if (!System.IO.File.Exists(asmntFilePath))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Assignment file not found for {courseName} - Week {weekNumber}.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Return the file path
            return new ObjectResult(new
            {
                value = new { filePath = asmntFilePath },
                message = "Assignment file retrieved successfully.",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetQuiz(string courseName, int weekNumber)
        {
            // Check if the weekNumber is valid
            if (weekNumber < 1 || weekNumber > 16)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Week number must be between 1 and 16.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }

            // Check if the course exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == courseName);
            if (course == null)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Course '{courseName}' not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Retrieve the specific quiz for the given course and week number
            string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string quizDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Quiz");

            // Check if the directory exists
            if (!Directory.Exists(quizDir))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No directory found for {courseName} - Week {weekNumber}. Quiz directory does not exist.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Check if any quiz file exists for the given week
            var quizFiles = Directory.GetFiles(quizDir);
            if (quizFiles.Length == 0)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No quiz available for {courseName} - Week {weekNumber}.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Get the first quiz file
            string quizFilePath = quizFiles.First();

            // Ensure the file exists
            if (!System.IO.File.Exists(quizFilePath))
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Quiz file not found for {courseName} - Week {weekNumber}.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Return the file path
            return new ObjectResult(new
            {
                value = new { filePath = quizFilePath },
                message = "Quiz file retrieved successfully.",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> DeleteLecture(DeleteLectureRequest request)
        {
            // Check if the weekNumber is valid
            if (request.WeekNumber < 1 || request.WeekNumber > 16)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Week number must be between 1 and 16.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }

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

            // Retrieve the teacher by username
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
                var dynamicValue = result.Value as dynamic;
                var teacher = dynamicValue?.value as GetTeacherResponse;

                if (teacher == null)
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

                // Check if the course exists
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseName == request.CourseName);
                if (course == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Course '{request.CourseName}' not found.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                // Check if the teacher is assigned to the course
                if (course.UserId != teacher.UserId)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Teacher is not assigned to this course.",
                        declaredType = (object)null,
                        statusCode = 403
                    })
                    { StatusCode = 403 };
                }

                try
                {
                    // Define the directory for lecture files
                    string sanitizedCourseName = request.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                    string lectureDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{request.WeekNumber}", "Lectures");

                    // Check if the directory exists
                    if (!Directory.Exists(lectureDir))
                    {
                        return new ObjectResult(new
                        {
                            value = new { },
                            message = $"No lecture directory found for {request.CourseName} - Week {request.WeekNumber}.",
                            declaredType = (object)null,
                            statusCode = 404
                        })
                        { StatusCode = 404 };
                    }

                    // Check if there are any files in the directory
                    var existingFiles = Directory.GetFiles(lectureDir);
                    if (existingFiles.Length == 0)
                    {
                        return new ObjectResult(new
                        {
                            value = new { },
                            message = $"No lecture files found for {request.CourseName} - Week {request.WeekNumber}.",
                            declaredType = (object)null,
                            statusCode = 404
                        })
                        { StatusCode = 404 };
                    }

                    // Delete all files in the directory with retry logic
                    int retries = 3;
                    foreach (var filePath in existingFiles)
                    {
                        bool fileDeleted = false;
                        for (int i = 0; i < retries && !fileDeleted; i++)
                        {
                            try
                            {
                                System.IO.File.Delete(filePath);
                                fileDeleted = true;
                            }
                            catch (IOException ex)
                            {
                                if (i < retries - 1) await Task.Delay(100); // Wait before retrying
                            }
                        }

                        if (!fileDeleted)
                        {
                            // Continue deleting other files
                        }
                    }

                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Lecture files deleted successfully.",
                        declaredType = (object)null,
                        statusCode = 200
                    })
                    { StatusCode = 200 };
                }
                catch (IOException ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error deleting lecture files: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }
                catch (Exception ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Unexpected error while deleting lecture files: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }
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

        public async Task<IActionResult> DeleteAsmnt(DeleteLectureRequest request)
        {
            // Check if the weekNumber is valid
            if (request.WeekNumber < 1 || request.WeekNumber > 16)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Week number must be between 1 and 16.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }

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

            // Retrieve the teacher by username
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
                var dynamicValue = result.Value as dynamic;
                var teacher = dynamicValue?.value as GetTeacherResponse;

                if (teacher == null)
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

                // Check if the course exists
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseName == request.CourseName);
                if (course == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Course '{request.CourseName}' not found.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                // Check if the teacher is assigned to the course
                if (course.UserId != teacher.UserId)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Teacher is not assigned to this course.",
                        declaredType = (object)null,
                        statusCode = 403
                    })
                    { StatusCode = 403 };
                }

                try
                {
                    // Define the directory for assignment files
                    string sanitizedCourseName = request.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                    string asmntDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{request.WeekNumber}", "Assignment");

                    // Check if the directory exists
                    if (!Directory.Exists(asmntDir))
                    {
                        return new ObjectResult(new
                        {
                            value = new { },
                            message = $"No assignment directory found for {request.CourseName} - Week {request.WeekNumber}.",
                            declaredType = (object)null,
                            statusCode = 404
                        })
                        { StatusCode = 404 };
                    }

                    // Check if there are any files in the directory
                    var existingFiles = Directory.GetFiles(asmntDir);
                    if (existingFiles.Length == 0)
                    {
                        return new ObjectResult(new
                        {
                            value = new { },
                            message = $"No assignment files found for {request.CourseName} - Week {request.WeekNumber}.",
                            declaredType = (object)null,
                            statusCode = 404
                        })
                        { StatusCode = 404 };
                    }

                    // Delete all files in the directory with retry logic
                    int retries = 3;
                    foreach (var filePath in existingFiles)
                    {
                        bool fileDeleted = false;
                        for (int i = 0; i < retries && !fileDeleted; i++)
                        {
                            try
                            {
                                System.IO.File.Delete(filePath);
                                fileDeleted = true;
                            }
                            catch (IOException ex)
                            {
                                if (i < retries - 1) await Task.Delay(100); // Wait before retrying
                            }
                        }

                        if (!fileDeleted)
                        {
                            // Continue deleting other files
                        }
                    }

                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Assignment files deleted successfully.",
                        declaredType = (object)null,
                        statusCode = 200
                    })
                    { StatusCode = 200 };
                }
                catch (IOException ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error deleting assignment files: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }
                catch (Exception ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Unexpected error while deleting assignment files: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }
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

        public async Task<IActionResult> DeleteQuiz(DeleteLectureRequest request)
        {
            // Check if the weekNumber is valid
            if (request.WeekNumber < 1 || request.WeekNumber > 16)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Week number must be between 1 and 16.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }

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

            // Retrieve the teacher by username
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
                var dynamicValue = result.Value as dynamic;
                var teacher = dynamicValue?.value as GetTeacherResponse;

                if (teacher == null)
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

                // Check if the course exists
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseName == request.CourseName);
                if (course == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Course '{request.CourseName}' not found.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                // Check if the teacher is assigned to the course
                if (course.UserId != teacher.UserId)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Teacher is not assigned to this course.",
                        declaredType = (object)null,
                        statusCode = 403
                    })
                    { StatusCode = 403 };
                }

                try
                {
                    // Define the directory for quiz files
                    string sanitizedCourseName = request.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                    string quizDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{request.WeekNumber}", "Quiz");

                    // Check if the directory exists
                    if (!Directory.Exists(quizDir))
                    {
                        return new ObjectResult(new
                        {
                            value = new { },
                            message = $"No quiz directory found for {request.CourseName} - Week {request.WeekNumber}.",
                            declaredType = (object)null,
                            statusCode = 404
                        })
                        { StatusCode = 404 };
                    }

                    // Check if there are any files in the directory
                    var existingFiles = Directory.GetFiles(quizDir);
                    if (existingFiles.Length == 0)
                    {
                        return new ObjectResult(new
                        {
                            value = new { },
                            message = $"No quiz files found for {request.CourseName} - Week {request.WeekNumber}.",
                            declaredType = (object)null,
                            statusCode = 404
                        })
                        { StatusCode = 404 };
                    }

                    // Delete all files in the directory with retry logic
                    int retries = 3;
                    foreach (var filePath in existingFiles)
                    {
                        bool fileDeleted = false;
                        for (int i = 0; i < retries && !fileDeleted; i++)
                        {
                            try
                            {
                                System.IO.File.Delete(filePath);
                                fileDeleted = true;
                            }
                            catch (IOException ex)
                            {
                                if (i < retries - 1) await Task.Delay(100); // Wait before retrying
                            }
                        }

                        if (!fileDeleted)
                        {
                            // Continue deleting other files
                        }
                    }

                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Quiz files deleted successfully.",
                        declaredType = (object)null,
                        statusCode = 200
                    })
                    { StatusCode = 200 };
                }
                catch (IOException ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error deleting quiz files: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }
                catch (Exception ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Unexpected error while deleting quiz files: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }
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

        public async Task<IActionResult> GetAllSubmittedAssignments(int courseId, int weekNumber)
        {
            // Check if the weekNumber is valid
            if (weekNumber < 1 || weekNumber > 16)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Week number must be between 1 and 16.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }

            // Get the course to check if it exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseId == courseId);

            if (course == null)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Course with ID {courseId} not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Get all students enrolled in the course using GetAllAsync
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
            var enrollments = await enrollmentRepository.GetAllAsync(e => e.CourseId == course.CourseId);

            if (enrollments == null || !enrollments.Any())
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No students are enrolled in course '{course.CourseName}' (ID: {courseId}).",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            List<string> studentAssignments = new List<string>();

            // Iterate through each enrollment and find the student's assignment
            foreach (var enrollment in enrollments)
            {
                var studentRepository = _unitOfWork.GetRepository<Student>();
                var student = await studentRepository.GetAsync(s => s.UserId == enrollment.UserId);

                if (student != null)
                {
                    // Sanitize the course name for use in the directory path
                    string sanitizedCourseName = course.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                    string submitAssignmentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Submit Assignment", $"{student.UserId}");

                    // Check if the directory exists
                    if (Directory.Exists(submitAssignmentDir))
                    {
                        // List all files in the directory
                        var files = Directory.GetFiles(submitAssignmentDir);

                        // If files are found, add them to the list
                        if (files.Length > 0)
                        {
                            foreach (var file in files)
                            {
                                if (System.IO.File.Exists(file))
                                {
                                    studentAssignments.Add(file); // Add the file path to the list
                                }
                            }
                        }
                    }
                }
            }

            // If no assignments were found for any student, return a message
            if (studentAssignments.Count == 0)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No submitted assignment files found for course '{course.CourseName}' (ID: {courseId}) in Week {weekNumber}.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Return all found assignment file paths
            return new ObjectResult(new
            {
                value = new { assignmentFiles = studentAssignments },
                message = $"Retrieved {studentAssignments.Count} submitted assignment file(s) for course '{course.CourseName}' (ID: {courseId}) in Week {weekNumber}.",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetAllSubmittedQuiz(int courseId, int weekNumber)
        {
            // Check if the weekNumber is valid
            if (weekNumber < 1 || weekNumber > 16)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Week number must be between 1 and 16.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }

            // Get the course to check if it exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseId == courseId);

            if (course == null)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Course with ID {courseId} not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Get all students enrolled in the course using GetAllAsync
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
            var enrollments = await enrollmentRepository.GetAllAsync(e => e.CourseId == course.CourseId);

            if (enrollments == null || !enrollments.Any())
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No students are enrolled in course '{course.CourseName}' (ID: {courseId}).",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            List<string> studentQuizzes = new List<string>();

            // Iterate through each enrollment and find the student's quiz
            foreach (var enrollment in enrollments)
            {
                var studentRepository = _unitOfWork.GetRepository<Student>();
                var student = await studentRepository.GetAsync(s => s.UserId == enrollment.UserId);

                if (student != null)
                {
                    // Sanitize the course name for use in the directory path
                    string sanitizedCourseName = course.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                    string submitQuizDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Submit Quiz", $"{student.UserId}");

                    // Check if the directory exists
                    if (Directory.Exists(submitQuizDir))
                    {
                        // List all files in the directory
                        var files = Directory.GetFiles(submitQuizDir);

                        // If files are found, add them to the list
                        if (files.Length > 0)
                        {
                            foreach (var file in files)
                            {
                                if (System.IO.File.Exists(file))
                                {
                                    studentQuizzes.Add(file); // Add the file path to the list
                                }
                            }
                        }
                    }
                }
            }

            // If no quizzes were found for any student, return a message
            if (studentQuizzes.Count == 0)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"No submitted quiz files found for course '{course.CourseName}' (ID: {courseId}) in Week {weekNumber}.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Return all found quiz file paths
            return new ObjectResult(new
            {
                value = new { quizFiles = studentQuizzes },
                message = $"Retrieved {studentQuizzes.Count} submitted quiz file(s) for course '{course.CourseName}' (ID: {courseId}) in Week {weekNumber}.",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }









    }
}
