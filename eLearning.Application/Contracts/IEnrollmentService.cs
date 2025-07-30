using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.Contracts
{
    public interface IEnrollmentService
    {
        Task<IActionResult> AddEnrollment(CreateEnrollmentRequest request);
        Task<IActionResult> GetStudentsEnrolled();

        Task<IActionResult> UnenrollStudent(UnenrollStudentRequest request);

        Task<IActionResult> UpdateGrade(UpdateGradeRequest request);
        Task<IActionResult> GetStudentsEnrolledCourse(string courseName);


    }
}