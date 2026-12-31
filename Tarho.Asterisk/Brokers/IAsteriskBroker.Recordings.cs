using Tarho.Abstractions.Models;
using Tarho.Asterisk.Models;

namespace Tarho.Asterisk.Brokers;

public partial interface IAsteriskBroker
{
    ValueTask<LiveRecording> InsertRecordingAsync(string bridgeId, string recordingName, string format);
    IObservable<RecordingFinishedEvent> StreamRecordingFinishedEvents();
    ValueTask PauseRecordingAsync(string recordingName);
    ValueTask UnpauseRecordingAsync(string recordingName);
    ValueTask StopRecordingAsync(string recordingName);
    ValueTask CancelRecordingAsync(string recordingName);
    ValueTask DeleteStoredRecordingAsync(string recordingName);
    ValueTask CopyStoredRecordingAsync(string recordingName, string destinationName);
}
