namespace AIMeetingProcessor.Worker.Domain.DTOs;

public class MeetingJobResponseDto
{
    public Guid Id { get; set; }

    public string OriginalFileName { get; set; } = default!;

    public string Status { get; set; } = default!;

    public string? Summary { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }
}
