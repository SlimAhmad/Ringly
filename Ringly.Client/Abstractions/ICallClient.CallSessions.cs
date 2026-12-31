using Ringly.Client.Abstractions.Models;

namespace Ringly.Client.Abstractions;

public partial interface ICallClient
{
    // includeVideo controls whether THIS side offers a video track at all — lets a caller
    // deliberately place an audio-only call even when a video source/sink is registered, useful
    // for isolating whether audio behaves differently with video's extra bandwidth/processing
    // sharing the same call. No effect on a client with no video source/sink registered in the
    // first place (there was never a video track to offer either way).
    //
    // Completes once the other side answers. The CallPlaced event carries the handle straight away,
    // so a call that is still ringing can be cancelled with HangupAsync.
    ValueTask<CallHandle> PlaceCallAsync(string targetExtension, bool includeVideo = true);
    ValueTask AnswerCallAsync(CallHandle handle);
    ValueTask HangupAsync(CallHandle handle);

    // Presses keys during a call, for menus such as "press 1 for sales": 0-9, * and #.
    ValueTask SendDigitsAsync(CallHandle handle, string digits);

    ValueTask MuteAsync();
    ValueTask UnmuteAsync();

    // No-op on an ICallClient with no video source registered — mirrors MuteAsync/UnmuteAsync's
    // own no-op behavior when no audio source is registered (e.g. a platform with no camera/video
    // endpoint wired up).
    ValueTask MuteVideoAsync();
    ValueTask UnmuteVideoAsync();
}
