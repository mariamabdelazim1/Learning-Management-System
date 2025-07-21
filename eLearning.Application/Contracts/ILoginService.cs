using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Mvc;


namespace eLearning.Application.Contracts
{
    public interface ILoginService
    {
        Task<IActionResult> LoginAsync(LoginRequest request);
    }
}