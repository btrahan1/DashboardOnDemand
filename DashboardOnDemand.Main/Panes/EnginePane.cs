using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using DashboardOnDemand.Main.Core;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace DashboardOnDemand.Main.Panes
{
    public class EnginePane : UserControl
    {
        private WebView2 _webView;
        private bool _isInitialized = false;

        public event Action<string> JsonExtracted;
        public event Action<string, string> LogMessage;

        public EnginePane()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = DemandStyles.SideBarColor;
            InitializeWebView();
        }

        private async void InitializeWebView()
        {
            _webView = new WebView2 { Dock = DockStyle.Fill };
            this.Controls.Add(_webView);

            try
            {
                // Navigate to the generic app entry point to avoid "New Prompt" access errors
                await _webView.EnsureCoreWebView2Async();
                _webView.CoreWebView2.Navigate("https://aistudio.google.com/app/");
                _webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
                _isInitialized = true;
                
                InjectScraperWatcher();
                LogMessage?.Invoke("System", "AI Engine Initialized.");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke("Error", $"WebView2 Init Failed: {ex.Message}");
            }
        }

        private Panel CreateHeader(string title, Color accent)
        {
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
                Padding = new Padding(10, 0, 0, 0)
            };

            var btnRefresh = new Button
            {
                Text = "⟳",
                Dock = DockStyle.Right,
                Width = 40,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 0 },
                ForeColor = DemandStyles.GrayText,
                Cursor = Cursors.Hand
            };
            btnRefresh.Click += (s, e) => _webView?.CoreWebView2?.Reload();

            header.Controls.Add(titleLabel);
            header.Controls.Add(btnRefresh);
            
            var separator = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = Color.FromArgb(40, accent)
            };
            header.Controls.Add(separator);

            return header;
        }

        public void Reload()
        {
            _webView?.CoreWebView2?.Reload();
        }

        private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string message = e.TryGetWebMessageAsString();
            if (message.StartsWith("SCRAPE:"))
            {
                string rawContent = message.Replace("SCRAPE:", "");
                ExtractJson(rawContent);
            }
        }

        private void ExtractJson(string content)
        {
            var match = Regex.Match(content, @"\{[\s\S]*\}|\[[\s\S]*\]");
            if (match.Success)
            {
                JsonExtracted?.Invoke(match.Value);
            }
        }

        public async void SendPrompt(string prompt)
        {
            if (!_isInitialized) return;

            // Use the proven serialization method from DashboardNexus
            string escapedText = JsonSerializer.Serialize(prompt);

            string script = $@"
                (async function(text) {{
                    const log = (msg) => window.chrome.webview.postMessage('LOG:' + msg);
                    log('Surgical Injection started...');

                    const promptSelectors = [
                        'textarea[placeholder*=""typing a prompt""]',
                        'textarea.ms-autosize-textarea',
                        'div[contenteditable=""true""]',
                        '.prompt-textarea',
                        '.ql-editor'
                    ];

                    let targetEl = null;
                    for (const selector of promptSelectors) {{
                        targetEl = document.querySelector(selector);
                        if (targetEl) {{
                            log('Found prompt box via: ' + selector);
                            break;
                        }}
                    }}

                    if (!targetEl) {{
                        log('CRITICAL: Prompt box not found!');
                        return;
                    }}

                    // Inject Text
                    if (targetEl.tagName === ""TEXTAREA"" || targetEl.tagName === ""INPUT"") {{
                        targetEl.value = text;
                    }} else {{
                        targetEl.innerText = text;
                        // For rich text editors, sometimes we need innerHTML or a p tag
                        if (targetEl.classList.contains('ql-editor')) {{
                            targetEl.innerHTML = '<p>' + text + '</p>';
                        }}
                    }}
                    targetEl.dispatchEvent(new Event('input', {{ bubbles: true }}));
                    targetEl.dispatchEvent(new Event('change', {{ bubbles: true }}));

                    await new Promise(r => setTimeout(r, 500));

                    // Click Run
                    const buttons = Array.from(document.querySelectorAll('button'));
                    const runButton = buttons.find(b => 
                        (b.innerText.includes('Run') || b.getAttribute('aria-label')?.includes('Run') || b.querySelector('mat-icon')?.innerText === 'play_arrow') && 
                        !b.disabled
                    );

                    if (runButton) {{
                        log('Found Run button. Clicking...');
                        runButton.click();
                    }} else {{
                        log('Run button not found. Falling back to Ctrl+Enter.');
                        targetEl.focus();
                        targetEl.dispatchEvent(new KeyboardEvent('keydown', {{ 
                            key: 'Enter', code: 'Enter', ctrlKey: true, bubbles: true 
                        }}));
                    }}
                }})({escapedText});";

            await _webView.CoreWebView2.ExecuteScriptAsync(script);
        }

        private async void InjectScraperWatcher()
        {
            string watcherScript = @"
                let stableCycles = 0;
                setInterval(() => {
                    const buttons = Array.from(document.querySelectorAll('button'));
                    const isStopPresent = buttons.some(b => b.innerText.includes('Stop') || b.querySelector('mat-icon')?.innerText === 'stop');
                    const runBtn = buttons.find(b => b.innerText.includes('Run') || b.getAttribute('aria-label')?.includes('Run'));
                    const isGenerating = isStopPresent || (runBtn && runBtn.disabled);

                    if (!isGenerating && stableCycles < 3) {
                        stableCycles++;
                        if (stableCycles === 3) {
                            const chatTurns = document.querySelectorAll('ms-chat-turn');
                            if (chatTurns.length > 0) {
                                const lastTurn = chatTurns[chatTurns.length - 1];
                                window.chrome.webview.postMessage('SCRAPE:' + lastTurn.innerText);
                            }
                        }
                    } else if (isGenerating) {
                        stableCycles = 0;
                    }
                }, 1000);";

            await _webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(watcherScript);
            await _webView.CoreWebView2.ExecuteScriptAsync(watcherScript);
        }
    }
}
