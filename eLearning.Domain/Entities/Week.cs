using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Domain.Entities
{
    public class Week
    {
        public int WeekId { get; set; }         // Primary key

        public int WeekNumber { get; set; }    // Week number in the course
        public string? Lecture { get; set; }
        public string? Assignment { get; set; }
        public string? Quiz { get; set; }

        public int CourseId { get; set; }       // Foreign Key to Course
        public virtual Course Course { get; set; }      // Navigation Property to Course
        public int UserId { get; set; }      // Foreign Key to Teacher
        public User user { get; set; }    // Navigation Property to Teacher
    }

}
