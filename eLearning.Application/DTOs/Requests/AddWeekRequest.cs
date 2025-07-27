using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.DTOs.Requests
{
    public class AddWeekRequest
    {
        public int WeekNumber { get; set; }    // Week number in the course
        public int CourseId { get; set; }
        public int UserId { get; set; }      // Foreign Key to Teacher
    }
}
