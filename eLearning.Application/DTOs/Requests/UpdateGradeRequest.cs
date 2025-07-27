using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.DTOs.Requests
{
    public class UpdateGradeRequest
    {
        public string? Grade { get; set; }
        public int EnrollmentPivotId { get; set; }  // Primary key
    }
}
