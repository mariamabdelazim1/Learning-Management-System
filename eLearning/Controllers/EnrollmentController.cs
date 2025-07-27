using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using eLearning.Application.DTOs.Requests;
using eLearning.Application.Contracts;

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
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> AddEnrollment([FromBody] CreateEnrollmentRequest request)
        {
            
            return await _enrollmentService.AddEnrollment(request);
        }
    }
}
