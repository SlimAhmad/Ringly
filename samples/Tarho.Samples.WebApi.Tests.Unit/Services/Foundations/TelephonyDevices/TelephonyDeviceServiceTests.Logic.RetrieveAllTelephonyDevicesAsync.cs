using FluentAssertions;
using Moq;
using Tarho.Samples.WebApi.Models.Foundations.TelephonyDevices;

namespace Tarho.Samples.WebApi.Tests.Unit.Services.Foundations.TelephonyDevices;

public partial class TelephonyDeviceServiceTests
{
    [Fact]
    public async Task ShouldRetrieveAllTelephonyDevicesAsync()
    {
        // given
        IQueryable<TelephonyDevice> storageTelephonyDevices = CreateRandomTelephonyDevices();
        IQueryable<TelephonyDevice> expectedTelephonyDevices = storageTelephonyDevices;

        this.storageBrokerMock.Setup(broker =>
            broker.SelectAllTelephonyDevicesAsync())
                .ReturnsAsync(storageTelephonyDevices);

        // when
        IQueryable<TelephonyDevice> actualTelephonyDevices =
            await this.telephonyDeviceService.RetrieveAllTelephonyDevicesAsync();

        // then
        actualTelephonyDevices.Should().BeEquivalentTo(expectedTelephonyDevices);

        this.storageBrokerMock.Verify(broker =>
            broker.SelectAllTelephonyDevicesAsync(),
                Times.Once);

        this.storageBrokerMock.VerifyNoOtherCalls();
        this.loggingBrokerMock.VerifyNoOtherCalls();
    }
}
