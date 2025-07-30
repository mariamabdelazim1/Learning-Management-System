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
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            var token = _authService.ExtractToken();
            if (token == null)
            {
                return new UnauthorizedObjectResult("Authorization token is missing or malformed.");
            }

            var username = _authService.ExtractUsernameFromToken(token);

            // Fetch the student by username from GetStudentByUsername method
            var studentResult = await _getUsersService.GetStudentByUsername(username);

            if (studentResult is OkObjectResult okResult)
            {
                // Extract student data from the result
                var student = okResult.Value as GetStudentResponse;

                if (student == null)
                {
                    return new UnauthorizedObjectResult("Student not found.");
                }

                // Get the Course Name and Week Number from the request
                string courseName = file.CourseName;
                int weekNumber = file.WeekNumber;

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
                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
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

                // Directory where the assignment and quiz are uploaded
                string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                string weekDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}");
                string submitAssignmentDir = Path.Combine(weekDir, "Submit Assignment", $"{student.UserId}");
                string submitQuizDir = Path.Combine(weekDir, "Submit Quiz", $"{student.UserId}");
                string levelMarkerDir = Path.Combine(weekDir, $"{student.UserId}");

                // Ensure the directories exist
                try
                {
                    Console.WriteLine($"Creating weekDir: {weekDir}");
                    Directory.CreateDirectory(weekDir);
                    Console.WriteLine($"Creating submitAssignmentDir: {submitAssignmentDir}");
                    Directory.CreateDirectory(submitAssignmentDir);
                    Console.WriteLine($"Creating submitQuizDir: {submitQuizDir}");
                    Directory.CreateDirectory(submitQuizDir);
                    Console.WriteLine($"Creating levelMarkerDir: {levelMarkerDir}");
                    Directory.CreateDirectory(levelMarkerDir);
                }
                catch (IOException ex)
                {
                    Console.WriteLine($"Error creating directories: {ex.Message}");
                    return new BadRequestObjectResult($"Error creating directories: {ex.Message}");
                }

                // Define the full path for the new file
                string newFilePath = Path.Combine(submitAssignmentDir, file.FileName);

                // Define the path for the level increment marker file
                string levelMarkerFile = Path.Combine(levelMarkerDir, "level_incremented.txt");

                try
                {
                    // Call FileHandler to upload the new file
                    await _fileHandler.UploadAsync(file.File, submitAssignmentDir);

                    // Check if both the assignment and quiz have been submitted
                    bool assignmentUploaded;
                    bool quizUploaded;
                    try
                    {
                        var assignmentFiles = Directory.GetFiles(submitAssignmentDir, "*", SearchOption.AllDirectories);
                        assignmentUploaded = assignmentFiles.Any();
                        Console.WriteLine($"Assignment files in {submitAssignmentDir}: {string.Join(", ", assignmentFiles)}");

                        var quizFiles = Directory.GetFiles(submitQuizDir, "*", SearchOption.AllDirectories);
                        quizUploaded = quizFiles.Any();
                        Console.WriteLine($"Quiz files in {submitQuizDir}: {string.Join(", ", quizFiles)}");
                    }
                    catch (IOException ex)
                    {
                        Console.WriteLine($"Error checking files: {ex.Message}");
                        assignmentUploaded = false;
                        quizUploaded = false;
                    }

                    // Debugging: Check if the files exist
                    Console.WriteLine($"Assignment Uploaded: {assignmentUploaded}, Quiz Uploaded: {quizUploaded}");
                    Console.WriteLine($"Level marker file exists: {File.Exists(levelMarkerFile)}");

                    // If both assignment and quiz are submitted, increment student's level if not already incremented
                    if (assignmentUploaded && quizUploaded)
                    {
                        // Check if the level has already been incremented for this week
                        if (!File.Exists(levelMarkerFile))
                        {
                            // Find the Student entity directly
                            var studentEntity = await _unitOfWork.GetDbContext().Set<Student>().FindAsync(student.UserId);

                            if (studentEntity != null)
                            {
                                Console.WriteLine($"Current Level: {studentEntity.Level}");
                                studentEntity.Level += 1;
                                Console.WriteLine($"New Level: {studentEntity.Level}");

                                try
                                {
                                    // Start a transaction for level increment and leaderboard update
                                    using var transaction = await _unitOfWork.GetDbContext().Database.BeginTransactionAsync();
                                    try
                                    {
                                        // Save the level increment
                                        await _unitOfWork.SaveAsync();
                                        Console.WriteLine("Level incremented and changes saved.");

                                        // Create a marker file to indicate the level has been incremented
                                        int retries = 3;
                                        bool markerFileCreated = false;
                                        for (int i = 0; i < retries && !markerFileCreated; i++)
                                        {
                                            try
                                            {
                                                await File.WriteAllTextAsync(levelMarkerFile, $"Level incremented for UserId: {student.UserId}, Course: {courseName}, Week: {weekNumber} on {DateTime.UtcNow}");
                                                markerFileCreated = true;
                                                Console.WriteLine($"Created level marker file: {levelMarkerFile}");
                                            }
                                            catch (IOException ex)
                                            {
                                                Console.WriteLine($"Retry {i + 1}/{retries} - Error creating level marker file: {ex.Message}");
                                                if (i < retries - 1) await Task.Delay(100); // Wait before retrying
                                            }
                                        }

                                        if (!markerFileCreated)
                                        {
                                            Console.WriteLine($"Failed to create level marker file after {retries} attempts.");
                                        }

                                        // Update the global leaderboard using a junction table
                                        try
                                        {
                                            // Get all students from the Students table, without tracking
                                            var students = await _unitOfWork.GetDbContext().Set<Student>()
                                                .AsNoTracking()
                                                .OrderByDescending(s => s.Level)
                                                .Take(10)
                                                .ToListAsync();

                                            Console.WriteLine($"Found {students.Count} students for leaderboard update.");

                                            // Get or create the global leaderboard
                                            var leaderboardRepository = _unitOfWork.GetRepository<Leaderboard>();
                                            var leaderboard = await leaderboardRepository.GetAsync(l => l.LeaderboardId == 1); // Global leaderboard

                                            if (leaderboard == null)
                                            {
                                                leaderboard = new Leaderboard { LeaderboardId = 1 };
                                                await leaderboardRepository.AddAsync(leaderboard);
                                                Console.WriteLine("Created new global leaderboard with LeaderboardId: 1");
                                            }

                                            // Clear existing entries in the junction table
                                            var existingLeaderboardStudents = await _unitOfWork.GetDbContext().Set<LeaderboardStudent>()
                                                .Where(ls => ls.LeaderboardId == 1)
                                                .ToListAsync();
                                            _unitOfWork.GetDbContext().Set<LeaderboardStudent>().RemoveRange(existingLeaderboardStudents);

                                            // Assign positions and add students to the junction table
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
                                                Console.WriteLine($"Added student UserId: {s.UserId}, Level: {s.Level}, Position: {position} to leaderboard.");
                                            }

                                            leaderboard.Position = position; // Store the last position used
                                            await _unitOfWork.SaveAsync();
                                            Console.WriteLine("Leaderboard updated successfully.");

                                            // Commit the transaction
                                            await transaction.CommitAsync();
                                        }
                                        catch (Exception ex)
                                        {
                                            Console.WriteLine($"Error updating leaderboard: {ex.Message}");
                                            // Continue despite leaderboard update failure, as level increment is saved
                                            await transaction.CommitAsync();
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        await transaction.RollbackAsync();
                                        Console.WriteLine($"Error saving to database: {ex.Message}");
                                        return new BadRequestObjectResult($"Error saving level increment: {ex.Message}");
                                    }
                                }
                                catch (IOException ex)
                                {
                                    Console.WriteLine($"Error creating level marker file: {ex.Message}");
                                    // Continue despite marker file error, as level is already incremented
                                }
                            }
                            else
                            {
                                Console.WriteLine("Student entity not found.");
                            }
                        }
                        else
                        {
                            Console.WriteLine($"Level already incremented for UserId: {student.UserId}, Course: {courseName}, Week: {weekNumber}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"Level not incremented: AssignmentUploaded={assignmentUploaded}, QuizUploaded={quizUploaded}");
                    }

                    // Return the file path after successful upload
                    return new OkObjectResult($"Assignment submitted successfully. File path: {newFilePath}");
                }
                catch (Exception ex)
                {
                    // Handle any errors during file upload
                    Console.WriteLine($"Error during file upload: {ex.Message}");
                    return new BadRequestObjectResult($"Error while uploading the file: {ex.Message}");
                }
            }
            else
            {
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

            if (studentResult is OkObjectResult okResult)
            {
                // Extract student data from the result
                var student = okResult.Value as GetStudentResponse;

                if (student == null)
                {
                    return new UnauthorizedObjectResult("Student not found.");
                }

                // Get the Course Name and Week Number from the request
                string courseName = file.CourseName;
                int weekNumber = file.WeekNumber;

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
                var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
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

                // Directory where the assignment and quiz are uploaded
                string sanitizedCourseName = courseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
                string weekDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{weekNumber}");
                string submitAssignmentDir = Path.Combine(weekDir, "Submit Assignment", $"{student.UserId}");
                string submitQuizDir = Path.Combine(weekDir, "Submit Quiz", $"{student.UserId}");
                string levelMarkerDir = Path.Combine(weekDir, $"{student.UserId}");

                // Ensure the directories exist
                try
                {
                    Console.WriteLine($"Creating weekDir: {weekDir}");
                    Directory.CreateDirectory(weekDir);
                    Console.WriteLine($"Creating submitAssignmentDir: {submitAssignmentDir}");
                    Directory.CreateDirectory(submitAssignmentDir);
                    Console.WriteLine($"Creating submitQuizDir: {submitQuizDir}");
                    Directory.CreateDirectory(submitQuizDir);
                    Console.WriteLine($"Creating levelMarkerDir: {levelMarkerDir}");
                    Directory.CreateDirectory(levelMarkerDir);
                }
                catch (IOException ex)
                {
                    Console.WriteLine($"Error creating directories: {ex.Message}");
                    return new BadRequestObjectResult($"Error creating directories: {ex.Message}");
                }

                // Define the full path for the new file
                string newFilePath = Path.Combine(submitQuizDir, file.FileName);

                // Define the path for the level increment marker file
                string levelMarkerFile = Path.Combine(levelMarkerDir, "level_incremented.txt");

                try
                {
                    // Call FileHandler to upload the new file
                    await _fileHandler.UploadAsync(file.File, submitQuizDir);

                    // Check if both the assignment and quiz have been submitted
                    bool assignmentUploaded;
                    bool quizUploaded;
                    try
                    {
                        var assignmentFiles = Directory.GetFiles(submitAssignmentDir, "*", SearchOption.AllDirectories);
                        assignmentUploaded = assignmentFiles.Any();
                        Console.WriteLine($"Assignment files in {submitAssignmentDir}: {string.Join(", ", assignmentFiles)}");

                        var quizFiles = Directory.GetFiles(submitQuizDir, "*", SearchOption.AllDirectories);
                        quizUploaded = quizFiles.Any();
                        Console.WriteLine($"Quiz files in {submitQuizDir}: {string.Join(", ", quizFiles)}");
                    }
                    catch (IOException ex)
                    {
                        Console.WriteLine($"Error checking files: {ex.Message}");
                        assignmentUploaded = false;
                        quizUploaded = false;
                    }

                    // Debugging: Check if the files exist
                    Console.WriteLine($"Assignment Uploaded: {assignmentUploaded}, Quiz Uploaded: {quizUploaded}");
                    Console.WriteLine($"Level marker file exists: {File.Exists(levelMarkerFile)}");

                    // If both assignment and quiz are submitted, increment student's level if not already incremented
                    if (assignmentUploaded && quizUploaded)
                    {
                        // Check if the level has already been incremented for this week
                        if (!File.Exists(levelMarkerFile))
                        {
                            // Find the Student entity directly
                            var studentEntity = await _unitOfWork.GetDbContext().Set<Student>().FindAsync(student.UserId);

                            if (studentEntity != null)
                            {
                                Console.WriteLine($"Current Level: {studentEntity.Level}");
                                studentEntity.Level += 1;
                                Console.WriteLine($"New Level: {studentEntity.Level}");

                                try
                                {
                                    // Start a transaction for level increment and leaderboard update
                                    using var transaction = await _unitOfWork.GetDbContext().Database.BeginTransactionAsync();
                                    try
                                    {
                                        // Save the level increment
                                        await _unitOfWork.SaveAsync();
                                        Console.WriteLine("Level incremented and changes saved.");

                                        // Create a marker file to indicate the level has been incremented
                                        int retries = 3;
                                        bool markerFileCreated = false;
                                        for (int i = 0; i < retries && !markerFileCreated; i++)
                                        {
                                            try
                                            {
                                                await File.WriteAllTextAsync(levelMarkerFile, $"Level incremented for UserId: {student.UserId}, Course: {courseName}, Week: {weekNumber} on {DateTime.UtcNow}");
                                                markerFileCreated = true;
                                                Console.WriteLine($"Created level marker file: {levelMarkerFile}");
                                            }
                                            catch (IOException ex)
                                            {
                                                Console.WriteLine($"Retry {i + 1}/{retries} - Error creating level marker file: {ex.Message}");
                                                if (i < retries - 1) await Task.Delay(100); // Wait before retrying
                                            }
                                        }

                                        if (!markerFileCreated)
                                        {
                                            Console.WriteLine($"Failed to create level marker file after {retries} attempts.");
                                        }

                                        // Update the global leaderboard using a junction table
                                        try
                                        {
                                            // Get all students from the Students table, without tracking
                                            var students = await _unitOfWork.GetDbContext().Set<Student>()
                                                .AsNoTracking()
                                                .OrderByDescending(s => s.Level)
                                                .Take(10)
                                                .ToListAsync();

                                            Console.WriteLine($"Found {students.Count} students for leaderboard update.");

                                            // Get or create the global leaderboard
                                            var leaderboardRepository = _unitOfWork.GetRepository<Leaderboard>();
                                            var leaderboard = await leaderboardRepository.GetAsync(l => l.LeaderboardId == 1); // Global leaderboard

                                            if (leaderboard == null)
                                            {
                                                leaderboard = new Leaderboard { LeaderboardId = 1 };
                                                await leaderboardRepository.AddAsync(leaderboard);
                                                Console.WriteLine("Created new global leaderboard with LeaderboardId: 1");
                                            }

                                            // Clear existing entries in the junction table
                                            var existingLeaderboardStudents = await _unitOfWork.GetDbContext().Set<LeaderboardStudent>()
                                                .Where(ls => ls.LeaderboardId == 1)
                                                .ToListAsync();
                                            _unitOfWork.GetDbContext().Set<LeaderboardStudent>().RemoveRange(existingLeaderboardStudents);

                                            // Assign positions and add students to the junction table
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
                                                Console.WriteLine($"Added student UserId: {s.UserId}, Level: {s.Level}, Position: {position} to leaderboard.");
                                            }

                                            leaderboard.Position = position; // Store the last position used
                                            await _unitOfWork.SaveAsync();
                                            Console.WriteLine("Leaderboard updated successfully.");

                                            // Commit the transaction
                                            await transaction.CommitAsync();
                                        }
                                        catch (Exception ex)
                                        {
                                            Console.WriteLine($"Error updating leaderboard: {ex.Message}");
                                            // Continue despite leaderboard update failure, as level increment is saved
                                            await transaction.CommitAsync();
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        await transaction.RollbackAsync();
                                        Console.WriteLine($"Error saving to database: {ex.Message}");
                                        return new BadRequestObjectResult($"Error saving level increment: {ex.Message}");
                                    }
                                }
                                catch (IOException ex)
                                {
                                    Console.WriteLine($"Error creating level marker file: {ex.Message}");
                                    // Continue despite marker file error, as level is already incremented
                                }
                            }
                            else
                            {
                                Console.WriteLine("Student entity not found.");
                            }
                        }
                        else
                        {
                            Console.WriteLine($"Level already incremented for UserId: {student.UserId}, Course: {courseName}, Week: {weekNumber}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"Level not incremented: AssignmentUploaded={assignmentUploaded}, QuizUploaded={quizUploaded}");
                    }

                    // Return the file path after successful upload
                    return new OkObjectResult($"Quiz submitted successfully. File path: {newFilePath}");
                }
                catch (Exception ex)
                {
                    // Handle any errors during file upload
                    Console.WriteLine($"Error during file upload: {ex.Message}");
                    return new BadRequestObjectResult($"Error while uploading the file: {ex.Message}");
                }
            }
            else
            {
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

        public async Task<IActionResult> DeleteSubmittedAsmnt(DeleteLectureRequest request)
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

            // Retrieve the student by username
            var studentResult = await _getUsersService.GetStudentByUsername(username);

            // Check if studentResult is a valid response
            if (studentResult is NotFoundObjectResult)
            {
                return new UnauthorizedObjectResult("Student not found.");
            }

            // Extract the student data from the result
            var student = (studentResult as OkObjectResult)?.Value as GetStudentResponse;

            if (student == null)
            {
                return new UnauthorizedObjectResult("Student not found.");
            }

            // Check if the course exists
            var courseRepository = _unitOfWork.GetRepository<Course>();
            var course = await courseRepository.GetAsync(c => c.CourseName == request.CourseName);
            if (course == null)
            {
                return new NotFoundObjectResult("Course not found.");
            }

            // Check if the student is enrolled in the course
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
            var enrollment = await enrollmentRepository.GetAsync(e => e.UserId == student.UserId && e.CourseId == course.CourseId);

            if (enrollment == null)
            {
                return new BadRequestObjectResult("Student is not enrolled in this course.");
            }

            // Directory where the student's submitted assignments are stored
            string sanitizedCourseName = request.CourseName.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
            string submitAssignmentDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "Courses", sanitizedCourseName, $"Week{request.WeekNumber}", "Submit Assignment", $"{student.UserId}");

            try
            {
                // Ensure the directory exists
                Console.WriteLine($"Checking submitAssignmentDir: {submitAssignmentDir}");
                if (!Directory.Exists(submitAssignmentDir))
                {
                    Console.WriteLine($"Directory does not exist: {submitAssignmentDir}");
                    return new NotFoundObjectResult("No submitted assignments found for this week.");
                }

                // Check if there are any files in the directory
                var existingFiles = Directory.GetFiles(submitAssignmentDir, "*", SearchOption.AllDirectories);
                Console.WriteLine($"Assignment files in {submitAssignmentDir}: {string.Join(", ", existingFiles)}");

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
                                Console.WriteLine($"Deleted file: {filePath}");
                            }
                            catch (IOException ex)
                            {
                                Console.WriteLine($"Retry {i + 1}/{retries} - Error deleting file {filePath}: {ex.Message}");
                                if (i < retries - 1) await Task.Delay(100); // Wait before retrying
                            }
                        }

                        if (!fileDeleted)
                        {
                            Console.WriteLine($"Failed to delete file {filePath} after {retries} attempts.");
                            // Continue deleting other files
                        }
                    }
                }
                else
                {
                    Console.WriteLine($"No files found in {submitAssignmentDir}");
                }

                return new OkObjectResult("Submitted assignments successfully deleted.");
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Error accessing directory {submitAssignmentDir}: {ex.Message}");
                return new BadRequestObjectResult($"Error accessing assignment directory: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                return new BadRequestObjectResult($"Unexpected error while deleting assignments: {ex.Message}");
            }
        }












    }
}
