using AIMeetingProcessor.Worker.Domain.Entities;

namespace AIMeetingProcessor.Worker.Infrastructure.DbRepositories;

public interface IMeetingJobRepository
{
    Task AddAsync(MeetingJob job);

    Task<MeetingJob?> GetByIdAsync(Guid id);

    Task<MeetingJob?> GetByStoredFileNameAsync(string storedFileName);

    Task UpdateAsync(MeetingJob job);

    Task SaveChangesAsync();
}