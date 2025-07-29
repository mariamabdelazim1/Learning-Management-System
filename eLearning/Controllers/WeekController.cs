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
    public class WeekController : ControllerBase
    {
        private readonly IWeekService _weekService;
        public WeekController(IWeekService weekService)
        {
            _weekService = weekService;
        }

        [Authorize]
        [HttpPost("addWeek")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> AddWeek([FromBody] AddWeekRequest request)
        {

            return await _weekService.AddWeek(request);
        }

        [HttpPost("uploadLecture")]
        [Authorize(Policy = "TeacherPolicy")] // Only allow Admins
        public async Task<IActionResult> UploadLecture([FromForm] FileRequest file)
        {
            //Call the service to handle the file upload
            return  await _weekService.UploadLecture(file);

        }

        [HttpPost("uploadAssignment")]
        [Authorize(Policy = "TeacherPolicy")] // Only allow Admins
        public async Task<IActionResult> UploadAssignment([FromForm] FileRequest file)
        {
            //Call the service to handle the file upload
            return await _weekService.UploadAssignment(file);

        }

        [HttpPost("uploadQuiz")]
        [Authorize(Policy = "TeacherPolicy")] // Only allow Admins
        public async Task<IActionResult> UploadQuiz([FromForm] FileRequest file)
        {
            //Call the service to handle the file upload
            return await _weekService.UploadQuiz(file);

        }

        [Authorize]
        [HttpGet("getLecture/{courseName}/{weekNo}")]
        
        public async Task<IActionResult> GetLecture(string courseName,int weekNo)
        {
            return await _weekService.GetLecture( courseName, weekNo);
        }

        [Authorize]
        [HttpGet("getAssignment/{courseName}/{weekNo}")]

        public async Task<IActionResult> GetAsmnt(string courseName, int weekNo)
        {
            return await _weekService.GetAsmnt(courseName, weekNo);
        }

        [Authorize]
        [HttpGet("getQuiz/{courseName}/{weekNo}")]

        public async Task<IActionResult> GetQuiz(string courseName, int weekNo)
        {
            return await _weekService.GetQuiz(courseName, weekNo);
        }

        [Authorize]
        [HttpDelete("deleteLecture")]
        [Authorize(Policy = "TeacherPolicy")] // Only allow Admins
        public async Task<IActionResult> DeleteLecture([FromBody] DeleteLectureRequest request)
        {

            return await _weekService.DeleteLecture(request);
        }

        [Authorize]
        [HttpDelete("deleteAsmnt")] 
        [Authorize(Policy = "TeacherPolicy")] // Only allow Admins
        public async Task<IActionResult> DeleteAsmnt([FromBody] DeleteLectureRequest request)
        {

            return await _weekService.DeleteAsmnt(request);
        }

        [Authorize]
        [HttpDelete("deleteQuiz")]
        [Authorize(Policy = "TeacherPolicy")] 
        public async Task<IActionResult> DeleteQuiz([FromBody] DeleteLectureRequest request)
        {

            return await _weekService.DeleteQuiz(request);
        }

        [Authorize]
        [HttpGet("getAllSubmittedAssignments/{courseId}/{weekNumber}")]
        [Authorize(Policy = "TeacherPolicy")]

        public async Task<IActionResult> GetAllSubmittedAssignments(int courseId, int weekNumber)
        {
            return await _weekService.GetAllSubmittedAssignments(courseId, weekNumber);
        }

        [Authorize]
        [HttpGet("getAllSubmittedQuiz/{courseId}/{weekNumber}")]
        [Authorize(Policy = "TeacherPolicy")]

        public async Task<IActionResult> GetAllSubmittedQuiz(int courseId, int weekNumber)
        {
            return await _weekService.GetAllSubmittedQuiz(courseId, weekNumber);
        }

    }
}
