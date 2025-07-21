using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using eLearning.Application.Contracts;
using eLearning.Domain.Entities;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Mvc;
using eLearning.Application.DTOs.Requests;
namespace eLearning.Application.Services
{
    public class DeleteUserService : IDeleteUserService
    {
        private readonly IUnitOfWork _unitOfWork;
        public DeleteUserService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public async Task<IActionResult> DeleteUser(DeleteUserRequest request)
        {
            var userRepository = _unitOfWork.GetRepository<User>();

            var user = await userRepository.GetAsync(u => u.Username == request.Username);

            if (user == null)
                return new UnauthorizedObjectResult("User does not exist");

            await userRepository.DeleteAsync(user); // actually deletes the user
            await _unitOfWork.SaveAsync(); // saves the change to the DB

            return new OkObjectResult($"User '{request.Username}' deleted successfully");

        }
    }
}
