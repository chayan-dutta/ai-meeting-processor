using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIMeetingProcessor.Worker.Domain.Entities;

[Table("meeting_jobs")]
public class MeetingJob
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(255)]
    [Column("original_file_name")]
    public string OriginalFileName { get; set; } = default!;

    [Required]
    [MaxLength(255)]
    [Column("stored_file_name")]
    public string StoredFileName { get; set; } = default!;

    [Required]
    [MaxLength(50)]
    [Column("status")]
    public string Status { get; set; } = default!;

    [Column("summary")]
    public string? Summary { get; set; }

    [Column("error_message")]
    public string? ErrorMessage { get; set; }

    [Column("transcript_path")]
    [MaxLength(500)]
    public string? TranscriptPath { get; set; }

    [Column("summary_path")]
    [MaxLength(500)]
    public string? SummaryPath { get; set; }

    [Required]
    [Column("created_at_utc")]
    public DateTime CreatedAtUtc { get; set; }

    [Column("started_at_utc")]
    public DateTime? StartedAtUtc { get; set; }

    [Column("completed_at_utc")]
    public DateTime? CompletedAtUtc { get; set; }
}

/// <summary>
/// 
/// </summary>
public static class JobStatuses
{
    public const string Uploaded = "Uploaded";
    public const string Queued = "Queued";
    public const string Processing = "Processing";
    public const string Transcribing = "Transcribing";
    public const string GeneratingSummary = "GeneratingSummary";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
}