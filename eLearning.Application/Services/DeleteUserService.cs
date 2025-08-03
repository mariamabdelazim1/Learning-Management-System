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

            // Find the user by username
            var user = await userRepository.GetAsync(u => u.Username == request.Username);

            // If the user does not exist
            if (user == null)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = "User does not exist",
                    declaredType = (object)null,
                    statusCode = 401 // Unauthorized as the user does not exist
                })
                {
                    StatusCode = 401
                };
            }

            // If user exists, delete the user
            await userRepository.DeleteAsync(user); // actually deletes the user
            await _unitOfWork.SaveAsync(); // saves the change to the DB

            // Return the response as required format
            return new OkObjectResult(new
            {
                value = new { },  // You can replace this with any data if required
                message = $"User '{request.Username}' deleted successfully",
                declaredType = (object)null,
                statusCode = 200  // OK status code
            });
        }
    }
}
