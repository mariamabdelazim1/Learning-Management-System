using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.DTOs.Requests
{
    public class CreateEnrollmentRequest
    {
        public int UserId { get; set; }       // Foreign Key to Student
        public int CourseId { get; set; }        // Foreign Key to Course
    }
}
