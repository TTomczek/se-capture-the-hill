using System;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    /// <summary>
    /// Answers a report's chat command and LCD script. An LCD request carries the identity of the grid owner;
    /// everyone who can see the panel may see the report.
    /// </summary>
    public abstract class OwnerReportRequestHandler<TReport> : IMessageHandler where TReport : class, IOwnerReport
    {
        private readonly MessageType _chatRequestType;
        private readonly MessageType _panelRequestType;
        private readonly MessageType _panelResponseType;
        private readonly string _subject;

        protected IApiGatewayProvider ApiGatewayProvider { get; private set; }

        protected OwnerReportRequestHandler(
            IApiGatewayProvider apiGatewayProvider,
            MessageType chatRequestType,
            MessageType panelRequestType,
            MessageType panelResponseType,
            string subject
        ) {
            ApiGatewayProvider = apiGatewayProvider;
            _chatRequestType = chatRequestType;
            _panelRequestType = panelRequestType;
            _panelResponseType = panelResponseType;
            _subject = subject;
        }

        public bool IsResponsibleFor(
            MessageType type
        ) {
            return type == _chatRequestType || type == _panelRequestType;
        }

        public void HandleMessage(
            IApiGatewayProvider apiGatewayProvider,
            CthMessage message,
            ulong senderPlayerId
        ) {
            try
            {
                if (message.Type == _chatRequestType)
                {
                    ReplyToChat(senderPlayerId);
                }
                else
                {
                    ReplyToPanel(message.Data, senderPlayerId);
                }
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error handling {_subject} request from {senderPlayerId}: {ex}");
            }
        }

        protected abstract TReport BuildReport(
            long identityId
        );

        protected abstract TReport CreateUnavailable();

        protected abstract void SetOwner(
            TReport report,
            long ownerIdentityId
        );

        protected virtual TReport BuildChatReport(
            ulong senderPlayerId
        ) {
            var identityId = ApiGatewayProvider.TryGetIdentityId(senderPlayerId);
            if (identityId == 0)
            {
                CthLogger.Warning($"No identity found for {_subject} command of {senderPlayerId}.");
                return CreateUnavailable();
            }

            return BuildReport(identityId);
        }

        private void ReplyToChat(
            ulong senderPlayerId
        ) {
            TReport report;
            try
            {
                report = BuildChatReport(senderPlayerId);
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error collecting the {_subject} report for {senderPlayerId}: {ex}");
                report = CreateUnavailable();
            }

            var text = "\n" + string.Join("\n", report.GetDisplayRows().ToArray());
            ApiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                new CthMessage(MessageType.ShowMessageToPlayer, text), senderPlayerId);
            CthLogger.Info($"Sent {_subject} chat reply to {senderPlayerId}.");
        }

        private void ReplyToPanel(
            string data,
            ulong senderPlayerId
        ) {
            long ownerIdentityId;
            if (!long.TryParse(data, out ownerIdentityId))
            {
                CthLogger.Warning($"Ignoring {_subject} request from {senderPlayerId}: invalid owner id '{data}'.");
                return;
            }

            TReport report;
            try
            {
                report = BuildReport(ownerIdentityId);
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error collecting the {_subject} report of owner {ownerIdentityId}: {ex}");
                report = CreateUnavailable();
            }

            SetOwner(report, ownerIdentityId);
            var payload = Convert.ToBase64String(ApiGatewayProvider.SerializeToBinary(report));
            ApiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                new CthMessage(_panelResponseType, payload), senderPlayerId);
            CthLogger.Debug($"Sent {_subject} report of owner {ownerIdentityId} to {senderPlayerId}.");
        }
    }
}