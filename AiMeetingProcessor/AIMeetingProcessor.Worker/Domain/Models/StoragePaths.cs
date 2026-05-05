namespace AIMeetingProcessor.Worker.Domain.Models;

/// <summary>
/// Represents configured storage locations used during processing.
/// </summary>
public class StoragePaths
{
    /// <summary>
    /// Gets or sets the path where original recordings are stored.
    /// </summary>
    public string Recordings { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the path used for files currently being processed.
    /// </summary>
    public string Processing { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the path where final output files are written.
    /// </summary>
    public string Output { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the path for temporary files used during processing.
    /// </summary>
    public string Temp { get; set; } = string.Empty;
}