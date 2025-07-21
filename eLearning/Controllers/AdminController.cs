using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;

namespace eLearning.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly IDeleteUserService _deleteUserService;
        public AdminController(IDeleteUserService deleteUserService) {
            _deleteUserService = deleteUserService;
        }

        [HttpDelete("deleteUser/[username]")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> Login([FromBody] DeleteUserRequest request)
        {
            
            return await _deleteUserService.DeleteUser(request);
        }


    }
}
