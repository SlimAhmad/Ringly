namespace Ringly.Client.Blazor;

internal record BrowserPhoneEvent(
    string EventType, string CallId, string RemoteExtension, bool IncludesVideo, string Reason);
