using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using ApbdLab9.DTOs;
using ApbdLab9.Services;

namespace ApbdLab9.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController : ControllerBase
{
    private readonly ISubmissionService _submissionService;

    public SubmissionsController(ISubmissionService submissionService)
    {
        _submissionService = submissionService;
    }

    [HttpGet("{idSubmission:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int idSubmission)
    {
        var dto = await _submissionService.GetByIdAsync(idSubmission);
        if (dto is null)
        {
            return NotFound(new { message = $"Submission {idSubmission} not found." });
        }

        return Ok(dto);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateSubmissionDto dto)
    {
        var result = await _submissionService.CreateAsync(dto);

        return result.Status switch
        {
            CreateSubmissionStatus.Created =>
                CreatedAtAction(nameof(GetById), new { idSubmission = result.Submission!.SubmissionId }, result.Submission),
            CreateSubmissionStatus.StudentNotFound =>
                NotFound(new { message = $"Student {dto.StudentId} not found." }),
            CreateSubmissionStatus.AssignmentNotFound =>
                NotFound(new { message = $"Assignment {dto.AssignmentId} not found." }),
            CreateSubmissionStatus.StudentInactive =>
                BadRequest(new { message = "Student is not active." }),
            CreateSubmissionStatus.AssignmentNotPublished =>
                BadRequest(new { message = "Assignment is not published." }),
            CreateSubmissionStatus.StudentNotEnrolled =>
                BadRequest(new { message = "Student is not enrolled (Active/Completed) in the course that owns this assignment." }),
            CreateSubmissionStatus.AlreadySubmitted =>
                Conflict(new { message = "This student has already submitted this assignment." }),
            CreateSubmissionStatus.InvalidRepositoryUrl =>
                BadRequest(new { message = "RepositoryUrl must not be blank and must start with https://." }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpPut("{idSubmission:int}/grade")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Grade(int idSubmission, [FromBody] GradeSubmissionDto dto)
    {
        var result = await _submissionService.GradeAsync(idSubmission, dto);

        return result.Status switch
        {
            GradeSubmissionStatus.Graded => Ok(result.Submission),
            GradeSubmissionStatus.SubmissionNotFound =>
                NotFound(new { message = $"Submission {idSubmission} not found." }),
            GradeSubmissionStatus.ScoreBelowZero =>
                BadRequest(new { message = "Score cannot be lower than 0." }),
            GradeSubmissionStatus.ScoreAboveMaxPoints =>
                BadRequest(new { message = "Score cannot be higher than the assignment's MaxPoints." }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpDelete("{idSubmission:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int idSubmission)
    {
        var status = await _submissionService.DeleteAsync(idSubmission);

        return status switch
        {
            DeleteSubmissionStatus.Deleted => NoContent(),
            DeleteSubmissionStatus.SubmissionNotFound =>
                NotFound(new { message = $"Submission {idSubmission} not found." }),
            DeleteSubmissionStatus.AlreadyGraded =>
                BadRequest(new { message = "A graded submission cannot be deleted." }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}
