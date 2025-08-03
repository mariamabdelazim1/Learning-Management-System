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
    public class EnrollmentService : IEnrollmentService
    {
        private readonly IUnitOfWork _unitOfWork;
        public EnrollmentService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IActionResult> AddEnrollment(CreateEnrollmentRequest request)
        {
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
            var userRepository = _unitOfWork.GetRepository<User>();  // Repository to check if user exists
            var courseRepository = _unitOfWork.GetRepository<Course>();  // Repository to check if course exists

            // Check if the user exists and is a student
            var user = await userRepository.GetAsync(u => u.UserId == request.UserId);
            if (user == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "User does not exist.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            // Ensure the user is a student
            if (user.Role != UserRole.Student)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Only students can be enrolled in courses.",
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

            // Check if the user is already enrolled in the course
            var existingEnrollment = await enrollmentRepository.GetAsync(e => e.UserId == request.UserId && e.CourseId == request.CourseId);
            if (existingEnrollment != null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "User is already enrolled in this course.",
                    declaredType = (object)null,
                    statusCode = 409
                })
                { StatusCode = 409 };

            // Create the enrollment record
            EnrollmentPivot enrollment = new EnrollmentPivot
            {
                UserId = request.UserId,
                CourseId = request.CourseId,
            };

            // Add the enrollment and save to the database
            await enrollmentRepository.AddAsync(enrollment);
            await _unitOfWork.SaveAsync();

            return new ObjectResult(new
            {
                value = new { },
                message = "Student enrolled successfully!",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetStudentsEnrolled()
        {
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
            var userRepository = _unitOfWork.GetRepository<User>();  // Repository to get student details
            var courseRepository = _unitOfWork.GetRepository<Course>();  // Repository to get course details

            // Query to get all enrollments with associated user (student) and course information
            var enrollments = await enrollmentRepository.Query()
                .Include(e => e.user)  // Include student details (User)
                .Include(e => e.Course)  // Include course details
                .ToListAsync();

            // Map the enrollments to the response DTO
            var enrolledStudents = enrollments.Select(e => new GetStudentsEnrolled
            {
                EnrollmentPivotId = e.EnrollmentPivotId,
                Grade = e.Grade,
                UserId = e.UserId,
                CourseId = e.CourseId,
                CourseName = e.Course.CourseName,  // Get the course name from the related Course entity
                StudentName = $"{e.user.FirstName} {e.user.LastName}"  // Concatenate first and last name of student
            }).ToList();

            // Return the list of enrolled students as a response
            return new ObjectResult(new
            {
                value = enrolledStudents,
                message = "Students enrolled retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> UnenrollStudent(UnenrollStudentRequest request)
        {
            var userRepository = _unitOfWork.GetRepository<EnrollmentPivot>();

            var user = await userRepository.GetAsync(u => u.EnrollmentPivotId == request.EnrollmentPivotId);

            if (user == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "User does not exist",
                    declaredType = (object)null,
                    statusCode = 401
                })
                { StatusCode = 401 };

            await userRepository.DeleteAsync(user); // actually deletes the user
            await _unitOfWork.SaveAsync(); // saves the change to the DB

            return new ObjectResult(new
            {
                value = new { },
                message = $"Enrollment with id '{request.EnrollmentPivotId}' deleted successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> UpdateGrade(UpdateGradeRequest request)
        {
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();

            // Fetch the enrollment record by its EnrollmentPivotId
            var enrollment = await enrollmentRepository.GetAsync(e => e.EnrollmentPivotId == request.EnrollmentPivotId);

            // Check if the enrollment exists
            if (enrollment == null)
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Enrollment record not found.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };

            // Update only the Grade field 
            enrollment.Grade = request.Grade;

            // Use the UpdateAsync method from the GenericRepository
            await enrollmentRepository.UpdateAsync(enrollment.EnrollmentPivotId, enrollment);

            // Save changes to the database
            await _unitOfWork.SaveAsync();

            return new ObjectResult(new
            {
                value = new { },
                message = "User Grade updated successfully!",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }

        public async Task<IActionResult> GetStudentsEnrolledCourse(string courseName)
        {
            var enrollmentRepository = _unitOfWork.GetRepository<EnrollmentPivot>();
            var courseRepository = _unitOfWork.GetRepository<Course>();  // Repository to get course details
            var studentRepository = _unitOfWork.GetRepository<Student>(); // Repository to get student details

            // Query to get the course by name
            var course = await courseRepository.Query()
                .FirstOrDefaultAsync(c => c.CourseName == courseName);  // Filter by course name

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

            // Query to get all enrollments for the specific course
            var enrollments = await enrollmentRepository.Query()
                .Where(e => e.CourseId == course.CourseId)  // Filter by courseId
                .Include(e => e.user)  // Include user details (Student)
                .Include(e => e.Course)  // Include course details
                .ToListAsync();

            // Check if there are any enrollments
            if (enrollments == null || !enrollments.Any())
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "No students are enrolled in this course.",
                    declaredType = (object)null,
                    statusCode = 404
                })
                { StatusCode = 404 };
            }

            // Map the enrollments to GetStudentResponse
            var enrolledStudents = enrollments.Select(e => new GetStudentResponse
            {
                UserId = e.user.UserId,
                FirstName = e.user.FirstName,
                LastName = e.user.LastName,
                Email = e.user.Email,
                PhoneNo = e.user.PhoneNo,
                Username = e.user.Username,
                Role = e.user.Role,  // Assuming the Role is defined in the User entity
                CreatedAt = e.user.CreatedAt,
                UpdatedAt = e.user.UpdatedAt,
                Level = e.user is Student student ? student.Level : 0,  // Access Level from Student entity
                LeaderboardId = e.user is Student studentWithLeaderboard ? studentWithLeaderboard.LeaderboardId : null  // Access LeaderboardId from Student entity
            }).ToList();

            // Return the list of students enrolled in the course
            return new ObjectResult(new
            {
                value = enrolledStudents,
                message = "Students enrolled in course retrieved successfully",
                declaredType = (object)null,
                statusCode = 200
            })
            { StatusCode = 200 };
        }
    }
}
