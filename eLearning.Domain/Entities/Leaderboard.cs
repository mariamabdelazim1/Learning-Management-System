using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Domain.Entities
{
    public class Leaderboard
    {
        public int LeaderboardId { get; set; }  // Primary key of Leaderboard
        public int Position { get; set; }  // Position in the leaderboard

        // Navigation property: One leaderboard has many students
        public virtual ICollection<Student> Students { get; set; } = new List<Student>();  
    }

}
