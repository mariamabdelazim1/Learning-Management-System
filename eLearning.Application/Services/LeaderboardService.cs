using eLearning.Application.Contracts;
using eLearning.Application.DTOs.Responses;
using eLearning.Application.DTOs.Responses.eLearning.Domain.DTOs;
using eLearning.Domain.Entities;
using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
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
            try
            {
                // Get leaderboard data for global leaderboard (LeaderboardId == 1)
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
                    .ToListAsync();

                return new ObjectResult(new
                {
                    value = leaderboardData,
                    message = "Leaderboard data retrieved successfully.",
                    declaredType = (object)null,
                    statusCode = 200
                })
                { StatusCode = 200 };
            }
            catch (Exception ex)
            {
                return new ObjectResult(new
                {
                    value = new { },
                    message = $"Error retrieving leaderboard: {ex.Message}",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }
        }

        public async Task<IActionResult> ResetLeaderboard()
        {
            using var transaction = await _unitOfWork.GetDbContext().Database.BeginTransactionAsync();
            try
            {
                // Clear all existing entries for the global leaderboard (LeaderboardId = 1)
                var existingLeaderboardStudents = await _unitOfWork.GetDbContext().Set<LeaderboardStudent>()
                    .Where(ls => ls.LeaderboardId == 1)
                    .ToListAsync();

                if (existingLeaderboardStudents.Any())
                {
                    _unitOfWork.GetDbContext().Set<LeaderboardStudent>().RemoveRange(existingLeaderboardStudents);
                    await _unitOfWork.SaveAsync();
                    Console.WriteLine("Leaderboard reset successfully. All entries removed.");
                }
                else
                {
                    Console.WriteLine("No entries found to reset in the leaderboard.");
                }

                // Commit the transaction
                await transaction.CommitAsync();

                return new ObjectResult(new
                {
                    value = new { },
                    message = "Leaderboard has been reset successfully.",
                    declaredType = (object)null,
                    statusCode = 200
                })
                { StatusCode = 200 };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"Error resetting leaderboard: {ex.Message}");
                return new ObjectResult(new
                {
                    value = new { },
                    message = "Error resetting leaderboard.",
                    declaredType = (object)null,
                    statusCode = 400
                })
                { StatusCode = 400 };
            }
        }
    }
}
