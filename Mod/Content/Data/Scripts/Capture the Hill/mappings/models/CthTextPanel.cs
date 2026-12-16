using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage.Game.GUI.TextPanel;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthTextPanel
    {
        private readonly Action<string> _writeTextOnObj;
        private readonly Action<ContentType> _setContentTypeOnObj;
        private readonly Action<string> _setScriptOnObj;
        private readonly Action<bool> _setEnabledOnObj;

        // Constructors
        public CthTextPanel(
            Action<string> writeTextOnObj,
            Action<ContentType> setContentTypeOnObj,
            Action<string> setScriptOnObj,
            Action<bool> setEnabledOnObj
        ) {
            _writeTextOnObj = writeTextOnObj;
            _setContentTypeOnObj = setContentTypeOnObj;
            _setScriptOnObj = setScriptOnObj;
            _setEnabledOnObj = setEnabledOnObj;
        }

        // Methods
        public void WriteText(
            string text
        ) {
            _writeTextOnObj(text);
        }

        public void SetContentType(
            ContentType contentType
        ) {
            _setContentTypeOnObj(contentType);
        }

        public void SetScript(
            string script
        ) {
            _setScriptOnObj(script);
        }

        public void SetEnabled(
            bool enabled
        ) {
            _setEnabledOnObj(enabled);
        }

        // Static methods to create CthTextPanel from IMyTextPanel
        public static CthTextPanel FromIMyTextPanel(
            IMyTextPanel textPanel
        ) {
            return new CthTextPanel(
                text => textPanel.WriteText(text),
                contentType => textPanel.ContentType = contentType,
                script => textPanel.Script = script,
                enabled => textPanel.Enabled = enabled
            );
        }

        public static List<CthTextPanel> FromIMyTextPanels(
            IEnumerable<IMyTextPanel> textPanels
        ) {
            var cthTextPanels = new List<CthTextPanel>();
            foreach (var textPanel in textPanels)
            {
                var cthTextPanel = FromIMyTextPanel(textPanel);
                cthTextPanels.Add(cthTextPanel);
            }

            return cthTextPanels;
        }
    }
}