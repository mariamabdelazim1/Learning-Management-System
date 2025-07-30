using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Domain.Entities
{
    public class LeaderboardStudent
    {
        public int LeaderboardStudentId { get; set; }
        public int LeaderboardId { get; set; }

        
        public int StudentId { get; set; }

        public int Position { get; set; }

        // Navigation properties (optional, depending on EF Core configuration)
        public virtual Leaderboard Leaderboard { get; set; }
        public virtual Student Student { get; set; }
    }
}
