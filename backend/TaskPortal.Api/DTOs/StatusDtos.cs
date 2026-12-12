using System.ComponentModel.DataAnnotations;

namespace TaskPortal.Api.DTOs;

public class StatusDto
{
    public int StatusId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string ColorHex { get; set; } = "#64748B";
    public bool IsCompletedState { get; set; }
    public int TaskCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateStatusRequest
{
    [Required(ErrorMessage = "Status name is required.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Status name must be between 2 and 50 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "Description cannot exceed 250 characters.")]
    public string? Description { get; set; }

    [Range(0, 1000, ErrorMessage = "Display order must be between 0 and 1000.")]
    public int DisplayOrder { get; set; } = 0;

    [Required(ErrorMessage = "Color hex is required.")]
    [RegularExpression(@"^#[0-9A-Fa-f]{6}$", ErrorMessage = "ColorHex must be a valid 6-digit hex code (e.g., #2563EB).")]
    public string ColorHex { get; set; } = "#64748B";

    public bool IsCompletedState { get; set; } = false;
}

public class UpdateStatusRequest : CreateStatusRequest
{
}
