using System;
using System.Drawing;
using System.Windows.Forms;
using DashboardOnDemand.Main.Core;

using DashboardOnDemand.Main.Panes;
using DashboardOnDemand.Main.Services;

namespace DashboardOnDemand.Main
{
    public partial class MainForm : Form
    {
        private SplitContainer _mainSplit;
        private SplitContainer _workspaceSplit;
        private SplitContainer _engineSplit;

        private Panel _sidebarPanel;
        private Panel _discoveryPanel;
        private Panel _browserPanel;
        private Panel _dashboardPanel;

        private DatabasePane _dbPane;
        private DiscoveryPane _discoPane;
        private EnginePane _enginePane;
        private DashboardPane _dashPane;

        private DataNexusService _nexusService;
        private Button _btnToggleSidebar;

        public MainForm()
        {
            InitializeComponent();
            _nexusService = new DataNexusService();
            _nexusService.DataReceived += (type, json) => _dashPane.ProcessNewData(type, json);
            _nexusService.QueryRequested += sql => {
                var db = _dbPane.SelectedDatabase;
                if (string.IsNullOrEmpty(db)) return;
                
                _discoPane.AppendLog("AI Engine", "Executing proposed query...");
                string resultJson = _dbPane.ActiveService.ExecuteQuery(db, sql);
                _nexusService.ProcessJson(resultJson);
            };
            SetupCommandCenter();
        }

        private void SetupCommandCenter()
        {
            this.BackColor = DemandStyles.BackColor;
            this.ForeColor = DemandStyles.WhiteText;
            this.Text = "Dashboard On Demand | Command Center";

            // Root Split: Sidebar | Workspace
            _mainSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                FixedPanel = FixedPanel.Panel1,
                SplitterDistance = DemandStyles.SidebarWidth,
                BorderStyle = BorderStyle.None,
                SplitterWidth = 2,
                BackColor = DemandStyles.BorderColor
            };

            // Workspace Split: Discovery | Engine+Dashboard
            _workspaceSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 450,
                BorderStyle = BorderStyle.None,
                SplitterWidth = 2,
                BackColor = DemandStyles.BorderColor
            };

            // Engine Split: Browser ^ Dashboard
            _engineSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 500,
                BorderStyle = BorderStyle.None,
                SplitterWidth = 2,
                BackColor = DemandStyles.BorderColor
            };

            // Setup Panels
            _sidebarPanel = CreatePane("DATABASE NAVIGATOR", DemandStyles.AccentIndigo);
            _discoveryPanel = CreatePane("DISCOVERY CHAT", DemandStyles.AccentIndigo);
            _browserPanel = CreatePane("AI ENGINE (LIVE)", DemandStyles.AccentCyan);
            _dashboardPanel = CreatePane("ACTIVE DASHBOARD", DemandStyles.AccentAmber);

            // Assembly
            _mainSplit.Panel1.Controls.Add(_sidebarPanel);
            _mainSplit.Panel2.Controls.Add(_workspaceSplit);

            _workspaceSplit.Panel1.Controls.Add(_discoveryPanel);
            _workspaceSplit.Panel2.Controls.Add(_engineSplit);

            _engineSplit.Panel1.Controls.Add(_browserPanel);
            _engineSplit.Panel2.Controls.Add(_dashboardPanel);

            _dbPane = new DatabasePane { Dock = DockStyle.Fill };
            _dbPane.DatabaseSelected += (dbName, tableName) => {
                _discoPane.AppendLog("System", $"Context set to {dbName} | Table: {tableName}");
                if (!_mainSplit.Panel1Collapsed) ToggleSidebar();
            };
            _sidebarPanel.Controls.Find("ContentPanel", true)[0].Controls.Add(_dbPane);

            _discoPane = new DiscoveryPane { Dock = DockStyle.Fill };
            _discoPane.SyncSchemaRequested += () => {
                var svc = _dbPane.ActiveService;
                string dbName = _dbPane.SelectedDatabase;
                string tableName = _dbPane.SelectedTable;
                
                string context = svc?.GetSchemaContext(dbName, tableName) ?? "No database selected.";
                string instruction = "\n\nIf you need to fetch data, respond with JSON: { \"action\": \"query\", \"sql\": \"SELECT ...\" }";
                _enginePane.SendPrompt($"{context}{instruction}\n\nThis is your current Database Context. Acknowledge and wait for my next command.");
                
                string logTarget = string.IsNullOrEmpty(tableName) ? dbName : $"{dbName} | {tableName}";
                _discoPane.AppendLog("System", $"Schema context for {logTarget} sent.");
            };
            _discoPane.PromptSent += (prompt) => {
                var svc = _dbPane.ActiveService;
                string dbName = _dbPane.SelectedDatabase;
                string tableName = _dbPane.SelectedTable;
                
                string context = svc?.GetSchemaContext(dbName, tableName) ?? "";
                string instruction = "\n\nIf you need data to answer the user, you MUST provide a JSON query action: { \"action\": \"query\", \"sql\": \"your sql here\" }";
                _enginePane.SendPrompt($"{context}\n\n{instruction}\n\nUSER COMMAND: {prompt}\n\nStrictly follow JSON formatting rules.");
            };
            _discoveryPanel.Controls.Find("ContentPanel", true)[0].Controls.Add(_discoPane);

            _enginePane = new EnginePane { Dock = DockStyle.Fill };
            _enginePane.JsonExtracted += (json) => _nexusService.ProcessJson(json);
            _enginePane.LogMessage += (sender, msg) => _discoPane.AppendLog(sender, msg);
            _browserPanel.Controls.Find("ContentPanel", true)[0].Controls.Add(_enginePane);

            _dashPane = new DashboardPane { Dock = DockStyle.Fill };
            _dashboardPanel.Controls.Find("ContentPanel", true)[0].Controls.Add(_dashPane);

            this.Controls.Add(_mainSplit);

            // Sidebar Toggle Button
            _btnToggleSidebar = new Button
            {
                Text = "«",
                Size = new Size(30, 30),
                Location = new Point(5, 5),
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 0 },
                ForeColor = DemandStyles.GrayText,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            _btnToggleSidebar.Click += (s, e) => ToggleSidebar();
            this.Controls.Add(_btnToggleSidebar);
            _btnToggleSidebar.BringToFront();
        }

        private Panel CreatePane(string title, Color accent)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = DemandStyles.BackColor, Padding = new Padding(1) };
            
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 35,
                BackColor = DemandStyles.BackColor
            };

            var titleLabel = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = DemandStyles.HeaderFont,
                ForeColor = accent,
                Padding = new Padding(40, 0, 0, 0)
            };

            // Add Refresh Button ONLY to the Engine Pane
            if (title.Contains("ENGINE"))
            {
                var btnReload = new Button
                {
                    Text = "⟳",
                    Dock = DockStyle.Right,
                    Width = 35,
                    FlatStyle = FlatStyle.Flat,
                    FlatAppearance = { BorderSize = 0 },
                    ForeColor = DemandStyles.GrayText,
                    Cursor = Cursors.Hand
                };
                btnReload.Click += (s, e) => _enginePane?.Reload();
                header.Controls.Add(btnReload);
            }
            
            var separator = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = Color.FromArgb(40, accent)
            };

            header.Controls.Add(titleLabel);
            header.Controls.Add(separator);
            
            var content = new Panel
            {
                Name = "ContentPanel",
                Dock = DockStyle.Fill,
                BackColor = DemandStyles.SideBarColor
            };

            p.Controls.Add(content);
            p.Controls.Add(header);
            return p;
        }

        private void ToggleSidebar()
        {
            _mainSplit.Panel1Collapsed = !_mainSplit.Panel1Collapsed;
            _btnToggleSidebar.Text = _mainSplit.Panel1Collapsed ? "»" : "«";
            _btnToggleSidebar.Location = _mainSplit.Panel1Collapsed ? new Point(5, 5) : new Point(DemandStyles.SidebarWidth + 5, 5);
        }
    }
}
