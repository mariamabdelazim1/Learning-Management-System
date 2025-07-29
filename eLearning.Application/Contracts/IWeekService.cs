using eLearning.Application.DTOs.Requests;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Application.Contracts
{
    public interface IWeekService
    {
        Task<IActionResult> AddWeek(AddWeekRequest request);
        Task<IActionResult> UploadLecture(FileRequest file);
        Task<IActionResult> UploadAssignment(FileRequest file);

        Task<IActionResult> UploadQuiz(FileRequest file);
        Task<IActionResult> GetLecture(string courseName, int weekNumber);

         Task<IActionResult> GetAsmnt(string courseName, int weekNumber);

        Task<IActionResult> GetQuiz(string courseName, int weekNumber);

        Task<IActionResult> DeleteLecture(DeleteLectureRequest request);
        Task<IActionResult> DeleteAsmnt(DeleteLectureRequest request);

        Task<IActionResult> DeleteQuiz(DeleteLectureRequest request);

        Task<IActionResult> GetAllSubmittedAssignments(int courseId, int weekNumber);

        Task<IActionResult> GetAllSubmittedQuiz(int courseId, int weekNumber);



    }
}
