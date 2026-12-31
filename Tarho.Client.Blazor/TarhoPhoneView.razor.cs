using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace Tarho.Client.Blazor;

// Hands the phone to its content and draws that again whenever the phone changes, and every second
// during a call so that its duration can be shown.
public partial class TarhoPhoneView : ComponentBase, IDisposable
{
    private Timer? durationTimer;

    [Inject]
    private ITarhoPhone Phone { get; set; } = default!;

    [Parameter, EditorRequired]
    public RenderFragment<ITarhoPhone> ChildContent { get; set; } = default!;

    protected override void OnInitialized()
    {
        this.Phone.PropertyChanged += this.OnPhoneChanged;

        this.durationTimer = new Timer(
            callback: _ => this.OnSecondPassed(),
            state: null,
            dueTime: TimeSpan.FromSeconds(1),
            period: TimeSpan.FromSeconds(1));
    }

    public void Dispose()
    {
        this.Phone.PropertyChanged -= this.OnPhoneChanged;
        this.durationTimer?.Dispose();
    }

    private void OnPhoneChanged(object? sender, PropertyChangedEventArgs eventArgs) =>
        _ = this.InvokeAsync(this.StateHasChanged);

    private void OnSecondPassed()
    {
        if (this.Phone.IsInCall)
        {
            _ = this.InvokeAsync(this.StateHasChanged);
        }
    }
}
