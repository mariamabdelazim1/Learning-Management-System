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
                return new NotFoundObjectResult("Week already registered for this course");

            // Check if the user exists and is a Teacher
            var user = await userRepository.GetAsync(u => u.UserId == request.UserId);
            if (user == null)
                return new NotFoundObjectResult("Teacher does not exist.");

            // Ensure the user is a student
            if (user.Role != UserRole.Teacher)
                return new BadRequestObjectResult("Only Teachers can be registered in a week.");

            // Check if the course exists
            var course = await courseRepository.GetAsync(c => c.CourseId == request.CourseId);
            if (course == null)
                return new NotFoundObjectResult("Course does not exist.");

            // Check if the teacher is already registered in the course
            var existingEnrollment = await weekRepository.GetAsync(e => e.UserId == request.UserId && e.CourseId == request.CourseId && e.WeekNumber == request.WeekNumber);
            if (existingEnrollment != null)
                return new ConflictObjectResult("Teacher is already registered in this course.");

            // Create the enrollment record
            Week weeks = new Week
            {
                UserId = request.UserId,
                CourseId = request.CourseId,
                WeekNumber = request.WeekNumber,
            };

            // Add the enrollment and save to the database
            await weekRepository.AddAsync(weeks);
            await _unitOfWork.SaveAsync();

            return new OkObjectResult("Week is registered successfully!");
        }

        public async Task<IActionResult> UploadLecture(FileRequest file)
        {
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Retrieve the teacher by username
            var teacherResult = await _getUsersService.GetTeacherByUsername(username);

            // Check if teacherResult is a valid response
            if (teacherResult is NotFoundObjectResult)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }

            // Extract the teacher data from the result
            var teacher = (teacherResult as OkObjectResult)?.Value as GetTeacherResponse;

            if (teacher == null)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }

            // Get the Course Name and Week Number from the request
            string courseName = file.CourseName;  // Course Name from the request
            int weekNumber = file.WeekNumber;    // Week Number from the request

            // Validate that weekNumber is between 1 and 16 (inclusive)
            if (weekNumber < 1 || weekNumber > 16)
            {
                return new BadRequestObjectResult("Week number must be between 1 and 16.");
            }

            // Check if the teacher is assigned to the course
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == courseName);

            if (course == null)
            {
                return new NotFoundObjectResult("Course not found.");
            }

            // Check if the teacher is the assigned user for the course
            if (course.UserId != teacher.UserId)
            {
                return new BadRequestObjectResult("Teacher is not assigned to this course.");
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

                // Define the directory where files will be uploaded, including the Lectures subfolder
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Lectures");

                // Ensure the directory exists
                Directory.CreateDirectory(uploadDir);  // Creates the necessary directories if they don't exist

                // Check if there are any files in the directory (if there is at least one file)
                var existingFiles = Directory.GetFiles(uploadDir);
                if (existingFiles.Length > 0)
                {
                    // Delete all files in the directory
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
                return new OkObjectResult($"File uploaded successfully. File path: {newFilePath}");
            }
            catch (Exception ex)
            {
                // Handle any errors during file upload
                return new BadRequestObjectResult($"Error while uploading the file: {ex.Message}");
            }
        }

        public async Task<IActionResult> UploadAssignment(FileRequest file)
        {
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Retrieve the teacher by username
            var teacherResult = await _getUsersService.GetTeacherByUsername(username);

            // Check if teacherResult is a valid response
            if (teacherResult is NotFoundObjectResult)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }

            // Extract the teacher data from the result
            var teacher = (teacherResult as OkObjectResult)?.Value as GetTeacherResponse;

            if (teacher == null)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }

            // Get the Course Name and Week Number from the request
            string courseName = file.CourseName;  // Course Name from the request
            int weekNumber = file.WeekNumber;    // Week Number from the request

            // Validate that weekNumber is between 1 and 16 (inclusive)
            if (weekNumber < 1 || weekNumber > 16)
            {
                return new BadRequestObjectResult("Week number must be between 1 and 16.");
            }

            // Check if the teacher is assigned to the course
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == courseName);

            if (course == null)
            {
                return new NotFoundObjectResult("Course not found.");
            }

            // Check if the teacher is the assigned user for the course
            if (course.UserId != teacher.UserId)
            {
                return new BadRequestObjectResult("Teacher is not assigned to this course.");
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

                // Define the directory where files will be uploaded, including the Lectures subfolder
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Assignment");

                // Ensure the directory exists
                Directory.CreateDirectory(uploadDir);  // Creates the necessary directories if they don't exist

                // Check if there are any files in the directory (if there is at least one file)
                var existingFiles = Directory.GetFiles(uploadDir);
                if (existingFiles.Length > 0)
                {
                    // Delete all files in the directory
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
                return new OkObjectResult($"File uploaded successfully. File path: {newFilePath}");
            }
            catch (Exception ex)
            {
                // Handle any errors during file upload
                return new BadRequestObjectResult($"Error while uploading the file: {ex.Message}");
            }
        }

        public async Task<IActionResult> UploadQuiz(FileRequest file)
        {
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Retrieve the teacher by username
            var teacherResult = await _getUsersService.GetTeacherByUsername(username);

            // Check if teacherResult is a valid response
            if (teacherResult is NotFoundObjectResult)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }

            // Extract the teacher data from the result
            var teacher = (teacherResult as OkObjectResult)?.Value as GetTeacherResponse;

            if (teacher == null)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }

            // Get the Course Name and Week Number from the request
            string courseName = file.CourseName;  // Course Name from the request
            int weekNumber = file.WeekNumber;    // Week Number from the request

            // Validate that weekNumber is between 1 and 16 (inclusive)
            if (weekNumber < 1 || weekNumber > 16)
            {
                return new BadRequestObjectResult("Week number must be between 1 and 16.");
            }

            // Check if the teacher is assigned to the course
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == courseName);

            if (course == null)
            {
                return new NotFoundObjectResult("Course not found.");
            }

            // Check if the teacher is the assigned user for the course
            if (course.UserId != teacher.UserId)
            {
                return new BadRequestObjectResult("Teacher is not assigned to this course.");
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

                // Define the directory where files will be uploaded, including the Lectures subfolder
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Quiz");

                // Ensure the directory exists
                Directory.CreateDirectory(uploadDir);  // Creates the necessary directories if they don't exist

                // Check if there are any files in the directory (if there is at least one file)
                var existingFiles = Directory.GetFiles(uploadDir);
                if (existingFiles.Length > 0)
                {
                    // Delete all files in the directory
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
                return new OkObjectResult($"File uploaded successfully. File path: {newFilePath}");
            }
            catch (Exception ex)
            {
                // Handle any errors during file upload
                return new BadRequestObjectResult($"Error while uploading the file: {ex.Message}");
            }
        }

        public async Task<IActionResult> GetLecture(string courseName, int weekNumber)
        {
            // Check if the weekNumber is valid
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

            // Retrieve the specific lecture for the given course and week number
            string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string lectureDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Lectures");

            // Check if the directory exists before trying to access files
            if (!Directory.Exists(lectureDir))
            {
                return new NotFoundObjectResult($"No directory found for {courseName} - Week {weekNumber}. Lecture directory does not exist.");
            }

            // Check if any lecture file exists for the given week
            var lectureFiles = Directory.GetFiles(lectureDir);
            if (lectureFiles.Length == 0)
            {
                // Handle the case where no lecture is available for this week
                return new NotFoundObjectResult($"No lecture available for {courseName} - Week {weekNumber}.");
            }

            // Get the first lecture file (or you could return a list if multiple files exist)
            string lectureFilePath = lectureFiles.First();

            // Ensure the file exists before attempting to return it
            if (!System.IO.File.Exists(lectureFilePath))
            {
                return new NotFoundObjectResult("File not found.");
            }

            // Return a message or file path for informational purposes
            return new OkObjectResult($"Lecture file available: {lectureFilePath}");
        }

        public async Task<IActionResult> GetAsmnt(string courseName, int weekNumber)
        {
            // Check if the weekNumber is valid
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

            // Retrieve the specific lecture for the given course and week number
            string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string asmntDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Assignment");

            // Check if the directory exists before trying to access files
            if (!Directory.Exists(asmntDir))
            {
                return new NotFoundObjectResult($"No directory found for {courseName} - Week {weekNumber}. Lecture directory does not exist.");
            }

            // Check if any lecture file exists for the given week
            var lectureFiles = Directory.GetFiles(asmntDir);
            if (lectureFiles.Length == 0)
            {
                // Handle the case where no lecture is available for this week
                return new NotFoundObjectResult($"No lecture available for {courseName} - Week {weekNumber}.");
            }

            // Get the first lecture file (or you could return a list if multiple files exist)
            string lectureFilePath = lectureFiles.First();

            // Ensure the file exists before attempting to return it
            if (!System.IO.File.Exists(lectureFilePath))
            {
                return new NotFoundObjectResult("File not found.");
            }

            // Return a message or file path for informational purposes
            return new OkObjectResult($"Lecture file available: {lectureFilePath}");
        }

        public async Task<IActionResult> GetQuiz(string courseName, int weekNumber)
        {
            // Check if the weekNumber is valid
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

            // Retrieve the specific lecture for the given course and week number
            string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string quizDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Quiz");

            // Check if the directory exists before trying to access files
            if (!Directory.Exists(quizDir))
            {
                return new NotFoundObjectResult($"No directory found for {courseName} - Week {weekNumber}. Lecture directory does not exist.");
            }

            // Check if any lecture file exists for the given week
            var lectureFiles = Directory.GetFiles(quizDir);
            if (lectureFiles.Length == 0)
            {
                // Handle the case where no lecture is available for this week
                return new NotFoundObjectResult($"No lecture available for {courseName} - Week {weekNumber}.");
            }

            // Get the first lecture file (or you could return a list if multiple files exist)
            string lectureFilePath = lectureFiles.First();

            // Ensure the file exists before attempting to return it
            if (!System.IO.File.Exists(lectureFilePath))
            {
                return new NotFoundObjectResult("File not found.");
            }

            // Return a message or file path for informational purposes
            return new OkObjectResult($"Lecture file available: {lectureFilePath}");
        }

        public async Task<IActionResult> DeleteLecture(DeleteLectureRequest request)
        {
            // Check if the weekNumber is valid
            if (request.WeekNumber < 1 || request.WeekNumber > 16)
            {
                return new BadRequestObjectResult("Week number must be between 1 and 16.");
            }
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Retrieve the teacher by username
            var teacherResult = await _getUsersService.GetTeacherByUsername(username);

            // Check if teacherResult is a valid response
            if (teacherResult is NotFoundObjectResult)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }

            // Extract the teacher data from the result
            var teacher = (teacherResult as OkObjectResult)?.Value as GetTeacherResponse;

            if (teacher == null)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }
            // Check if the course exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == request.CourseName);
            if (course == null)
            {
                return new NotFoundObjectResult("Course not found.");
            }

            // Check if the teacher is assigned to the course
  

            // Check if the teacher is the assigned user for the course
            if (course.UserId != teacher.UserId)
            {
                return new BadRequestObjectResult("Teacher is not assigned to this course.");
            }
            string sanitizedCourseName = request.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string currentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{request.WeekNumber}", "Lectures");

            // Ensure the directory exists
            Directory.CreateDirectory(currentDir);  // Creates the necessary directories if they don't exist

            // Check if there are any files in the directory (if there is at least one file)
            var existingFiles = Directory.GetFiles(currentDir);
            if (existingFiles.Length > 0)
            {
                // Delete all files in the directory
                foreach (var filePath in existingFiles)
                {
                    System.IO.File.Delete(filePath);
                }
            }
            return new OkObjectResult($"Lecture successfully deleted.");

        }

        public async Task<IActionResult> DeleteAsmnt(DeleteLectureRequest request)
        {
            // Check if the weekNumber is valid
            if (request.WeekNumber < 1 || request.WeekNumber > 16)
            {
                return new BadRequestObjectResult("Week number must be between 1 and 16.");
            }
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Retrieve the teacher by username
            var teacherResult = await _getUsersService.GetTeacherByUsername(username);

            // Check if teacherResult is a valid response
            if (teacherResult is NotFoundObjectResult)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }

            // Extract the teacher data from the result
            var teacher = (teacherResult as OkObjectResult)?.Value as GetTeacherResponse;

            if (teacher == null)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }
            // Check if the course exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == request.CourseName);
            if (course == null)
            {
                return new NotFoundObjectResult("Course not found.");
            }

            // Check if the teacher is assigned to the course


            // Check if the teacher is the assigned user for the course
            if (course.UserId != teacher.UserId)
            {
                return new BadRequestObjectResult("Teacher is not assigned to this course.");
            }
            string sanitizedCourseName = request.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string currentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{request.WeekNumber}", "Assignment");

            // Ensure the directory exists
            Directory.CreateDirectory(currentDir);  // Creates the necessary directories if they don't exist

            // Check if there are any files in the directory (if there is at least one file)
            var existingFiles = Directory.GetFiles(currentDir);
            if (existingFiles.Length > 0)
            {
                // Delete all files in the directory
                foreach (var filePath in existingFiles)
                {
                    System.IO.File.Delete(filePath);
                }
            }
            return new OkObjectResult($"Assignment successfully deleted.");

        }

        public async Task<IActionResult> DeleteQuiz(DeleteLectureRequest request)
        {
            // Check if the weekNumber is valid
            if (request.WeekNumber < 1 || request.WeekNumber > 16)
            {
                return new BadRequestObjectResult("Week number must be between 1 and 16.");
            }
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Retrieve the teacher by username
            var teacherResult = await _getUsersService.GetTeacherByUsername(username);

            // Check if teacherResult is a valid response
            if (teacherResult is NotFoundObjectResult)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }

            // Extract the teacher data from the result
            var teacher = (teacherResult as OkObjectResult)?.Value as GetTeacherResponse;

            if (teacher == null)
            {
                return new UnauthorizedObjectResult("Teacher not found.");
            }
            // Check if the course exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == request.CourseName);
            if (course == null)
            {
                return new NotFoundObjectResult("Course not found.");
            }

            // Check if the teacher is assigned to the course


            // Check if the teacher is the assigned user for the course
            if (course.UserId != teacher.UserId)
            {
                return new BadRequestObjectResult("Teacher is not assigned to this course.");
            }
            string sanitizedCourseName = request.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string currentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{request.WeekNumber}", "Quiz");

            // Ensure the directory exists
            Directory.CreateDirectory(currentDir);  // Creates the necessary directories if they don't exist

            // Check if there are any files in the directory (if there is at least one file)
            var existingFiles = Directory.GetFiles(currentDir);
            if (existingFiles.Length > 0)
            {
                // Delete all files in the directory
                foreach (var filePath in existingFiles)
                {
                    System.IO.File.Delete(filePath);
                }
            }
            return new OkObjectResult($"Quiz successfully deleted.");

        }

        public async Task<IActionResult> GetAllSubmittedAssignments(int courseId, int weekNumber)
        {
            // Get the course to check if it exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseId == courseId);

            if (course == null)
            {
                return new NotFoundObjectResult("Course not found.");
            }

            // Get all students enrolled in the course using GetAllAsync
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
            var enrollments = await enrollmentRepository.GetAllAsync(e => e.CourseId == course.CourseId);

            if (enrollments == null || !enrollments.Any())
            {
                return new NotFoundObjectResult("No students are enrolled in this course.");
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
                        // List all files in the directory (if any)
                        var files = Directory.GetFiles(submitAssignmentDir);

                        // If files are found, add them to the list
                        if (files.Length > 0)
                        {
                            foreach (var file in files)
                            {
                                studentAssignments.Add(file); // Add the file path to the list
                            }
                        }
                    }
                }
            }

            // If no assignments were found for any student, return a message
            if (studentAssignments.Count == 0)
            {
                return new NotFoundObjectResult("No assignment files found for any student.");
            }

            // Return all found assignment file paths
            return new OkObjectResult(studentAssignments);
        }

        public async Task<IActionResult> GetAllSubmittedQuiz(int courseId, int weekNumber)
        {
            // Get the course to check if it exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseId == courseId);

            if (course == null)
            {
                return new NotFoundObjectResult("Course not found.");
            }

            // Get all students enrolled in the course using GetAllAsync
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
            var enrollments = await enrollmentRepository.GetAllAsync(e => e.CourseId == course.CourseId);

            if (enrollments == null || !enrollments.Any())
            {
                return new NotFoundObjectResult("No students are enrolled in this course.");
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
                    string submitAssignmentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}", "Submit Quiz", $"{student.UserId}");

                    // Check if the directory exists
                    if (Directory.Exists(submitAssignmentDir))
                    {
                        // List all files in the directory (if any)
                        var files = Directory.GetFiles(submitAssignmentDir);

                        // If files are found, add them to the list
                        if (files.Length > 0)
                        {
                            foreach (var file in files)
                            {
                                studentAssignments.Add(file); // Add the file path to the list
                            }
                        }
                    }
                }
            }

            // If no assignments were found for any student, return a message
            if (studentAssignments.Count == 0)
            {
                return new NotFoundObjectResult("No quiz files found for any student.");
            }

            // Return all found assignment file paths
            return new OkObjectResult(studentAssignments);
        }









    }
}
