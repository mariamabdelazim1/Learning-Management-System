using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.DTOs.Requests
{
    public class DeleteLectureRequest
    {
        public string CourseName { get; set; }  
        public int WeekNumber { get; set; }
    }
}
