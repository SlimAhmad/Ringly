using Tarho.AiAgent.Abstractions.Models;

namespace Tarho.AiAgent.Abstractions;

public interface IAiVoiceAgentProvider
{
    ValueTask<AiAgentSession> StartAiSessionAsync(string channelId, AiAgentConfig config);
    ValueTask EndAiSessionAsync(Guid aiSessionId);

    // Hands off into the existing queue infrastructure (ICallCenterProvider.CreateQueueAsync) —
    // no separate escalation plumbing, per §11.
    ValueTask EscalateToHumanAsync(Guid aiSessionId, string queueName);

    IObservable<TranscriptEvent> StreamTranscriptEvents();
}
