namespace Ringly.Samples.BlazorWebAssembly;

public partial class App
{
    private static readonly string[] keys = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#"];

    private string extension = string.Empty;
    private string password = string.Empty;
    private string target = string.Empty;

    private Task SignInAsync() =>
        this.Phone.SignInAsync(this.extension, this.password).AsTask();

    private Task SignOutAsync() =>
        this.Phone.SignOutAsync().AsTask();

    private Task CallAsync(bool includeVideo) =>
        this.Phone.CallAsync(this.target, includeVideo).AsTask();

    private Task AnswerAsync() =>
        this.Phone.AnswerAsync().AsTask();

    private Task HangUpAsync() =>
        this.Phone.HangUpAsync().AsTask();

    private Task SwitchMuteAsync() =>
        this.Phone.SetMutedAsync(!this.Phone.IsMuted).AsTask();

    private Task SwitchVideoAsync() =>
        this.Phone.SetVideoMutedAsync(!this.Phone.IsVideoMuted).AsTask();

    private Task SendKeyAsync(string key) =>
        this.Phone.SendDigitsAsync(key).AsTask();
}
