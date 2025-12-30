using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text.Json;
using DashboardOnDemand.Main.Core;

namespace DashboardOnDemand.Main.Panes
{
    public class DashboardPane : UserControl
    {
        private FlowLayoutPanel _widgetContainer;

        public DashboardPane()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = DemandStyles.SideBarColor;
            InitializePane();
        }

        private void InitializePane()
        {
            _widgetContainer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(10)
            };
            this.Controls.Add(_widgetContainer);
        }

        public void ProcessNewData(string type, string json)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => ProcessNewData(type, json)));
                return;
            }

            var widget = CreateDataWidget(type, json);
            _widgetContainer.Controls.Clear();
            _widgetContainer.Controls.Add(widget);
        }

        private Control CreateDataWidget(string type, string json)
        {
            var p = new Panel
            {
                Width = _widgetContainer.Width - 40,
                Height = 300,
                BackColor = DemandStyles.CardColor,
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 0, 15)
            };

            var lblHeader = new Label
            {
                Text = $"DATA RECEIVED: {type.ToUpper()}",
                Dock = DockStyle.Top,
                Height = 30,
                Font = DemandStyles.HeaderFont,
                ForeColor = DemandStyles.AccentAmber
            };
            p.Controls.Add(lblHeader);

            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                IEnumerable<JsonElement> items = null;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in root.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            items = prop.Value.EnumerateArray();
                            break;
                        }
                    }
                    if (items == null) items = new List<JsonElement> { root };
                }
                else if (root.ValueKind == JsonValueKind.Array)
                {
                    items = root.EnumerateArray();
                }

                if (items != null)
                {
                    var dgv = CreateGrid();
                    bool columnsCreated = false;

                    foreach (var item in items)
                    {
                        if (item.ValueKind != JsonValueKind.Object) continue;
                        if (!columnsCreated)
                        {
                            foreach (var prop in item.EnumerateObject())
                            {
                                dgv.Columns.Add(prop.Name, prop.Name);
                            }
                            columnsCreated = true;
                        }

                        int rowIndex = dgv.Rows.Add();
                        var row = dgv.Rows[rowIndex];
                        foreach (var prop in item.EnumerateObject())
                        {
                            if (dgv.Columns.Contains(prop.Name))
                                row.Cells[prop.Name].Value = prop.Value.ToString();
                        }
                    }
                    dgv.AutoResizeColumns();
                    p.Controls.Add(dgv);
                    dgv.BringToFront();
                }
            }
            catch (Exception ex)
            {
                p.Controls.Add(new Label { Text = "Error: " + ex.Message, Dock = DockStyle.Fill, ForeColor = Color.Red });
            }

            return p;
        }

        private DataGridView CreateGrid()
        {
            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = DemandStyles.CardColor,
                ForeColor = DemandStyles.WhiteText,
                BorderStyle = BorderStyle.None,
                EnableHeadersVisualStyles = false,
                AllowUserToAddRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            dgv.ColumnHeadersDefaultCellStyle.BackColor = DemandStyles.BackColor;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = DemandStyles.GrayText;
            dgv.DefaultCellStyle.BackColor = DemandStyles.CardColor;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(60, 60, 80);
            dgv.GridColor = DemandStyles.BorderColor;

            return dgv;
        }
    }
}
