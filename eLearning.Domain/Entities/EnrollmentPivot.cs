using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Domain.Entities
{
    public class EnrollmentPivot
    {
        public int EnrollmentPivotId { get; set; }    // Primary key
        public string? Grade { get; set; } = "U";
        public int UserId { get; set; }       // Foreign Key to Student
        public virtual User? user { get; set; }     // Navigation Property
        public int CourseId { get; set; }        // Foreign Key to Course
        public virtual Course Course { get; set; }       // Navigation Property
    }

}
