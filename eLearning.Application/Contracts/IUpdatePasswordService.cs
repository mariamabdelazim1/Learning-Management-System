using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Mvc;

namespace eLearning.Application.Contracts
{
    public interface IUpdatePasswordService
    {
        Task<IActionResult> updatePassword(UpdatePasswordRequest request);
    }
}