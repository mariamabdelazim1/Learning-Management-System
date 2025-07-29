using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using eLearning.Application.DTOs.Requests;
using eLearning.Application.Services;
using eLearning.Application.Contracts;
namespace eLearning.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CourseController : ControllerBase
    {
        private readonly ICourseService _courseService;

        public CourseController(ICourseService courseService)
        {
            _courseService = courseService;
        }
        
        [Authorize]
        [HttpPost("createCourse")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> createCourse([FromBody] CreateCourseRequest request)
        {
            // Delegate the login logic to the LoginService
            return await _courseService.CreateCourse(request);
        }

        [HttpGet("getCourses")]
        public async Task<IActionResult> getCourses()
        {
            // Delegate the login logic to the LoginService
            return await _courseService.GetCourses();
        }

        [Authorize]
        [HttpGet("getCourse/{courseName}")]
        public async Task<IActionResult> GetCourseByName(string courseName)
        {
            return await _courseService.GetCourseByName(courseName);
        }

        [Authorize]
        [HttpPut("updateCourse")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> UpdateCourse(UpdateCourseRequest request)
        {
            return await _courseService.UpdateCourse(request);
        }

        [Authorize]
        [HttpDelete("deleteCourse")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> DeleteUser([FromBody] DeleteCourseRequest request)
        {

            return await _courseService.DeleteCourse(request);
        }

        [Authorize]
        [HttpGet("getCoursesRegistered")]
        public async Task<IActionResult> getCoursesRegistered()
        {
            return await _courseService.getCoursesRegistered();
        }

        [Authorize]
        [HttpGet("getCoursesTaught")]
        public async Task<IActionResult> GetCoursesTaught()
        {
            return await _courseService.GetCoursesTaught();
        }
    }
}
