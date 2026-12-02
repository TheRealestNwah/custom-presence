// The setup window: a welcome screen with Yes/No, then what was done and what's left for the user.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CustomPresence
{
    class SetupForm : Form
    {
        readonly FlowLayoutPanel content = new FlowLayoutPanel();
        readonly FlowLayoutPanel buttons = new FlowLayoutPanel();
        readonly Font baseFont = SystemFonts.MessageBoxFont;
        int textWidth;

        public SetupForm(bool uninstall)
        {
            Text = "Custom Presence " + BuildInfo.Version + " setup";
            Font = baseFont;
            AutoScaleMode = AutoScaleMode.Font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(560, 400);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            content.FlowDirection = FlowDirection.TopDown;
            content.WrapContents = false;
            content.AutoScroll = true;
            content.Dock = DockStyle.Fill;
            content.Padding = new Padding(20, 16, 20, 8);

            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Dock = DockStyle.Bottom;
            buttons.AutoSize = true;
            buttons.Padding = new Padding(12, 8, 12, 12);

            Controls.Add(content);
            Controls.Add(buttons);
            textWidth = ClientSize.Width - 48;

            if (uninstall) ShowUninstallConfirm();
            else ShowWelcome();
        }

        // ---- pages ----

        void ShowWelcome()
        {
            Clear();
            string installed = Installer.InstalledVersion();
            Title("Thank you for downloading Custom Presence!");
            Paragraph("This program installs everything you need to use the Custom Presence plugin with BetterDiscord:");
            Bullet("the plugin, into BetterDiscord's plugins folder");
            Bullet("the browser helper, which passes what YouTube, YouTube Music and Twitch are playing in Firefox or Waterfox on to the plugin");
            Paragraph("As a reminder, none of my projects, including this one, collect any data from you or about you in any way.");
            Paragraph(installed == null
                ? "Do you want to install Custom Presence " + BuildInfo.Version + "?"
                : "Custom Presence " + (installed == "" ? "" : installed + " ") + "is already installed. Do you want to install " + BuildInfo.Version + " over it?");

            Button(installed == null ? "Yes, install" : "Yes, update", true, delegate { RunInstall(); });
            Button("No", false, delegate { Close(); });
            if (installed != null) Button("Uninstall", false, delegate { ShowUninstallConfirm(); });
        }

        void RunInstall()
        {
            InstallResult result;
            Cursor = Cursors.WaitCursor;
            try { result = Installer.Install(); }
            catch (Exception e) { ShowError("Setup couldn't finish: " + e.Message); return; }
            finally { Cursor = Cursors.Default; }
            ShowDone(result);
        }

        void ShowDone(InstallResult result)
        {
            Clear();
            Title("Custom Presence is installed");

            Heading("1. Turn on the plugin");
            if (result.PluginInBetterDiscord)
                Paragraph("✓ The plugin is in BetterDiscord's plugins folder. In Discord, open User Settings > Plugins and turn on CustomPresence.");
            else
            {
                Paragraph("BetterDiscord wasn't found on this PC. Install it from betterdiscord.app, then copy the plugin file into its plugins folder (Discord > User Settings > Plugins > Open Plugins Folder).");
                string plugin = result.PluginPath;
                LinkButton("Show the plugin file", delegate { Installer.ShowInExplorer(plugin); });
            }

            Heading("2. Add the browser extension (for YouTube, YouTube Music and Twitch)");
            Paragraph("✓ The browser helper is installed.");
            List<Browser> browsers = Installer.FindBrowsers();
            string xpi = result.XpiPath;
            if (browsers.Count > 0)
            {
                Paragraph("Click below, then click Add in the browser. Restart the browser afterwards.");
                foreach (Browser b in browsers)
                {
                    Browser browser = b;
                    LinkButton("Add to " + browser.Name, delegate
                    {
                        try { Installer.OpenInBrowser(browser, xpi); }
                        catch (Exception e) { MessageBox.Show(this, "Couldn't open " + browser.Name + ": " + e.Message, Text); }
                    });
                }
            }
            else
            {
                Paragraph("Firefox or Waterfox wasn't found. Open your browser's add-ons page (Ctrl+Shift+A), drag the extension file onto it and click Add. Restart the browser afterwards.");
                LinkButton("Show the extension file", delegate { Installer.ShowInExplorer(xpi); });
            }
            Paragraph("Only using Plex, Plexamp or programs as games? You can skip this step.");

            Button("Finish", true, delegate { Close(); });
        }

        void ShowUninstallConfirm()
        {
            Clear();
            Title("Remove Custom Presence?");
            Paragraph("This removes the plugin from BetterDiscord and the browser helper from this PC. Your plugin settings are kept, in case you install it again.");
            Button("Yes, remove", true, delegate
            {
                try { Installer.Uninstall(); }
                catch (Exception e) { ShowError("Couldn't remove everything: " + e.Message); return; }
                ShowUninstalled();
            });
            Button("No", false, delegate { Close(); });
        }

        void ShowUninstalled()
        {
            Clear();
            Title("Custom Presence was removed");
            Paragraph("To remove the browser extension too, open the browser's add-ons page (Ctrl+Shift+A) and remove Custom Presence there.");
            Button("Close", true, delegate { Close(); });
        }

        void ShowError(string message)
        {
            Clear();
            Title("Something went wrong");
            Paragraph(message);
            Paragraph("If Discord or your browser has a Custom Presence file open, close them and run setup again. If it keeps happening, please open an issue on GitHub.");
            Button("Close", true, delegate { Close(); });
        }

        // ---- building blocks ----

        void Clear()
        {
            content.Controls.Clear();
            buttons.Controls.Clear();
            AcceptButton = null;
            CancelButton = null;
        }

        Label AddLabel(string text, Font font, Padding margin, int indent)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = font;
            label.AutoSize = true;
            label.MaximumSize = new Size(textWidth - indent, 0);
            label.Margin = new Padding(margin.Left + indent, margin.Top, margin.Right, margin.Bottom);
            content.Controls.Add(label);
            return label;
        }

        void Title(string text)
        {
            AddLabel(text, new Font(baseFont.FontFamily, baseFont.Size * 1.5f, FontStyle.Bold), new Padding(0, 0, 0, 12), 0);
        }

        void Heading(string text)
        {
            AddLabel(text, new Font(baseFont, FontStyle.Bold), new Padding(0, 10, 0, 4), 0);
        }

        void Paragraph(string text)
        {
            AddLabel(text, baseFont, new Padding(0, 2, 0, 6), 0);
        }

        void Bullet(string text)
        {
            AddLabel("•  " + text, baseFont, new Padding(0, 0, 0, 4), 12);
        }

        void LinkButton(string text, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.Padding = new Padding(8, 2, 8, 2);
            b.Margin = new Padding(0, 2, 0, 6);
            b.Click += onClick;
            content.Controls.Add(b);
        }

        void Button(string text, bool primary, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.MinimumSize = new Size(96, 0);
            b.Padding = new Padding(6, 2, 6, 2);
            b.Click += onClick;
            buttons.Controls.Add(b);
            if (primary) { AcceptButton = b; b.Select(); }
            else if (text == "No") CancelButton = b;
        }
    }
}
