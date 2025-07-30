using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Requests;
using eLearning.Application.Services;

namespace eLearning.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly IDeleteUserService _deleteUserService;
        private readonly IGetUsersService _getUsersService;
        public AdminController(IDeleteUserService deleteUserService , IGetUsersService getUsers) {
            _deleteUserService = deleteUserService;
            _getUsersService = getUsers;
        }

        [Authorize]
        [HttpDelete("deleteUser")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> DeleteUser([FromBody] DeleteUserRequest request)
        {
            
            return await _deleteUserService.DeleteUser(request);
        }

        [Authorize]
        [HttpGet("getTeachers")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> GetTeachers()
        {

            return await _getUsersService.GetTeachers();
        }

        [Authorize]
        [HttpGet("getTeacher/{username}")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> GetTeacherByUsername(string username)
        {
            return await _getUsersService.GetTeacherByUsername(username);
        }

        [Authorize]
        [HttpGet("getAdmins")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> GetAdmins()
        {

            return await _getUsersService.GetAdmins();
        }

        [Authorize]
        [HttpGet("getAdmin/{username}")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> GetAdminByUsername(string username)
        {
            return await _getUsersService.GetAdminByUsername(username);
        }

        [Authorize]
        [HttpGet("getStudents")]
        [Authorize(Policy = "AdminPolicy")] // Only allow Admins
        public async Task<IActionResult> GetStudents()
        {

            return await _getUsersService.GetStudents();
        }

    }
}
