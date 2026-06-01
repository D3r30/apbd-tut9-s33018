using System.ComponentModel.DataAnnotations;

namespace ApbdLab9.DTOs;

public class GradeSubmissionDto
{
    public int Score { get; set; }

    [StringLength(1000)]
    public string? Feedback { get; set; }
}
