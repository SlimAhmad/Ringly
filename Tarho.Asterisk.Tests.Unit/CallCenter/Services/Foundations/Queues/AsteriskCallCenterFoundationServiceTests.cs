using System.Linq.Expressions;
using Moq;
using Tarho.Abstractions.Models;
using Tarho.Asterisk.Brokers;
using Tarho.Asterisk.Models;
using Tarho.CallCenter.Abstractions;
using Tarho.CallCenter.Abstractions.Models;
using Tarho.CallCenter.Asterisk.Services.Foundations.Queues;
using Tynamix.ObjectFiller;
using Xeptions;

namespace Tarho.CallCenter.Asterisk.Tests.Unit.Services.Foundations.Queues;

public partial class AsteriskCallCenterFoundationServiceTests
{
    private readonly Mock<IAsteriskBroker> asteriskBrokerMock;
    private readonly Mock<IQueueRegistry> queueRegistryMock;
    private readonly Mock<ILoggingBroker> loggingBrokerMock;
    private readonly AsteriskCallCenterFoundationService asteriskCallCenterFoundationService;

    public AsteriskCallCenterFoundationServiceTests()
    {
        this.asteriskBrokerMock = new Mock<IAsteriskBroker>();
        this.queueRegistryMock = new Mock<IQueueRegistry>();
        this.loggingBrokerMock = new Mock<ILoggingBroker>();

        this.asteriskCallCenterFoundationService = new AsteriskCallCenterFoundationService(
            asteriskBroker: this.asteriskBrokerMock.Object,
            queueRegistry: this.queueRegistryMock.Object,
            loggingBroker: this.loggingBrokerMock.Object);
    }

    private static Expression<Func<Xeption, bool>> SameExceptionAs(Xeption expectedException) =>
        actualException => actualException.SameExceptionAs(expectedException);

    private static string GetRandomString() =>
        new MnemonicString(wordCount: 3).GetValue();

    private static QueueConfig CreateRandomQueueConfig() =>
        CreateQueueConfigFiller().Create();

    private static Filler<QueueConfig> CreateQueueConfigFiller()
    {
        var filler = new Filler<QueueConfig>();
        filler.Setup();

        return filler;
    }

    private static Bridge CreateRandomBridge() =>
        CreateBridgeFiller().Create();

    private static Filler<Bridge> CreateBridgeFiller()
    {
        var filler = new Filler<Bridge>();
        filler.Setup();

        return filler;
    }

    private static ClaimResult CreateRandomClaimResult() =>
        CreateClaimResultFiller().Create();

    private static Filler<ClaimResult> CreateClaimResultFiller()
    {
        var filler = new Filler<ClaimResult>();
        filler.Setup();

        return filler;
    }

    private static LiveRecording CreateRandomLiveRecording() =>
        CreateLiveRecordingFiller().Create();

    private static Filler<LiveRecording> CreateLiveRecordingFiller()
    {
        var filler = new Filler<LiveRecording>();
        filler.Setup();

        return filler;
    }
}
