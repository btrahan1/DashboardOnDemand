using System;
using System.Drawing;
using System.Windows.Forms;
using DashboardOnDemand.Main.Core;
using DashboardOnDemand.Main.Services;

namespace DashboardOnDemand.Main.Panes
{
    public class DatabasePane : UserControl
    {
        private TextBox _txtServer;
        private Button _btnConnect;
        private TreeView _treeView;
        private DatabaseService _dbService;

        public event Action<string, string> DatabaseSelected;
        public DatabaseService ActiveService => _dbService;
        
        public string SelectedDatabase { get; private set; }
        public string SelectedTable { get; private set; }

        public DatabasePane()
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
                RowCount = 3,
                ColumnCount = 1,
                Padding = new Padding(DemandStyles.PanePadding)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _txtServer = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = DemandStyles.CardColor,
                ForeColor = DemandStyles.WhiteText,
                BorderStyle = BorderStyle.FixedSingle,
                Text = @"MSI\SQLEXPRESS01"
            };

            _btnConnect = DemandStyles.CreateCommandButton("CONNECT TO SERVER", DemandStyles.AccentIndigo);
            _btnConnect.Dock = DockStyle.Fill;
            _btnConnect.Click += (s, e) => {
                var connStr = $"Server={_txtServer.Text};Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
                _dbService = new DatabaseService(connStr);
                RefreshDatabaseTree();
            };

            _treeView = new TreeView
            {
                Dock = DockStyle.Fill,
                BackColor = DemandStyles.CardColor,
                ForeColor = DemandStyles.WhiteText,
                BorderStyle = BorderStyle.None,
                Font = DemandStyles.MainFont,
                LineColor = DemandStyles.AccentIndigo,
                FullRowSelect = true,
                ShowLines = true,
                HotTracking = true,
                HideSelection = false
            };
            
            _treeView.BeforeExpand += (s, e) => {
                if (e.Node.Tag?.ToString() == "DB")
                {
                    LoadTables(e.Node);
                }
            };

            _treeView.AfterSelect += (s, e) => {
                if (e.Node?.Tag?.ToString() == "Table")
                {
                    SelectedTable = e.Node.Text;
                    SelectedDatabase = e.Node.Parent.Text;
                    DatabaseSelected?.Invoke(SelectedDatabase, SelectedTable);
                }
                else if (e.Node?.Tag?.ToString() == "DB")
                {
                    SelectedDatabase = e.Node.Text;
                    SelectedTable = null;
                }
            };

            layout.Controls.Add(_txtServer, 0, 0);
            layout.Controls.Add(_btnConnect, 0, 1);
            layout.Controls.Add(_treeView, 0, 2);

            this.Controls.Add(layout);
        }

        private void RefreshDatabaseTree()
        {
            _treeView.Nodes.Clear();
            var dbs = _dbService.GetDatabases();
            foreach (var db in dbs)
            {
                var node = new TreeNode(db) { Tag = "DB", ForeColor = DemandStyles.AccentIndigo };
                node.Nodes.Add("Loading..."); 
                _treeView.Nodes.Add(node);
            }
        }

        private void LoadTables(TreeNode dbNode)
        {
            dbNode.Nodes.Clear();
            var tables = _dbService.GetTables(dbNode.Text);
            foreach (var t in tables)
            {
                dbNode.Nodes.Add(new TreeNode(t) { Tag = "Table", ForeColor = DemandStyles.WhiteText });
            }
        }
    }
}
