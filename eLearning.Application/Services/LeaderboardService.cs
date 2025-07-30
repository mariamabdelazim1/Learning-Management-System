using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Responses;
using eLearning.Application.DTOs.Responses.eLearning.Domain.DTOs;
using eLearning.Domain.Entities;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.Services
{
    public class LeaderboardService : ILeaderboardService
    {
        private readonly IUnitOfWork _unitOfWork;

        public LeaderboardService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IActionResult> GetLeaderboard()
        {
            var leaderboardData = await _unitOfWork.GetDbContext().Set<LeaderboardStudent>()
                .Where(ls => ls.LeaderboardId == 1) // Global leaderboard
                .Join(
                    _unitOfWork.GetDbContext().Set<Student>(),
                    ls => ls.StudentId,
                    s => s.UserId,
                    (ls, s) => new { ls.Position, s.FirstName, s.LastName })
                .OrderBy(x => x.Position)
                .Select(x => new GetLeaderboardResponse
                {
                    FirstName = x.FirstName,
                    LastName = x.LastName,
                    Position = x.Position
                })
                .ToListAsync(); // This should now work with the using directive

            return new OkObjectResult(leaderboardData);
        }
    }
}
