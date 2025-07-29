using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using eLearning.Application.Contracts;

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


        [HttpPost("submitLecture")]
        [Authorize(Policy = "StudentPolicy")] 
        public async Task<IActionResult> SubmitLecture([FromForm] FileRequest file)
        {
            //Call the service to handle the file upload
            return await _studentService.SubmitAssignment(file);

        }
    }
}
