namespace AIMeetingProcessor.Worker.Domain.Interfaces;

public interface IPipelineOrchestrator
{
    Task ProcessFromRecordingAsync(string mp4Path, CancellationToken cancellationToken);

    Task ProcessFromAudioAsync(string audioPath, CancellationToken cancellationToken);

    Task ProcessFromTranscriptAsync(string transcriptPath, CancellationToken cancellationToken);
}