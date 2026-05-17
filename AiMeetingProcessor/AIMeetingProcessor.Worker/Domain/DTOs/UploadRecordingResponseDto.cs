namespace AIMeetingProcessor.Worker.Domain.DTOs;

public class UploadRecordingResponseDto
{
    public Guid JobId { get; set; }

    public string Status { get; set; } = default!;
}
