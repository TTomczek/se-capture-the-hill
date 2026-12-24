using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.commands;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.client;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.progress;
using VRage.Game;
using VRage.Game.Components;
using MyAPIGateway = Sandbox.ModAPI.MyAPIGateway;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.session.client
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class CthClientSession : MySessionComponentBase
    {
        private bool _isClient;
        private readonly IApiGatewayProvider _apiGatewayProvider = StaticApiProvider.ApiGatewayProvider;

        private readonly ClientMessageHandler _clientMessageHandler = new ClientMessageHandler(
            StaticApiProvider.ApiGatewayProvider, new List<IMessageHandler>
            {
                new ShowMessageToPlayerHandler(),
                new ShowGraphSnapshotHandler(CthGraphClient.Cache),
                new ShowOwnerReportHandler<BonusReport>(MessageType.ShowBonusReport, CthBonusClient.Cache,
                    () => MyAPIGateway.Session.GameplayFrameCounter),
                new ShowOwnerReportHandler<CaptureProgressReport>(MessageType.ShowCaptureProgressReport,
                    CthCaptureProgressClient.Cache, () => MyAPIGateway.Session.GameplayFrameCounter),
                new ShowOwnerReportHandler<LeaderboardReport>(MessageType.ShowLeaderboardReport,
                    CthLeaderboardClient.Cache, () => MyAPIGateway.Session.GameplayFrameCounter),
                new ShowOwnerReportHandler<EventReport>(MessageType.ShowEventReport,
                    CthEventClient.Cache, () => MyAPIGateway.Session.GameplayFrameCounter)
            });

        private readonly GraphTerminalActions _graphActions = new GraphTerminalActions();

        private readonly List<IChatCommand> _chatCommands = new List<IChatCommand>
        {
            new LeaderboardCommand(),
            new BonusesCommand(),
            new BasesCommand(),
            new EventsCommand()
        };

        public override void LoadData() {
            _isClient = !_apiGatewayProvider.IsDedicated();
            CthLogger.Info($"Client session LoadData, isClient: {_isClient}");

            if (!_isClient)
            {
                return;
            }

            CthLogger.Info("Loading client session...");

            _apiGatewayProvider.RegisterSecureMessageHandler(NetworkChannels.ServerToClient,
                _clientMessageHandler.HandleMessage);

            _apiGatewayProvider.MessageEnteredSender += HandleChatCommand;
            _graphActions.Register();
            CthLogger.Info("Capture the Hill Client Session started. isClient: " + _isClient);
        }

        public override void BeforeStart() {
            var welcomeMessage =
                "\nWelcome to Capture the Hill!\nJoin or create faction and explore some planets to start!\nHappy hunting, Space Engineer!\nFor a list of commands, type /cth help\nWiki: https://ttomczek.github.io/se-capture-the-hill/";
            _apiGatewayProvider.ShowMessage("CTH", welcomeMessage);

            if (_isClient)
            {
                var request = new CthMessage(MessageType.GetRoundStatusRequest, "");
                MyAPIGateway.Multiplayer.SendMessageToServer(NetworkChannels.ClientToServer,
                    MyAPIGateway.Utilities.SerializeToBinary(request));
            }
        }

        protected override void UnloadData() {
            if (!_isClient)
            {
                return;
            }

            _apiGatewayProvider.UnregisterSecureMessageHandler(NetworkChannels.ServerToClient,
                _clientMessageHandler.HandleMessage);
            _apiGatewayProvider.MessageEnteredSender -= HandleChatCommand;
            _graphActions.Unregister();
            CthGraphClient.Cache.Clear();
            CthGraphClient.PanelStates.Clear();
            CthBonusClient.Cache.Clear();
            CthCaptureProgressClient.Cache.Clear();
            CthLeaderboardClient.Cache.Clear();
            CthEventClient.Cache.Clear();
        }

        private void HandleChatCommand(
            ulong sender,
            string messageText,
            ref bool sendToOthers
        ) {
            if (string.IsNullOrWhiteSpace(messageText))
            {
                return;
            }

            if (!messageText.StartsWith("/cth"))
            {
                return;
            }

            var split = messageText.Split(' ');

            if (split.Length < 2)
            {
                _apiGatewayProvider.ShowNotification("Invalid command. Use /cth help for a list of commands.", 5000,
                    MyFontEnum.Red);
                return;
            }

            var commandText = messageText.Substring(5).Trim().ToLower();

            if (HelpCommand.IsCommandResponsible(commandText))
            {
                HelpCommand.Execute(_chatCommands);
            }
            else
            {
                foreach (var command in _chatCommands.Where(command => command.IsCommandResponsible(commandText)))
                {
                    CthLogger.Debug($"Executing command: {command.Name}");
                    command.Execute(commandText);
                    break;
                }
            }

            sendToOthers = false;
        }
    }
}