using System;
using System.Drawing;
using System.Windows.Forms;

namespace DashboardOnDemand.Main.Core
{
    public static class DemandStyles
    {
        // Palette: Sleek Obsidian
        public static readonly Color BackColor = Color.FromArgb(18, 18, 24);
        public static readonly Color SideBarColor = Color.FromArgb(24, 24, 32);
        public static readonly Color CardColor = Color.FromArgb(32, 32, 44);
        public static readonly Color AccentIndigo = Color.FromArgb(99, 102, 241); // Discovery
        public static readonly Color AccentCyan = Color.FromArgb(6, 182, 212);   // Engine
        public static readonly Color AccentAmber = Color.FromArgb(245, 158, 11);  // Dashboard
        public static readonly Color WhiteText = Color.WhiteSmoke;
        public static readonly Color GrayText = Color.FromArgb(156, 163, 175);
        public static readonly Color BorderColor = Color.FromArgb(45, 45, 60);

        // Fonts
        public static readonly Font HeaderFont = new Font("Segoe UI Semibold", 12f);
        public static readonly Font MainFont = new Font("Segoe UI", 10f);
        public static readonly Font MonoFont = new Font("Consolas", 10f);

        // Constants
        public static readonly int SidebarWidth = 260;
        public static readonly int PanePadding = 12;

        public static void ApplyDarkTheme(Control control)
        {
            control.BackColor = BackColor;
            control.ForeColor = WhiteText;

            foreach (Control sub in control.Controls)
            {
                ApplyDarkTheme(sub);
            }
        }

        public static Button CreateCommandButton(string text, Color accent)
        {
            return new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = WhiteText,
                Font = MainFont,
                Height = 36,
                Cursor = Cursors.Hand,
                FlatAppearance = { BorderColor = accent, BorderSize = 1, MouseOverBackColor = Color.FromArgb(40, accent) }
            };
        }
    }
}
