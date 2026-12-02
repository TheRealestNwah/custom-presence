// What the setup does on disk and in the registry. Everything goes under the current user (no admin).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace CustomPresence
{
    class Browser
    {
        public string Name;
        public string Exe;
    }

    class InstallResult
    {
        /** Where the plugin file ended up. */
        public string PluginPath;
        /** False when BetterDiscord wasn't found, so the plugin was saved in the install folder instead. */
        public bool PluginInBetterDiscord;
        public string XpiPath;
    }

    static class Installer
    {
        // Must match HOST_NAME in src/extension/background.ts.
        const string HostName = "custom_presence_helper";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CustomPresence";
        const string PluginFile = "CustomPresence.plugin.js";
        const string XpiFile = "custom-presence.xpi";
        static readonly string[] HostKeys =
        {
            @"Software\Mozilla\NativeMessagingHosts\" + HostName,
            @"Software\Waterfox\NativeMessagingHosts\" + HostName,
        };

        public static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CustomPresence");
        static readonly string InstalledExe = Path.Combine(InstallDir, "CustomPresence.exe");
        static readonly string BetterDiscordDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BetterDiscord");
        static readonly string PluginsDir = Path.Combine(BetterDiscordDir, "plugins");

        /** The installed version, or null if Custom Presence isn't installed. */
        public static string InstalledVersion()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(UninstallKey))
                return key == null ? null : key.GetValue("DisplayVersion") as string ?? "";
        }

        public static InstallResult Install()
        {
            StopRunningHelpers();
            Directory.CreateDirectory(InstallDir);

            string self = Assembly.GetExecutingAssembly().Location;
            if (!SamePath(self, InstalledExe)) File.Copy(self, InstalledExe, true);

            // Left over from the Node-based helper (before 1.0).
            DeleteIfExists(Path.Combine(InstallDir, "helper.cjs"));
            DeleteIfExists(Path.Combine(InstallDir, "helper.cmd"));

            // Register the helper with the browsers (native messaging).
            Dictionary<string, object> manifest = new Dictionary<string, object>();
            manifest["name"] = HostName;
            manifest["description"] = "Custom Presence helper";
            manifest["path"] = InstalledExe;
            manifest["type"] = "stdio";
            manifest["allowed_extensions"] = new[] { Program.ExtensionId };
            string manifestPath = Path.Combine(InstallDir, HostName + ".json");
            // No byte-order mark: the browser's JSON reader rejects it.
            File.WriteAllText(manifestPath, new JavaScriptSerializer().Serialize(manifest), new UTF8Encoding(false));
            foreach (string k in HostKeys)
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(k))
                    key.SetValue("", manifestPath);

            InstallResult result = new InstallResult();
            result.XpiPath = Path.Combine(InstallDir, XpiFile);
            WriteResource(XpiFile, result.XpiPath);

            result.PluginInBetterDiscord = Directory.Exists(BetterDiscordDir);
            if (result.PluginInBetterDiscord) Directory.CreateDirectory(PluginsDir);
            result.PluginPath = Path.Combine(result.PluginInBetterDiscord ? PluginsDir : InstallDir, PluginFile);
            WriteResource(PluginFile, result.PluginPath);

            // Show up in Windows' Installed apps, so it can be removed from there.
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                key.SetValue("DisplayName", "Custom Presence");
                key.SetValue("DisplayVersion", BuildInfo.Version);
                key.SetValue("Publisher", "TheRealestNwah");
                key.SetValue("DisplayIcon", InstalledExe);
                key.SetValue("InstallLocation", InstallDir);
                key.SetValue("UninstallString", "\"" + InstalledExe + "\" /uninstall");
                key.SetValue("URLInfoAbout", "https://github.com/TheRealestNwah/custom-presence");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", (int)(new FileInfo(InstalledExe).Length / 1024), RegistryValueKind.DWord);
            }
            return result;
        }

        /** Removes everything Install added. Plugin settings (CustomPresence.config.json) are kept. */
        public static void Uninstall()
        {
            StopRunningHelpers();
            foreach (string k in HostKeys) Registry.CurrentUser.DeleteSubKeyTree(k, false);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
            DeleteIfExists(Path.Combine(PluginsDir, PluginFile));

            if (!Directory.Exists(InstallDir)) return;
            if (SamePath(Assembly.GetExecutingAssembly().Location, InstalledExe))
            {
                // A running exe can't delete itself: remove the folder a moment after this exits.
                ProcessStartInfo cmd = new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + InstallDir + "\"");
                cmd.CreateNoWindow = true;
                cmd.UseShellExecute = false;
                Process.Start(cmd);
            }
            else Directory.Delete(InstallDir, true);
        }

        /** The browser keeps the installed helper running; stop it so its exe can be replaced. The extension reconnects. */
        static void StopRunningHelpers()
        {
            int me = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcessesByName("CustomPresence"))
            {
                try
                {
                    if (p.Id != me && SamePath(p.MainModule.FileName, InstalledExe))
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                }
                catch (Exception) { }
                finally { p.Dispose(); }
            }
        }

        /** Firefox and Waterfox installs, from the list Windows keeps for "default browser". */
        public static List<Browser> FindBrowsers()
        {
            List<Browser> found = new List<Browser>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (RegistryHive hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
                foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                {
                    try
                    {
                        using (RegistryKey root = RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey clients = root.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet"))
                        {
                            if (clients == null) continue;
                            foreach (string sub in clients.GetSubKeyNames())
                                using (RegistryKey b = clients.OpenSubKey(sub))
                                using (RegistryKey command = clients.OpenSubKey(sub + @"\shell\open\command"))
                                {
                                    string name = (b == null ? null : b.GetValue("") as string) ?? sub;
                                    if (command == null) continue;
                                    if (name.IndexOf("Firefox", StringComparison.OrdinalIgnoreCase) < 0 && name.IndexOf("Waterfox", StringComparison.OrdinalIgnoreCase) < 0) continue;
                                    string exe = ExeFromCommand(command.GetValue("") as string);
                                    if (exe == null || !File.Exists(exe) || !seen.Add(exe)) continue;
                                    Browser browser = new Browser();
                                    browser.Name = name;
                                    browser.Exe = exe;
                                    found.Add(browser);
                                }
                        }
                    }
                    catch (Exception) { }
                }
            return found;
        }

        /** "C:\Program Files\Mozilla Firefox\firefox.exe" -osint -url "%1"  →  C:\Program Files\Mozilla Firefox\firefox.exe */
        static string ExeFromCommand(string command)
        {
            if (string.IsNullOrEmpty(command)) return null;
            command = command.Trim();
            if (command.StartsWith("\""))
            {
                int end = command.IndexOf('"', 1);
                return end > 1 ? command.Substring(1, end - 1) : null;
            }
            int exe = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            return exe > 0 ? command.Substring(0, exe + 4) : null;
        }

        /** Opens the extension in the browser, which asks whether to add it. */
        public static void OpenInBrowser(Browser browser, string xpiPath)
        {
            ProcessStartInfo start = new ProcessStartInfo(browser.Exe, "\"" + new Uri(xpiPath).AbsoluteUri + "\"");
            start.UseShellExecute = false;
            Process.Start(start);
        }

        /** Opens Explorer with the file selected. */
        public static void ShowInExplorer(string path)
        {
            Process.Start("explorer.exe", "/select,\"" + path + "\"");
        }

        static void WriteResource(string name, string path)
        {
            using (Stream from = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (FileStream to = File.Create(path))
                from.CopyTo(to);
        }

        static void DeleteIfExists(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }

        static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }
    }
}
