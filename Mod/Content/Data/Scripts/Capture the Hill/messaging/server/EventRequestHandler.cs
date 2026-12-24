using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    /// <summary>Answers the event history LCD script and the events chat command (requirement 0017).</summary>
    public class EventRequestHandler : OwnerReportRequestHandler<EventReport>
    {
        private const int ChatEventCount = 10;

        private readonly IGameStateAccessorProvider _gameStateAccessor;

        public EventRequestHandler(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateAccessor
        ) : base(apiGatewayProvider, MessageType.GetEventsRequest, MessageType.GetEventReportRequest,
            MessageType.ShowEventReport, "event") {
            _gameStateAccessor = gameStateAccessor;
        }

        // The events are public, so the sender's identity is not needed.
        protected override EventReport BuildChatReport(
            ulong senderPlayerId
        ) {
            return ForLatest(ChatEventCount);
        }

        protected override EventReport BuildReport(
            long identityId
        ) {
            return ForLatest(GameStateAccessor.MaxEvents);
        }

        protected override EventReport CreateUnavailable() {
            return new EventReport { Status = EventReportStatus.Unavailable };
        }

        protected override void SetOwner(
            EventReport report,
            long ownerIdentityId
        ) {
            report.OwnerIdentityId = ownerIdentityId;
        }

        private EventReport ForLatest(
            int count
        ) {
            return _gameStateAccessor.HasLoadFailed
                ? CreateUnavailable()
                : EventReport.ForEvents(_gameStateAccessor.GetEvents(), count);
        }
    }
}