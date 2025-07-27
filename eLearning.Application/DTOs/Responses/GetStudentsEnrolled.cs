using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.DTOs.Responses
{
    public class GetStudentsEnrolled
    {
        public int EnrollmentPivotId { get; set; }  // Primary key
        public string? Grade { get; set; }  // Grade for the student (optional)
        public int UserId { get; set; }  // Foreign Key to Student
        public int CourseId { get; set; }  // Foreign Key to Course
        public string CourseName { get; set; }  // Name of the course 
        public string StudentName { get; set; }  // Name of the student 
    }

}
