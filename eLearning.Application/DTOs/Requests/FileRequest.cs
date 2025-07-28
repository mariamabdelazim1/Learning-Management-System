using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.DTOs.Requests
{
    public class FileRequest
    {
        [FromForm] // Ensure Swagger recognizes this as form data
        public IFormFile File { get; set; }

        [FromForm] // Ensure Swagger recognizes this as form data
        public string FileName { get; set; }

        [FromForm] // Ensure Swagger recognizes this as form data
        public string CourseName { get; set; }

        [FromForm] // Ensure Swagger recognizes this as form data
        public int WeekNumber { get; set; }
    }
}
