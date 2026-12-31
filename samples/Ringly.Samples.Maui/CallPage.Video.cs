namespace Ringly.Samples.Maui;

// Everything a video call adds to the page.
public partial class CallPage
{
    // Replacing a picture before the last one was shown makes MAUI drop both.
    private static readonly TimeSpan timeBetweenPictures = TimeSpan.FromMilliseconds(100);

#if WINDOWS
    private void ConnectVideo(IServiceProvider services)
    {
        var video = services.GetRequiredService<Platforms.Windows.CustomWindowsVideoEndPoint>();
        video.AttachCameraView(this.LocalCameraView);
        video.DecodedFrameReady += this.ShowFramesIn(this.RemoteVideoImage);
        this.SwitchCameraButton.IsVisible = false;
    }

    private void OnSwitchCameraClicked(object? sender, EventArgs eventArgs)
    {
    }
#elif ANDROID
    private Platforms.Android.IAndroidVideoCaptureEndPoint? video;

    private void ConnectVideo(IServiceProvider services)
    {
        this.video = services.GetRequiredService<Platforms.Android.IAndroidVideoCaptureEndPoint>();
        this.video.AttachCameraView(this.LocalCameraView);
        this.video.DecodedFrameReady += this.ShowFramesIn(this.RemoteVideoImage);
        this.video.LocalFrameReady += this.ShowFramesIn(this.LocalVideoImage);
    }

    private async void OnSwitchCameraClicked(object? sender, EventArgs eventArgs) =>
        await this.video!.SwitchCameraAsync();
#else
    private void ConnectVideo(IServiceProvider services) =>
        this.SwitchCameraButton.IsVisible = false;

    private void OnSwitchCameraClicked(object? sender, EventArgs eventArgs)
    {
    }
#endif

    private static async Task RequestCameraAsync() =>
        await Permissions.RequestAsync<Permissions.Camera>();

    private void ShowVideo()
    {
#if ANDROID
        this.SwitchCameraButton.IsVisible = this.phone.IncludesVideo;
#endif
        this.LocalCameraView.IsVisible = OperatingSystem.IsWindows() && !this.phone.IsVideoMuted;
        this.LocalVideoImage.IsVisible = !this.phone.IsVideoMuted;

        if (!this.phone.HasCall)
        {
            this.RemoteVideoImage.IsVisible = false;
            this.RemoteVideoImage.Source = null;
            this.LocalVideoImage.Source = null;
        }
    }

    // Frames arrive on a background thread, more often than a page can show them.
    private Action<int, int, byte[]> ShowFramesIn(Image image)
    {
        DateTime lastShown = DateTime.MinValue;

        return (width, height, bgrSample) =>
        {
            if (DateTime.UtcNow - lastShown < timeBetweenPictures)
            {
                return;
            }

            lastShown = DateTime.UtcNow;
            byte[] bitmap = Bitmap.Build(width, height, bgrSample);

            this.Dispatcher.Dispatch(() =>
            {
                if (this.phone.IncludesVideo)
                {
                    image.Source = ImageSource.FromStream(() => new MemoryStream(bitmap));
                    image.IsVisible = true;
                }
            });
        };
    }
}
