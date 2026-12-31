using System.ComponentModel;
using Ringly.Client;

namespace Ringly.Samples.BlazorHybrid.ViewServices.Calls;

public sealed class CallViewService : ICallViewService
{
    // Replacing a picture before the last one was shown only queues up work.
    private static readonly TimeSpan timeBetweenPictures = TimeSpan.FromMilliseconds(100);

    private readonly IVideoFramePreviewSource videoPreviewSource;
    private readonly Timer elapsedTimer;
    private DateTime remotePictureDate = DateTime.MinValue;
    private DateTime localPictureDate = DateTime.MinValue;

    public CallViewService(IRinglyPhone phone, IVideoFramePreviewSource videoPreviewSource)
    {
        this.Phone = phone;
        this.videoPreviewSource = videoPreviewSource;
        this.Phone.PropertyChanged += this.OnPhoneChanged;
        this.videoPreviewSource.DecodedFrameReady += this.OnRemoteFrame;
        this.videoPreviewSource.LocalFrameReady += this.OnLocalFrame;

        this.elapsedTimer = new Timer(
            callback: _ => this.OnSecondPassed(),
            state: null,
            dueTime: TimeSpan.FromSeconds(1),
            period: TimeSpan.FromSeconds(1));
    }

    public event Action? StateChanged;

    public IRinglyPhone Phone { get; }
    public string Extension { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string TargetExtension { get; set; } = string.Empty;
    public string? RemoteVideoDataUri { get; private set; }
    public string? LocalVideoDataUri { get; private set; }

    public string ElapsedText =>
        (DateTimeOffset.UtcNow - this.Phone.AnsweredDate)?.ToString(@"mm\:ss") ?? string.Empty;

    // A call that can't be made isn't an exception: the phone says why in ErrorMessage.
    public async ValueTask SignInAsync() =>
        await this.Phone.SignInAsync(this.Extension, this.Password);

    public async ValueTask PlaceAudioCallAsync() =>
        await this.Phone.CallAsync(this.TargetExtension);

    public async ValueTask PlaceVideoCallAsync()
    {
        await RequestCameraAsync();
        await this.Phone.CallAsync(this.TargetExtension, includeVideo: true);
    }

    public async ValueTask AnswerAsync()
    {
        if (this.Phone.IncludesVideo)
        {
            await RequestCameraAsync();
        }

        await this.Phone.AnswerAsync();
    }

    public async ValueTask SwitchCameraAsync() =>
        await this.videoPreviewSource.SwitchCameraAsync();

    public void Dispose()
    {
        this.elapsedTimer.Dispose();
        this.Phone.PropertyChanged -= this.OnPhoneChanged;
        this.videoPreviewSource.DecodedFrameReady -= this.OnRemoteFrame;
        this.videoPreviewSource.LocalFrameReady -= this.OnLocalFrame;
    }

    // Android asks the person on the first video call.
    private static async ValueTask RequestCameraAsync() =>
        await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.Camera>);

    private void OnPhoneChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (!this.Phone.HasCall)
        {
            this.RemoteVideoDataUri = null;
            this.LocalVideoDataUri = null;
        }

        this.StateChanged?.Invoke();
    }

    private void OnSecondPassed()
    {
        if (this.Phone.IsInCall)
        {
            this.StateChanged?.Invoke();
        }
    }

    private void OnRemoteFrame(int width, int height, byte[] bgrSample)
    {
        if (this.Phone.HasCall && DateTime.UtcNow - this.remotePictureDate >= timeBetweenPictures)
        {
            this.remotePictureDate = DateTime.UtcNow;
            this.RemoteVideoDataUri = BuildBitmapDataUri(width, height, bgrSample);
            this.StateChanged?.Invoke();
        }
    }

    private void OnLocalFrame(int width, int height, byte[] bgrSample)
    {
        if (this.Phone.HasCall && DateTime.UtcNow - this.localPictureDate >= timeBetweenPictures)
        {
            this.localPictureDate = DateTime.UtcNow;
            this.LocalVideoDataUri = BuildBitmapDataUri(width, height, bgrSample);
            this.StateChanged?.Invoke();
        }
    }

    private static string BuildBitmapDataUri(int width, int height, byte[] bgrSample) =>
        $"data:image/bmp;base64,{Convert.ToBase64String(Bitmap.Build(width, height, bgrSample))}";
}
