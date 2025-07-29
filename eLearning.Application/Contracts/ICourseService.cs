using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.Contracts
{
    public interface ICourseService
    {
        Task<IActionResult> CreateCourse(CreateCourseRequest request);
        Task<IActionResult> GetCourses();

        Task<IActionResult> GetCourseByName(string courseName);
        Task<IActionResult> UpdateCourse(UpdateCourseRequest request);

        Task<IActionResult> DeleteCourse(DeleteCourseRequest request);
        Task<IActionResult> getCoursesRegistered();
        Task<IActionResult> GetCoursesTaught();



    }
}
