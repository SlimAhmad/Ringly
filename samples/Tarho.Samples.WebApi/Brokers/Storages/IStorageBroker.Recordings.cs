using Tarho.Samples.WebApi.Models.Foundations.Recordings;

namespace Tarho.Samples.WebApi.Brokers.Storages;

public partial interface IStorageBroker
{
    ValueTask<Recording> InsertRecordingAsync(Recording recording);
    ValueTask<IQueryable<Recording>> SelectAllRecordingsAsync();
    ValueTask<Recording> SelectRecordingByIdAsync(Guid recordingId);
    ValueTask<Recording?> SelectRecordingByNameAsync(string recordingName);
    ValueTask<Recording> UpdateRecordingAsync(Recording recording);
    ValueTask<Recording> DeleteRecordingAsync(Recording recording);
}
