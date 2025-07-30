using eLearning.Application.Contracts;
using eLearning.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace eLearning.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LeaderboardController : ControllerBase
    {
        private readonly ILeaderboardService _leaderboardService;

        public LeaderboardController(ILeaderboardService leaderboardService)
        {
            _leaderboardService = leaderboardService;
        }
        [Authorize]
        [HttpGet("getLeaderboard")]

        public async Task<IActionResult> GetLeaderboard()
        {
            return await _leaderboardService.GetLeaderboard();
        }

        [Authorize]
        [HttpPut("resetLeaderboard")]
        [Authorize(Policy = "AdminPolicy")]

        public async Task<IActionResult> ResetLeaderboard()
        {
            return await _leaderboardService.ResetLeaderboard();
        }
    }
}
