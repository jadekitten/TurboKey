using System;
using System.Diagnostics;
using System.IO;

namespace TurboKey
{
    /// <summary>Turns HidHide's device hiding ("cloak") on and off through its command-line tool.</summary>
    public static class HidHide
    {
        static readonly object Gate = new object();

        static string Cli => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                                          @"Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe");

        public static bool Installed => File.Exists(Cli);

        /// <summary>Last state we set: null = never touched (so exit doesn't change anything).</summary>
        public static bool? State { get; private set; }

        public static bool SetCloak(bool on, int timeoutMs = 4000)
        {
            if (!Installed) return false;
            lock (Gate)
            {
                // Re-register TurboKey every time we hide, so it can still read the real pad even if the exe was moved.
                string args = on ? $"--app-reg \"{Environment.ProcessPath}\" --cloak-on" : "--cloak-off";
                try
                {
                    using var p = Process.Start(new ProcessStartInfo(Cli, args)
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                    });
                    if (p == null || !p.WaitForExit(timeoutMs)) return false;
                    if (p.ExitCode != 0) return false;
                    State = on;
                    return true;
                }
                catch { return false; }
            }
        }
    }
}
