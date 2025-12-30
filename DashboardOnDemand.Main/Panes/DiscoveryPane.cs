using System;
using System.Drawing;
using System.Windows.Forms;
using DashboardOnDemand.Main.Core;

namespace DashboardOnDemand.Main.Panes
{
    public class DiscoveryPane : UserControl
    {
        private RichTextBox _chatHistory;
        private TextBox _promptBox;
        private Button _btnSend;
        private Button _btnSyncSchema;

        public event Action<string> PromptSent;
        public event Action SyncSchemaRequested;

        public DiscoveryPane()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = DemandStyles.SideBarColor;
            InitializePane();
        }

        private void InitializePane()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                Padding = new Padding(DemandStyles.PanePadding)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));

            _chatHistory = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = DemandStyles.CardColor,
                ForeColor = DemandStyles.WhiteText,
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                Font = DemandStyles.MainFont
            };

            var promptContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };
            
            _promptBox = new TextBox
            {
                Multiline = true,
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(40, 40, 56),
                ForeColor = DemandStyles.WhiteText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = DemandStyles.MainFont,
                PlaceholderText = "Describe what you need..."
            };

            var buttonPadding = new Panel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(0, 5, 0, 0) };
            
            _btnSyncSchema = DemandStyles.CreateCommandButton("SYNC SCHEMA", Color.FromArgb(100, 100, 150));
            _btnSyncSchema.Width = 120;
            _btnSyncSchema.Dock = DockStyle.Left;
            _btnSyncSchema.Click += (s, e) => SyncSchemaRequested?.Invoke();

            _btnSend = DemandStyles.CreateCommandButton("SEND COMMAND", DemandStyles.AccentIndigo);
            _btnSend.Dock = DockStyle.Fill;
            _btnSend.Click += (s, e) => {
                if (!string.IsNullOrWhiteSpace(_promptBox.Text)) {
                    PromptSent?.Invoke(_promptBox.Text);
                    AppendLog("User", _promptBox.Text);
                    _promptBox.Clear();
                }
            };

            buttonPadding.Controls.Add(_btnSend);
            buttonPadding.Controls.Add(_btnSyncSchema);

            promptContainer.Controls.Add(_promptBox);
            promptContainer.Controls.Add(buttonPadding);

            layout.Controls.Add(_chatHistory, 0, 0);
            layout.Controls.Add(promptContainer, 0, 1);

            this.Controls.Add(layout);
        }

        public void AppendLog(string sender, string message)
        {
            _chatHistory.SelectionStart = _chatHistory.TextLength;
            _chatHistory.SelectionLength = 0;
            _chatHistory.SelectionColor = sender == "User" ? DemandStyles.AccentIndigo : DemandStyles.AccentCyan;
            _chatHistory.AppendText($"[{sender}] ");
            _chatHistory.SelectionColor = DemandStyles.WhiteText;
            _chatHistory.AppendText($"{message}\r\n\r\n");
            _chatHistory.ScrollToCaret();
        }
    }
}
