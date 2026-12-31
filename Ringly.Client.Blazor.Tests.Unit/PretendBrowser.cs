using System.Text.Json;
using Microsoft.JSInterop;

namespace Ringly.Client.Blazor.Tests.Unit;

// Stands in for the page: hands out the module and the phone, and remembers what was asked of them.
internal sealed class PretendBrowser : IJSRuntime, IJSObjectReference
{
    public List<(string Method, object?[] Arguments)> Calls { get; } = [];
    public Dictionary<string, Func<object?>> Answers { get; } = [];

    public string OptionsJson =>
        JsonSerializer.Serialize(this.Calls.Single(call => call.Method == "createPhone").Arguments[1]);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        this.InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(
        string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        this.Calls.Add((identifier, args ?? []));

        object? answer = this.Answers.TryGetValue(identifier, out Func<object?>? getAnswer)
            ? getAnswer()
            : identifier is "import" or "createPhone" ? this : null;

        return ValueTask.FromResult((TValue)answer!);
    }

    public ValueTask DisposeAsync() =>
        ValueTask.CompletedTask;
}
