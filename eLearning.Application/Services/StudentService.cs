using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using eLearning.Application.DTOs.Responses;
using eLearning.Domain.Entities;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using eLearning.Domain.Interfaces.UtilityInterfaces.FileHandlerInterfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.Services
{
    public class StudentService:IStudentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileHandler _fileHandler;
        private readonly IAuthService _authService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IGetUsersService _getUsersService;

        public StudentService(IUnitOfWork unitOfWork, IFileHandler fileHandler, IAuthService authService, IHttpContextAccessor httpContextAccessor, IGetUsersService getUsersService)
        {
            _unitOfWork = unitOfWork;
            _fileHandler = fileHandler;
            _authService = authService;
            _httpContextAccessor = httpContextAccessor;
            _getUsersService = getUsersService;
        }

        public async Task<IActionResult> SubmitAssignment(FileRequest file)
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

            var studentResult = await _getUsersService.GetStudentByUsername(username);

            // Handle NotFoundObjectResult (404)
            if (studentResult is NotFoundObjectResult)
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
                var student = dynamicValue?.value as GetStudentResponse;

                if (student == null)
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

                string courseName = file.CourseName;
                int weekNumber = file.WeekNumber;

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

                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
                var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

                if (enrollment == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Student is not enrolled in this course.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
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

                string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                string weekDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}");
                string submitAssignmentDir = Path.Combine(weekDir, "Submit Assignment", $"{student.UserId}");

                try
                {
                    Directory.CreateDirectory(submitAssignmentDir);
                }
                catch (IOException ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error creating directories: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                string newFilePath = Path.Combine(submitAssignmentDir, file.FileName);

                try
                {
                    await _fileHandler.UploadAsync(file.File, submitAssignmentDir);

                    return new ObjectResult(new
                    {
                        value = new { filePath = newFilePath },
                        message = "Assignment submitted successfully.",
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
                message = $"Unexpected ObjectResult from GetStudentByUsername. StatusCode: {((ObjectResult)studentResult)?.StatusCode ?? 500}, Value: {((ObjectResult)studentResult)?.Value?.ToString() ?? "null"}.",
                declaredType = (object)null,
                statusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500
            })
            { StatusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500 };
        }









        public async Task<IActionResult> GetSubmittedAssignment(int courseId, int weekNumber)
        {
            var studentResult = await _getUsersService.GetUserDetails();

            // Handle NotFoundObjectResult (404)
            if (studentResult is NotFoundObjectResult)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Student not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Handle ObjectResult (200)
            if (studentResult is ObjectResult result && result.StatusCode == 200)
            {
                // Extract the outer nested response
                var outerDynamicValue = result.Value as dynamic;
                if (outerDynamicValue?.value == null)
                {
                    var resultType = result.Value?.GetType()?.FullName ?? "null";
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error extracting outer value from GetUserDetails. Expected anonymous object with 'value' property, but got {resultType}.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                // Extract the inner nested response
                var innerDynamicValue = outerDynamicValue.value as dynamic;
                var student = innerDynamicValue?.value as GetStudentResponse;

                if (student == null)
                {
                    var innerResultType = innerDynamicValue?.GetType()?.FullName ?? "null";
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error extracting student information. Expected GetStudentResponse in inner 'value' property, but got {innerResultType}.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseId == courseId);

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

                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
                var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

                if (enrollment == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Student is not enrolled in this course.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                string sanitizedCourseName = course.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                string submitAssignmentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Submit Assignment", $"{student.UserId}");

                if (!Directory.Exists(submitAssignmentDir))
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Assignment directory not found.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                var files = Directory.GetFiles(submitAssignmentDir);

                if (files.Length == 0)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "No assignment files found for the student.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                string assignmentFilePath = files[0];

                return new ObjectResult(new
                {
                    value = new { assignmentFilePath },
                    message = "Assignment file path retrieved successfully.",
                    declaredType = (object)null,
                    statusCode = 200
                })
                { StatusCode = 200 };
            }

            // Handle other ObjectResult cases
            return new ObjectResult(new
            {
                value = new { },
                message = $"Unexpected ObjectResult from GetUserDetails. StatusCode: {((ObjectResult)studentResult)?.StatusCode ?? 500}, Value: {((ObjectResult)studentResult)?.Value?.ToString() ?? "null"}.",
                declaredType = (object)null,
                statusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500
            })
            { StatusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500 };
        }


        public async Task<IActionResult> SubmitQuiz(FileRequest file)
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

            var studentResult = await _getUsersService.GetStudentByUsername(username);

            // Handle NotFoundObjectResult (404)
            if (studentResult is NotFoundObjectResult)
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
                var dynamicValue = result.Value as dynamic;
                var student = dynamicValue?.value as GetStudentResponse;

                if (student == null)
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

                string courseName = file.CourseName;
                int weekNumber = file.WeekNumber;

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

                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
                var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

                if (enrollment == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Student is not enrolled in this course.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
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

                string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                string weekDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}");
                string submitQuizDir = Path.Combine(weekDir, "Submit Quiz", $"{student.UserId}");
                string levelMarkerDir = Path.Combine(weekDir, $"{student.UserId}");

                try
                {
                    Directory.CreateDirectory(submitQuizDir);
                    Directory.CreateDirectory(levelMarkerDir);
                }
                catch (IOException ex)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error creating directories: {ex.Message}",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                string newFilePath = Path.Combine(submitQuizDir, file.FileName);
                string levelMarkerFile = Path.Combine(levelMarkerDir, "level_incremented.txt");

                try
                {
                    await _fileHandler.UploadAsync(file.File, submitQuizDir);

                    bool assignmentUploaded;
                    bool quizUploaded;
                    try
                    {
                        var assignmentFiles = Directory.GetFiles(Path.Combine(weekDir, "Submit Assignment", $"{student.UserId}"), "*", SearchOption.AllDirectories);
                        assignmentUploaded = assignmentFiles.Any();

                        var quizFiles = Directory.GetFiles(submitQuizDir, "*", SearchOption.AllDirectories);
                        quizUploaded = quizFiles.Any();
                    }
                    catch (IOException)
                    {
                        assignmentUploaded = false;
                        quizUploaded = false;
                    }

                    if (assignmentUploaded && quizUploaded)
                    {
                        if (!File.Exists(levelMarkerFile))
                        {
                            var studentEntity = await _unitOfWork.GetDbContext().Set<Student>().FindAsync(student.UserId);

                            if (studentEntity != null)
                            {
                                studentEntity.Level += 1;

                                using var transaction = await _unitOfWork.GetDbContext().Database.BeginTransactionAsync();
                                try
                                {
                                    await _unitOfWork.SaveAsync();

                                    bool markerFileCreated = false;
                                    int retries = 3;
                                    for (int i = 0; i < retries && !markerFileCreated; i++)
                                    {
                                        try
                                        {
                                            await File.WriteAllTextAsync(levelMarkerFile, $"Level incremented for UserId: {student.UserId}, Course: {courseName}, Week: {weekNumber} on {DateTime.UtcNow}");
                                            markerFileCreated = true;
                                        }
                                        catch (IOException ex)
                                        {
                                            if (i < retries - 1) await Task.Delay(100);
                                        }
                                    }

                                    try
                                    {
                                        var students = await _unitOfWork.GetDbContext().Set<Student>()
                                            .AsNoTracking()
                                            .OrderByDescending(s => s.Level)
                                            .Take(10)
                                            .ToListAsync();

                                        var leaderboardRepository = _unitOfWork.GetRepository<Leaderboard>();
                                        var leaderboard = await leaderboardRepository.GetAsync(l => l.LeaderboardId == 1);

                                        if (leaderboard == null)
                                        {
                                            leaderboard = new Leaderboard { LeaderboardId = 1 };
                                            await leaderboardRepository.AddAsync(leaderboard);
                                        }

                                        var existingLeaderboardStudents = await _unitOfWork.GetDbContext().Set<LeaderboardStudent>()
                                            .Where(ls => ls.LeaderboardId == 1)
                                            .ToListAsync();
                                        _unitOfWork.GetDbContext().Set<LeaderboardStudent>().RemoveRange(existingLeaderboardStudents);

                                        int position = 1;
                                        int currentLevel = int.MaxValue;
                                        int studentsAdded = 0;

                                        foreach (var s in students)
                                        {
                                            if (studentsAdded >= 10) break;

                                            if (s.Level < currentLevel)
                                            {
                                                position = studentsAdded + 1;
                                                currentLevel = s.Level;
                                            }

                                            _unitOfWork.GetDbContext().Set<LeaderboardStudent>().Add(new LeaderboardStudent
                                            {
                                                LeaderboardId = 1,
                                                StudentId = s.UserId,
                                                Position = position
                                            });

                                            studentsAdded++;
                                        }

                                        leaderboard.Position = position;
                                        await _unitOfWork.SaveAsync();

                                        await transaction.CommitAsync();
                                    }
                                    catch (Exception)
                                    {
                                        await transaction.CommitAsync();
                                    }
                                }
                                catch (Exception ex)
                                {
                                    await transaction.RollbackAsync();
                                    return new ObjectResult(new
                                    {
                                        value = new { },
                                        message = $"Error saving level increment: {ex.Message}",
                                        declaredType = (object)null,
                                        statusCode = 400
                                    })
                                    { StatusCode = 400 };
                                }
                            }
                        }

                        return new ObjectResult(new
                        {
                            value = new { filePath = newFilePath },
                            message = "Quiz submitted successfully.",
                            declaredType = (object)null,
                            statusCode = 200
                        })
                        { StatusCode = 200 };
                    }

                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Assignment or quiz not uploaded.",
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
                message = $"Unexpected ObjectResult from GetStudentByUsername. StatusCode: {((ObjectResult)studentResult)?.StatusCode ?? 500}, Value: {((ObjectResult)studentResult)?.Value?.ToString() ?? "null"}.",
                declaredType = (object)null,
                statusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500
            })
            { StatusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500 };
        }



        public async Task<IActionResult> GetSubmittedQuiz(int courseId, int weekNumber)
        {
            var studentResult = await _getUsersService.GetUserDetails();

            // Handle NotFoundObjectResult (404)
            if (studentResult is NotFoundObjectResult)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Student not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Handle ObjectResult (200)
            if (studentResult is ObjectResult result && result.StatusCode == 200)
            {
                // Extract the outer nested response
                var outerDynamicValue = result.Value as dynamic;
                if (outerDynamicValue?.value == null)
                {
                    var resultType = result.Value?.GetType()?.FullName ?? "null";
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error extracting outer value from GetUserDetails. Expected anonymous object with 'value' property, but got {resultType}.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                // Extract the inner nested response
                var innerDynamicValue = outerDynamicValue.value as dynamic;
                var student = innerDynamicValue?.value as GetStudentResponse;

                if (student == null)
                {
                    var innerResultType = innerDynamicValue?.GetType()?.FullName ?? "null";
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = $"Error extracting student information. Expected GetStudentResponse in inner 'value' property, but got {innerResultType}.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseId == courseId);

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

                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
                var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

                if (enrollment == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Student is not enrolled in this course.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                string sanitizedCourseName = course.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                string submitQuizDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Submit Quiz", $"{student.UserId}");

                if (!Directory.Exists(submitQuizDir))
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Quiz directory not found.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                var files = Directory.GetFiles(submitQuizDir);

                if (files.Length == 0)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "No quiz files found for the student.",
                        declaredType = (object)null,
                        statusCode = 404
                    })
                    { StatusCode = 404 };
                }

                string quizFilePath = files[0];

                return new ObjectResult(new
                {
                    value = new { filePath = quizFilePath },
                    message = "Quiz file path retrieved successfully.",
                    declaredType = (object)null,
                    statusCode = 200
                })
                { StatusCode = 200 };
            }

            // Handle other ObjectResult cases
            return new ObjectResult(new
            {
                value = new { },
                message = $"Unexpected ObjectResult from GetUserDetails. StatusCode: {((ObjectResult)studentResult)?.StatusCode ?? 500}, Value: {((ObjectResult)studentResult)?.Value?.ToString() ?? "null"}.",
                declaredType = (object)null,
                statusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500
            })
            { StatusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500 };
        }


        public async Task<IActionResult> DeleteSubmittedAsmnt(DeleteLectureRequest request)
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

            // Retrieve the student by username
            var studentResult = await _getUsersService.GetStudentByUsername(username);

            // Handle NotFoundObjectResult (404)
            if (studentResult is NotFoundObjectResult)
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
                var dynamicValue = result.Value as dynamic;
                var student = dynamicValue?.value as GetStudentResponse;

                if (student == null)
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

                // Check if the course exists
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseName == request.CourseName);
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

                // Check if the student is enrolled in the course
                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
                var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

                if (enrollment == null)
                {
                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Student is not enrolled in this course.",
                        declaredType = (object)null,
                        statusCode = 400
                    })
                    { StatusCode = 400 };
                }

                // Directory where the student's submitted assignments are stored
                string sanitizedCourseName = request.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                string submitAssignmentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{request.WeekNumber}", "Submit Assignment", $"{student.UserId}");

                try
                {
                    // Ensure the directory exists
                    if (!Directory.Exists(submitAssignmentDir))
                    {
                        return new ObjectResult(new
                        {
                            value = new { },
                            message = "No submitted assignments found for this week.",
                            declaredType = (object)null,
                            statusCode = 404
                        })
                        { StatusCode = 404 };
                    }

                    // Check if there are any files in the directory
                    var existingFiles = Directory.GetFiles(submitAssignmentDir, "*", SearchOption.AllDirectories);

                    if (existingFiles.Length > 0)
                    {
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
                    }

                    return new ObjectResult(new
                    {
                        value = new { },
                        message = "Submitted assignments successfully deleted.",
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
                        message = $"Error accessing assignment directory: {ex.Message}",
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
                        message = $"Unexpected error while deleting assignments: {ex.Message}",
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
                message = $"Unexpected ObjectResult from GetStudentByUsername. StatusCode: {((ObjectResult)studentResult)?.StatusCode ?? 500}, Value: {((ObjectResult)studentResult)?.Value?.ToString() ?? "null"}.",
                declaredType = (object)null,
                statusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500
            })
            { StatusCode = ((ObjectResult)studentResult)?.StatusCode ?? 500 };
        }













    }
}
