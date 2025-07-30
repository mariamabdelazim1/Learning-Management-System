using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using eLearning.Application.Contracts;
using eLearning.Application.Services;

namespace eLearning.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StudentController : ControllerBase
    {
        private readonly IStudentService _studentService;

        public StudentController(IStudentService studentService)
        {
            _studentService = studentService;
        }


        [HttpPost("submitAssignment")]
        [Authorize(Policy = "StudentPolicy")] 
        public async Task<IActionResult> SubmitAssignment([FromForm] FileRequest file)
        {
            //Call the service to handle the file upload
            return await _studentService.SubmitAssignment(file);

        }

        [Authorize]
        [HttpGet("getSubmittedAssignment/{courseId}/{weekNumber}")]
        [Authorize(Policy = "StudentPolicy")]

        public async Task<IActionResult> GetSubmittedAssignment( int courseId, int weekNumber)
        {
            return await _studentService.GetSubmittedAssignment( courseId, weekNumber);
        }

        [HttpPost("submitQuiz")]
        [Authorize(Policy = "StudentPolicy")]
        public async Task<IActionResult> SubmitQuiz([FromForm] FileRequest file)
        {
            //Call the service to handle the file upload
            return await _studentService.SubmitQuiz(file);

        }

        [Authorize]
        [HttpGet("getSubmittedQuiz/{courseId}/{weekNumber}")]
        [Authorize(Policy = "StudentPolicy")]

        public async Task<IActionResult> GetSubmittedQuiz(int courseId, int weekNumber)
        {
            return await _studentService.GetSubmittedQuiz(courseId, weekNumber);
        }

        [Authorize]
        [HttpDelete("deleteSubmittedAsmnt")]
        [Authorize(Policy = "StudentPolicy")] // Only allow Admins
        public async Task<IActionResult> DeleteSubmittedAsmnt(DeleteLectureRequest request)
        {

            return await _studentService.DeleteSubmittedAsmnt(request);
        }
    }
}
