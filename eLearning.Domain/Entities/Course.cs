using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Domain.Entities
{
    public class Course
    {
        public int CourseId { get; set; }     
        public string CourseName { get; set; }
        public string RelatedDepartment { get; set; }
        public int UserId { get; set; }      //teacher id 

        public virtual User user { get; set; }    // Navigation Property to Teacher
        public virtual ICollection<EnrollmentPivot>? Enrollments { get; set; }  // Navigation Property to Enrollment
        public virtual ICollection<Week> Weeks { get; set; }             // Navigation Property to Week
    }

}
