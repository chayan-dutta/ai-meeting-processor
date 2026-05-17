namespace AIMeetingProcessor.Worker.Domain.DTOs;

/// <summary>
/// DTO for returning a meeting job's transcript.
/// </summary>
public class TranscriptResponseDto
{
    /// <summary>
    /// Gets or sets the meeting job identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the original file name of the recording.
    /// </summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current status of the job.
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the full transcript text.
    /// </summary>
    public string Transcript { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp when the job completed.
    /// </summary>
    public DateTime? CompletedAtUtc { get; set; }
}