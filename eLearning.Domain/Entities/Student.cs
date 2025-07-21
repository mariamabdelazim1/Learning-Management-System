using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Domain.Entities
{
    public class Student : User
    {
        public int Level { get; set; }

        // Foreign key to Leaderboard
        public int? LeaderboardId { get; set; }

        // Navigation property to the related Leaderboard
        public virtual Leaderboard? Leaderboard { get; set; }
    }
}
