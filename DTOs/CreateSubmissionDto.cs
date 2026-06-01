using System.ComponentModel.DataAnnotations;

namespace ApbdLab9.DTOs;

public class CreateSubmissionDto
{
    [Range(1, int.MaxValue)]
    public int AssignmentId { get; set; }

    [Range(1, int.MaxValue)]
    public int StudentId { get; set; }

    [Required]
    [StringLength(300, MinimumLength = 1)]
    public string RepositoryUrl { get; set; } = null!;
}
