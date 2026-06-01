using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ApbdLab9.Data;
using ApbdLab9.DTOs;

namespace ApbdLab9.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly UniversityTasksDbContext _context;

    public StudentsController(UniversityTasksDbContext context)
    {
        _context = context;
    }

    [HttpGet("{idStudent:int}/dashboard")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentDashboardDto>> GetDashboard(int idStudent)
    {
        var student = await _context.Students
            .AsNoTracking()
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
            .Include(s => s.Submissions)
                .ThenInclude(sub => sub.Assignment)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.StudentId == idStudent);

        if (student is null)
        {
            return NotFound(new { message = $"Student {idStudent} not found." });
        }

        var dto = new StudentDashboardDto
        {
            StudentId = student.StudentId,
            IndexNumber = student.IndexNumber,
            FullName = student.FullName,
            IsActive = student.IsActive,
            Enrollments = student.Enrollments
                .OrderBy(e => e.Course.Code)
                .Select(e => new DashboardEnrollmentDto
                {
                    CourseId = e.CourseId,
                    CourseCode = e.Course.Code,
                    CourseName = e.Course.Name,
                    Status = e.Status,
                    EnrolledAt = e.EnrolledAt
                })
                .ToList(),
            Submissions = student.Submissions
                .OrderBy(sub => sub.SubmittedAt)
                .Select(sub => new DashboardSubmissionDto
                {
                    SubmissionId = sub.SubmissionId,
                    AssignmentId = sub.AssignmentId,
                    AssignmentTitle = sub.Assignment.Title,
                    Status = sub.Status,
                    Score = sub.Score,
                    SubmittedAt = sub.SubmittedAt
                })
                .ToList()
        };

        return Ok(dto);
    }
}
