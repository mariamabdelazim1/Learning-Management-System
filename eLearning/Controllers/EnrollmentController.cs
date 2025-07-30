using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using eLearning.Application.DTOs.Requests;
using eLearning.Application.Contracts;
using eLearning.Application.Services;

namespace eLearning.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EnrollmentController : ControllerBase
    {
        private readonly IEnrollmentService _enrollmentService;
        public EnrollmentController( IEnrollmentService enrollmentService)
        {
            _enrollmentService = enrollmentService;

        }

        [Authorize]
        [HttpPost("addEnrollment")]
        [Authorize(Policy = "AdminPolicy")] 
        public async Task<IActionResult> AddEnrollment([FromBody] CreateEnrollmentRequest request)
        {
            
            return await _enrollmentService.AddEnrollment(request);
        }

        [Authorize]
        [Authorize(Roles = "Admin,Teacher")]
        [HttpGet("getStudents")]
        public async Task<IActionResult> GetStudents()
        {
            return await _enrollmentService.GetStudentsEnrolled();
        }

        [Authorize]

        [HttpDelete("unenrollStudent")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> UnenrollStudent([FromBody] UnenrollStudentRequest request)
        {

            return await _enrollmentService.UnenrollStudent(request);
        }

        

        [HttpPut("updateGrade")]
        [Authorize(Policy = "TeacherPolicy")] // Only allow Teachers
        public async Task<IActionResult> UpdateGrade(UpdateGradeRequest request)
        {
            return await _enrollmentService.UpdateGrade(request);
        }

        [Authorize]
        [Authorize(Roles = "Admin,Teacher")]
        [HttpGet("getStudentsEnrolledCourse/{courseName}")]
        public async Task<IActionResult> GetStudentsEnrolledCourse(string courseName)
        {
            return await _enrollmentService.GetStudentsEnrolledCourse(courseName);
        }

    }
}
