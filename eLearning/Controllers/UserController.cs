using Microsoft.AspNetCore.Mvc;
using eLearning.Domain.Entities;
using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Identity;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using eLearning.Application.Services;
using eLearning.Application.Contracts;

namespace eLearning.API.Controllers
{
    
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly ILoginService _loginService;
        private readonly ISignUpService _signUpService;

        public UserController(ILoginService loginService, ISignUpService signUpService)
        {
            _loginService = loginService;
            _signUpService = signUpService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // Delegate the login logic to the LoginService
            return await _loginService.LoginAsync(request);
        }

        [HttpPost("signup")]
        public async Task<IActionResult> SignUp([FromBody] SignUpRequest request)
        {
            // Delegate the sign-up logic to the SignUpService
            return await _signUpService.SignUpAsync(request);
        }
    }
}
