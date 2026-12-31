using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tarho.Abstractions;
using Tarho.Abstractions.Models;
using Tarho.CallCenter.Abstractions;
using Tarho.CallCenter.Abstractions.Models;

// Twilio backend demo — the counterpart to Tarho.Samples.WebApi's Asterisk backend, showing
// both server-side pluggable backends behind the same ICallProvider/ICallCenterProvider
// interfaces (see docs/call-provider.md, docs/call-center.md).
//
// Usage:
//   dotnet run -- <partyAPhoneNumber> <partyBPhoneNumber> [--yes]
//
// Real Twilio credentials are read from environment variables — never hardcoded, never
// committed:
//   TARHO_TWILIO_ACCOUNT_SID
//   TARHO_TWILIO_AUTH_TOKEN
//   TARHO_TWILIO_DEFAULT_CALLER_ID   (a number your Twilio account owns/verifies)
//   TARHO_TWILIO_WORKSPACE_SID       (a TaskRouter Workspace SID)

string? accountSid = Environment.GetEnvironmentVariable("TARHO_TWILIO_ACCOUNT_SID");
string? authToken = Environment.GetEnvironmentVariable("TARHO_TWILIO_AUTH_TOKEN");
string? defaultCallerId = Environment.GetEnvironmentVariable("TARHO_TWILIO_DEFAULT_CALLER_ID");
string? workspaceSid = Environment.GetEnvironmentVariable("TARHO_TWILIO_WORKSPACE_SID");

if (string.IsNullOrWhiteSpace(accountSid) ||
    string.IsNullOrWhiteSpace(authToken) ||
    string.IsNullOrWhiteSpace(defaultCallerId) ||
    string.IsNullOrWhiteSpace(workspaceSid))
{
    Console.WriteLine("Missing Twilio credentials. Set these environment variables first:");
    Console.WriteLine("  TARHO_TWILIO_ACCOUNT_SID");
    Console.WriteLine("  TARHO_TWILIO_AUTH_TOKEN");
    Console.WriteLine("  TARHO_TWILIO_DEFAULT_CALLER_ID");
    Console.WriteLine("  TARHO_TWILIO_WORKSPACE_SID");
    return 1;
}

bool confirmed = args.Contains("--yes");
string[] positionalArgs = args.Where(argument => argument != "--yes").ToArray();

if (positionalArgs.Length < 2)
{
    Console.WriteLine("Usage: dotnet run -- <partyAPhoneNumber> <partyBPhoneNumber> [--yes]");
    return 1;
}

string partyAExtension = positionalArgs[0];
string partyBExtension = positionalArgs[1];

var services = new ServiceCollection();

services.AddLogging(logging => logging.AddConsole());

services.AddTarhoTwilio(options =>
{
    options.AccountSid = accountSid;
    options.AuthToken = authToken;
    options.DefaultCallerId = defaultCallerId;
    options.WorkspaceSid = workspaceSid;
})
.UseInMemoryStores()
.AddCallCenter();

using ServiceProvider provider = services.BuildServiceProvider();
using IServiceScope scope = provider.CreateScope();

var callProvider = scope.ServiceProvider.GetRequiredService<ICallProvider>();
var callCenterProvider = scope.ServiceProvider.GetRequiredService<ICallCenterProvider>();

// This actually dials both numbers via Twilio — a real phone call, at the account's cost.
// Never fire it without explicit confirmation.
Console.WriteLine($"About to dial {partyAExtension} and {partyBExtension} into a Twilio conference.");
Console.WriteLine("This places a REAL call and will be billed by Twilio.");

if (!confirmed)
{
    Console.Write("Continue? [y/N] ");
    string? answer = Console.ReadLine();
    confirmed = string.Equals(answer?.Trim(), "y", StringComparison.OrdinalIgnoreCase);
}

if (!confirmed)
{
    Console.WriteLine("Not confirmed — exiting without placing a call.");
    return 0;
}

HoldingBridge queue = await callCenterProvider.CreateQueueAsync(new QueueConfig { Name = "support" });
Console.WriteLine($"Created TaskRouter queue '{queue.QueueName}' ({queue.BridgeId}).");

CallSession session = await callProvider.StartCallSessionAsync(
    new CallParticipant { SipExtension = partyAExtension },
    new CallParticipant { SipExtension = partyBExtension });

Console.WriteLine($"Call session {session.CallSessionId} started — conference '{session.BridgeId}'.");
return 0;
