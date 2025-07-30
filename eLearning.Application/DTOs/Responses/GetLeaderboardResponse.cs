using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.DTOs.Responses
{
    namespace eLearning.Domain.DTOs
    {
        public class GetLeaderboardResponse
        {
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public int Position { get; set; }

            // Optional: Add a FullName property if you want to combine FirstName and LastName
            public string FullName => $"{FirstName} {LastName}".Trim();
        }
    }
}
