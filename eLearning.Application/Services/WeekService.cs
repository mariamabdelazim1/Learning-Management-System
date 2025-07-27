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
    public class WeekService : IWeekService
    {
        private readonly IUnitOfWork _unitOfWork;
        public WeekService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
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
    }
}
