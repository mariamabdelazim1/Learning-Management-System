using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.DTOs.Requests
{
    public class CreateCourseRequest
    {
        public string? CourseName { get; set; }
        public string? RelatedDepartment { get; set; }
        public int? UserId { get; set; }
    }
}
