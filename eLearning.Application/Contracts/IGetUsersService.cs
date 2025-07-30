using eLearning.Application.DTOs.Requests;
using eLearning.Application.DTOs.Responses;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.Contracts
{
    public interface IGetUsersService
    {
        Task<IActionResult> GetTeachers();
        Task<IActionResult> GetTeacherByUsername(string username);
        Task<IActionResult> GetAdmins();
        Task<IActionResult> GetAdminByUsername(string username);
        Task<IActionResult> GetUserDetails();
        Task<IActionResult> GetStudentByUsername(string username);
        Task<IActionResult> GetStudents();

    }
}
