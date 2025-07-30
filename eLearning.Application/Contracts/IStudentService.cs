using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.Contracts
{
    public interface IStudentService
    {
         Task<IActionResult> SubmitAssignment(FileRequest file);

        Task<IActionResult> GetSubmittedAssignment( int courseId, int weekNumber);

        Task<IActionResult> SubmitQuiz(FileRequest file);
        Task<IActionResult> GetSubmittedQuiz(int courseId, int weekNumber);

         Task<IActionResult> DeleteSubmittedAsmnt(DeleteLectureRequest request);
    }
}
