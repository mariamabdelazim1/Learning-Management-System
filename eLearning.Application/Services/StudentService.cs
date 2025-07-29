using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using eLearning.Application.DTOs.Responses;
using eLearning.Domain.Entities;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using eLearning.Domain.Interfaces.UtilityInterfaces.FileHandlerInterfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Fetch the student by username from GetStudentByUsername method
            var studentResult = await _getUsersService.GetStudentByUsername(username);

            // Log the studentResult to check what it contains
            Console.WriteLine("studentResult: " + studentResult);  // Log entire studentResult

            // Ensure the result is an OkObjectResult (i.e., successful response)
            if (studentResult is OkObjectResult okResult)
            {
                // Log the Value of OkObjectResult to inspect what's inside
                Console.WriteLine("Value inside OkObjectResult: " + okResult.Value);  // Log the value inside OkObjectResult

                // Extract the student data from the result
                var student = okResult.Value as GetStudentResponse;  // Cast directly to GetStudentResponse

                // If student is null, return unauthorized error
                if (student == null)
                {
                    Console.WriteLine("Student is null.");
                    return new UnauthorizedObjectResult("Student not found.");
                }

                // Get the Course Name and Week Number from the request
                string courseName = file.CourseName;  // Course Name from the request
                int weekNumber = file.WeekNumber;    // Week Number from the request

                // Validate that weekNumber is between 1 and 16 (inclusive)
                if (weekNumber < 1 || weekNumber > 16)
                {
                    return new BadRequestObjectResult("Week number must be between 1 and 16.");
                }

                // Check if the course exists
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseName == courseName);

                if (course == null)
                {
                    return new NotFoundObjectResult("Course not found.");
                }

                // Check if the student is enrolled in the course
                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>(); // Assuming EnrollmentPivot links students to courses
                var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

                if (enrollment == null)
                {
                    return new BadRequestObjectResult("Student is not enrolled in this course.");
                }

                if (file == null || file.File.Length == 0)
                {
                    return new BadRequestObjectResult("No file uploaded.");
                }

                if (string.IsNullOrEmpty(file.FileName))
                {
                    return new BadRequestObjectResult("File name is required.");
                }

                try
                {
                    // Sanitize the course name for use in directory structure (replace spaces and slashes)
                    string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");

                    // Define the directory where the assignment will be uploaded (in the "Submit Assignment" folder)
                    // The directory path will be unique to each student (using UserId)
                    string submitAssignmentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Submit Assignment", $"{student.UserId}");

                    // Ensure the directory exists for the student
                    Directory.CreateDirectory(submitAssignmentDir);  // Creates the necessary directories if they don't exist

                    // Define the full path for the new file
                    string newFilePath = Path.Combine(submitAssignmentDir, file.FileName);

                    // Call FileHandler to upload the new file
                    await _fileHandler.UploadAsync(file.File, submitAssignmentDir);

                    // Return the file path after successful upload
                    return new OkObjectResult($"Assignment submitted successfully. File path: {newFilePath}");
                }
                catch (Exception ex)
                {
                    // Handle any errors during file upload
                    return new BadRequestObjectResult($"Error while uploading the file: {ex.Message}");
                }
            }
            else
            {
                // If studentResult is not OkObjectResult, log the issue
                Console.WriteLine("Unexpected result type: " + studentResult.GetType());
                return new UnauthorizedObjectResult("Student not found.");
            }
        }




        public async Task<IActionResult> GetSubmittedAssignment(int courseId, int weekNumber)
        {
            // Fetch the student details through GetUserDetails method
            var studentResult = await _getUsersService.GetUserDetails();

            // Log the entire studentResult to check what it contains
            Console.WriteLine("studentResult: " + studentResult);

            // Ensure the result is an OkObjectResult (i.e., successful response)
            if (studentResult is OkObjectResult okResult)
            {
                // Log the Value of OkObjectResult to inspect what's inside
                Console.WriteLine("Value inside OkObjectResult: " + okResult.Value);

                // Now, we need to check if the Value inside okResult is an OkObjectResult again
                if (okResult.Value is OkObjectResult innerOkResult)
                {
                    // Log the inner Value to check what's inside the nested OkObjectResult
                    Console.WriteLine("Inner Value inside OkObjectResult: " + innerOkResult.Value);

                    // Now, check if the inner Value is of type GetStudentResponse
                    var student = innerOkResult.Value as GetStudentResponse;

                    if (student == null)
                    {
                        Console.WriteLine("i better not show2");
                        return new UnauthorizedObjectResult("Student not found.");
                    }

                    // Proceed with the rest of the logic
                    var courseRepository = _unitOfWork.GetRepository<Course>();
                    var course = await courseRepository.GetAsync(c => c.CourseId == courseId);

                    if (course == null)
                    {
                        return new NotFoundObjectResult("Course not found.");
                    }

                    var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
                    var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

                    if (enrollment == null)
                    {
                        return new BadRequestObjectResult("Student is not enrolled in this course.");
                    }

                    string sanitizedCourseName = course.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                    string submitAssignmentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Submit Assignment", $"{student.UserId}");

                    // Check if the directory exists
                    if (!Directory.Exists(submitAssignmentDir))
                    {
                        // If the directory doesn't exist, log the error and return a message
                        Console.WriteLine($"Directory not found: {submitAssignmentDir}");
                        return new NotFoundObjectResult("Assignment directory not found.");
                    }

                    // List all files in the directory (if any)
                    var files = Directory.GetFiles(submitAssignmentDir);

                    // Check if there are any files in the directory
                    if (files.Length == 0)
                    {
                        // If no files are found, return a NotFoundObjectResult
                        return new NotFoundObjectResult("No assignment files found for the student.");
                    }

                    // Take the first file in the directory
                    string assignmentFilePath = files[0];

                    // Return the file path
                    return new OkObjectResult($"Assignment file path: {assignmentFilePath}");
                }
                else
                {
                    Console.WriteLine("Unexpected Value type inside OkObjectResult.");
                    return new UnauthorizedObjectResult("Student not found.");
                }
            }
            else
            {
                // If studentResult is not OkObjectResult, log the issue
                Console.WriteLine("Unexpected result type: " + studentResult.GetType());
                return new UnauthorizedObjectResult("Student not found.");
            }
        }

        public async Task<IActionResult> SubmitQuiz(FileRequest file)
        {
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Fetch the student by username from GetStudentByUsername method
            var studentResult = await _getUsersService.GetStudentByUsername(username);

            // Log the studentResult to check what it contains
            Console.WriteLine("studentResult: " + studentResult);  // Log entire studentResult

            // Ensure the result is an OkObjectResult (i.e., successful response)
            if (studentResult is OkObjectResult okResult)
            {
                // Log the Value of OkObjectResult to inspect what's inside
                Console.WriteLine("Value inside OkObjectResult: " + okResult.Value);  // Log the value inside OkObjectResult

                // Extract the student data from the result
                var student = okResult.Value as GetStudentResponse;  // Cast directly to GetStudentResponse

                // If student is null, return unauthorized error
                if (student == null)
                {
                    Console.WriteLine("Student is null.");
                    return new UnauthorizedObjectResult("Student not found.");
                }

                // Get the Course Name and Week Number from the request
                string courseName = file.CourseName;  // Course Name from the request
                int weekNumber = file.WeekNumber;    // Week Number from the request

                // Validate that weekNumber is between 1 and 16 (inclusive)
                if (weekNumber < 1 || weekNumber > 16)
                {
                    return new BadRequestObjectResult("Week number must be between 1 and 16.");
                }

                // Check if the course exists
                var courseRepository = _unitOfWork.GetRepository<Course>();
                var course = await courseRepository.GetAsync(c => c.CourseName == courseName);

                if (course == null)
                {
                    return new NotFoundObjectResult("Course not found.");
                }

                // Check if the student is enrolled in the course
                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>(); // Assuming EnrollmentPivot links students to courses
                var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

                if (enrollment == null)
                {
                    return new BadRequestObjectResult("Student is not enrolled in this course.");
                }

                if (file == null || file.File.Length == 0)
                {
                    return new BadRequestObjectResult("No file uploaded.");
                }

                if (string.IsNullOrEmpty(file.FileName))
                {
                    return new BadRequestObjectResult("File name is required.");
                }

                try
                {
                    // Sanitize the course name for use in directory structure (replace spaces and slashes)
                    string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");

                    // Define the directory where the assignment will be uploaded (in the "Submit Assignment" folder)
                    // The directory path will be unique to each student (using UserId)
                    string submitAssignmentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Submit Quiz", $"{student.UserId}");

                    // Ensure the directory exists for the student
                    Directory.CreateDirectory(submitAssignmentDir);  // Creates the necessary directories if they don't exist

                    // Define the full path for the new file
                    string newFilePath = Path.Combine(submitAssignmentDir, file.FileName);

                    // Call FileHandler to upload the new file
                    await _fileHandler.UploadAsync(file.File, submitAssignmentDir);

                    // Return the file path after successful upload
                    return new OkObjectResult($"Quiz submitted successfully. File path: {newFilePath}");
                }
                catch (Exception ex)
                {
                    // Handle any errors during file upload
                    return new BadRequestObjectResult($"Error while uploading the file: {ex.Message}");
                }
            }
            else
            {
                // If studentResult is not OkObjectResult, log the issue
                Console.WriteLine("Unexpected result type: " + studentResult.GetType());
                return new UnauthorizedObjectResult("Student not found.");
            }
        }

        public async Task<IActionResult> GetSubmittedQuiz(int courseId, int weekNumber)
        {
            // Fetch the student details through GetUserDetails method
            var studentResult = await _getUsersService.GetUserDetails();

            // Log the entire studentResult to check what it contains
            Console.WriteLine("studentResult: " + studentResult);

            // Ensure the result is an OkObjectResult (i.e., successful response)
            if (studentResult is OkObjectResult okResult)
            {
                // Log the Value of OkObjectResult to inspect what's inside
                Console.WriteLine("Value inside OkObjectResult: " + okResult.Value);

                // Now, we need to check if the Value inside okResult is an OkObjectResult again
                if (okResult.Value is OkObjectResult innerOkResult)
                {
                    // Log the inner Value to check what's inside the nested OkObjectResult
                    Console.WriteLine("Inner Value inside OkObjectResult: " + innerOkResult.Value);

                    // Now, check if the inner Value is of type GetStudentResponse
                    var student = innerOkResult.Value as GetStudentResponse;

                    if (student == null)
                    {
                        Console.WriteLine("i better not show2");
                        return new UnauthorizedObjectResult("Student not found.");
                    }

                    // Proceed with the rest of the logic
                    var courseRepository = _unitOfWork.GetRepository<Course>();
                    var course = await courseRepository.GetAsync(c => c.CourseId == courseId);

                    if (course == null)
                    {
                        return new NotFoundObjectResult("Course not found.");
                    }

                    var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
                    var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

                    if (enrollment == null)
                    {
                        return new BadRequestObjectResult("Student is not enrolled in this course.");
                    }

                    string sanitizedCourseName = course.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                    string submitAssignmentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Submit Quiz", $"{student.UserId}");

                    // Check if the directory exists
                    if (!Directory.Exists(submitAssignmentDir))
                    {
                        // If the directory doesn't exist, log the error and return a message
                        Console.WriteLine($"Directory not found: {submitAssignmentDir}");
                        return new NotFoundObjectResult("Quiz directory not found.");
                    }

                    // List all files in the directory (if any)
                    var files = Directory.GetFiles(submitAssignmentDir);

                    // Check if there are any files in the directory
                    if (files.Length == 0)
                    {
                        // If no files are found, return a NotFoundObjectResult
                        return new NotFoundObjectResult("No quiz files found for the student.");
                    }

                    // Take the first file in the directory
                    string assignmentFilePath = files[0];

                    // Return the file path
                    return new OkObjectResult($"Quiz file path: {assignmentFilePath}");
                }
                else
                {
                    Console.WriteLine("Unexpected Value type inside OkObjectResult.");
                    return new UnauthorizedObjectResult("Student not found.");
                }
            }
            else
            {
                // If studentResult is not OkObjectResult, log the issue
                Console.WriteLine("Unexpected result type: " + studentResult.GetType());
                return new UnauthorizedObjectResult("Student not found.");
            }
        }












    }
}
