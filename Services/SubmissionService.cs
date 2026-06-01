using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ApbdLab9.Data;
using ApbdLab9.DTOs;
using ApbdLab9.Models;

namespace ApbdLab9.Services;

public enum CreateSubmissionStatus
{
    Created,
    StudentNotFound,
    AssignmentNotFound,
    StudentInactive,
    AssignmentNotPublished,
    StudentNotEnrolled,
    AlreadySubmitted,
    InvalidRepositoryUrl
}

public enum GradeSubmissionStatus
{
    Graded,
    SubmissionNotFound,
    ScoreBelowZero,
    ScoreAboveMaxPoints
}

public enum DeleteSubmissionStatus
{
    Deleted,
    SubmissionNotFound,
    AlreadyGraded
}

public record CreateSubmissionResult(CreateSubmissionStatus Status, SubmissionDto? Submission);

public record GradeSubmissionResult(GradeSubmissionStatus Status, SubmissionDto? Submission);

public interface ISubmissionService
{
    Task<SubmissionDto?> GetByIdAsync(int idSubmission);
    Task<CreateSubmissionResult> CreateAsync(CreateSubmissionDto dto);
    Task<GradeSubmissionResult> GradeAsync(int idSubmission, GradeSubmissionDto dto);
    Task<DeleteSubmissionStatus> DeleteAsync(int idSubmission);
}

public class SubmissionService : ISubmissionService
{
    private readonly UniversityTasksDbContext _context;

    public SubmissionService(UniversityTasksDbContext context)
    {
        _context = context;
    }

    public Task<SubmissionDto?> GetByIdAsync(int idSubmission)
    {
        return _context.Submissions
            .AsNoTracking()
            .Where(s => s.SubmissionId == idSubmission)
            .Select(s => new SubmissionDto
            {
                SubmissionId = s.SubmissionId,
                StudentId = s.StudentId,
                StudentIndexNumber = s.Student.IndexNumber,
                StudentFullName = s.Student.FirstName + " " + s.Student.LastName,
                AssignmentId = s.AssignmentId,
                AssignmentTitle = s.Assignment.Title,
                RepositoryUrl = s.RepositoryUrl,
                Status = s.Status,
                Score = s.Score,
                Feedback = s.Feedback,
                SubmittedAt = s.SubmittedAt
            })
            .FirstOrDefaultAsync();
    }

    public async Task<CreateSubmissionResult> CreateAsync(CreateSubmissionDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl) ||
            !dto.RepositoryUrl.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return new CreateSubmissionResult(CreateSubmissionStatus.InvalidRepositoryUrl, null);
        }

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == dto.StudentId);
        if (student is null)
        {
            return new CreateSubmissionResult(CreateSubmissionStatus.StudentNotFound, null);
        }

        if (!student.IsActive)
        {
            return new CreateSubmissionResult(CreateSubmissionStatus.StudentInactive, null);
        }

        var assignment = await _context.Assignments
            .FirstOrDefaultAsync(a => a.AssignmentId == dto.AssignmentId);
        if (assignment is null)
        {
            return new CreateSubmissionResult(CreateSubmissionStatus.AssignmentNotFound, null);
        }

        if (!assignment.IsPublished)
        {
            return new CreateSubmissionResult(CreateSubmissionStatus.AssignmentNotPublished, null);
        }

        var isEnrolled = await _context.Enrollments.AnyAsync(e =>
            e.StudentId == dto.StudentId &&
            e.CourseId == assignment.CourseId &&
            (e.Status == "Active" || e.Status == "Completed"));
        if (!isEnrolled)
        {
            return new CreateSubmissionResult(CreateSubmissionStatus.StudentNotEnrolled, null);
        }

        var alreadySubmitted = await _context.Submissions.AnyAsync(s =>
            s.AssignmentId == dto.AssignmentId && s.StudentId == dto.StudentId);
        if (alreadySubmitted)
        {
            return new CreateSubmissionResult(CreateSubmissionStatus.AlreadySubmitted, null);
        }

        var now = DateTime.Now;
        var submission = new Submission
        {
            AssignmentId = dto.AssignmentId,
            StudentId = dto.StudentId,
            RepositoryUrl = dto.RepositoryUrl.Trim(),
            SubmittedAt = now,
            Score = null,
            Feedback = null,
            Status = now > assignment.DueDate ? "Late" : "Submitted"
        };

        _context.Submissions.Add(submission);
        await _context.SaveChangesAsync();

        var created = await GetByIdAsync(submission.SubmissionId);
        return new CreateSubmissionResult(CreateSubmissionStatus.Created, created);
    }

    public async Task<GradeSubmissionResult> GradeAsync(int idSubmission, GradeSubmissionDto dto)
    {
        if (dto.Score < 0)
        {
            return new GradeSubmissionResult(GradeSubmissionStatus.ScoreBelowZero, null);
        }

        var submission = await _context.Submissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);
        if (submission is null)
        {
            return new GradeSubmissionResult(GradeSubmissionStatus.SubmissionNotFound, null);
        }

        if (dto.Score > submission.Assignment.MaxPoints)
        {
            return new GradeSubmissionResult(GradeSubmissionStatus.ScoreAboveMaxPoints, null);
        }

        submission.Score = dto.Score;
        submission.Feedback = dto.Feedback;
        submission.Status = "Graded";

        await _context.SaveChangesAsync();

        var graded = await GetByIdAsync(submission.SubmissionId);
        return new GradeSubmissionResult(GradeSubmissionStatus.Graded, graded);
    }

    public async Task<DeleteSubmissionStatus> DeleteAsync(int idSubmission)
    {
        var submission = await _context.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);
        if (submission is null)
        {
            return DeleteSubmissionStatus.SubmissionNotFound;
        }

        if (submission.Status == "Graded")
        {
            return DeleteSubmissionStatus.AlreadyGraded;
        }

        _context.Submissions.Remove(submission);
        await _context.SaveChangesAsync();
        return DeleteSubmissionStatus.Deleted;
    }
}
