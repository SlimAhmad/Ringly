using Ringly.Client;
using Ringly.Client.Abstractions.Models;
using Ringly.Samples.BlazorHybrid.Brokers.Apis;

namespace Ringly.Samples.BlazorHybrid.ViewServices.Support;

public sealed class SupportViewService : ISupportViewService
{
    private readonly ISupportApiBroker supportApiBroker;
    private readonly IRinglyPhone phone;

    public event Action? StateChanged;

    public string QueueName { get; set; } = string.Empty;
    public string StatusMessage { get; private set; } = string.Empty;
    public string StatusMessageColorClass { get; private set; } = string.Empty;
    public bool IsBusy { get; private set; }

    public SupportViewService(ISupportApiBroker supportApiBroker, IRinglyPhone phone)
    {
        this.supportApiBroker = supportApiBroker;
        this.phone = phone;
    }

    public async ValueTask RequestSupportAsync()
    {
        if (string.IsNullOrWhiteSpace(this.QueueName))
        {
            return;
        }

        this.IsBusy = true;
        this.StatusMessage = "Requesting support...";
        this.StatusMessageColorClass = "text-amber-400";
        this.OnStateChanged();

        try
        {
            // A new extension for every request: the phone signs in as that one instead.
            Guid clientId = Guid.NewGuid();
            SipCredentials credentials = await this.supportApiBroker.PostCredentialsAsync(clientId);

            if (!await this.phone.SignInAsync(credentials.Extension, credentials.Password))
            {
                throw new InvalidOperationException(this.phone.ErrorMessage);
            }

            await this.supportApiBroker.PostSupportRouteAsync(clientId, this.QueueName);

            this.StatusMessage = $"Routed to \"{this.QueueName}\" as {credentials.Extension} — wait for the call.";
            this.StatusMessageColorClass = "text-emerald-400";
        }
        catch (Exception exception)
        {
            this.StatusMessage = $"Support request failed: {exception.Message}";
            this.StatusMessageColorClass = "text-red-400";
        }

        this.IsBusy = false;
        this.OnStateChanged();
    }

    private void OnStateChanged() => this.StateChanged?.Invoke();

    public void Dispose()
    {
    }
}
