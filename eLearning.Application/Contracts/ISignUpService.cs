using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using eLearning.Application.DTOs.Requests;

namespace eLearning.Application.Contracts
{
    public interface ISignUpService
    {
        Task<IActionResult> SignUpAsync(SignUpRequest request);
    }
}
