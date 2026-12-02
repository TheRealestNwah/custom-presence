// CustomPresence-Setup.exe, built by scripts/build-setup.mjs with the C# compiler that ships with
// Windows (.NET Framework 4), so users need nothing else installed.
//
// One exe, two jobs:
//  - Double-clicked: the installer. Shows a welcome screen, then puts the plugin in BetterDiscord's
//    plugins folder, copies itself to %LOCALAPPDATA%\CustomPresence and registers itself as the
//    browser helper, and offers to open the extension in Firefox or Waterfox.
//  - Started by the browser (native messaging passes the extension id as an argument): the helper.
//    See Helper.cs.
using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace CustomPresence
{
    static class Program
    {
        public const string ExtensionId = "custom-presence@therealestnwah";

        [STAThread]
        static int Main(string[] args)
        {
            foreach (string a in args)
            {
                // Firefox starts a native-messaging host with the manifest path and the extension id.
                if (a == ExtensionId || a.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    return Helper.Run();
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool uninstall = Array.Exists(args, a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase));
            Application.Run(new SetupForm(uninstall));
            return 0;
        }
    }
}
