using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ButtracersInstaller
{
    internal static class SteamDetector
    {
        public static bool IsValidGameDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                return false;

            string exe = Path.Combine(dir, "BUTTRACERS.exe");
            string dll = Path.Combine(dir, "BUTTRACERS_Data", "Managed", "Buttracers.dll");
            return File.Exists(exe) && File.Exists(dll);
        }

        public static string DetectPrimaryGameDir()
        {
            List<string> found = DetectAllGameDirs();
            return found.Count > 0 ? found[0] : string.Empty;
        }

        public static List<string> DetectAllGameDirs()
        {
            List<string> candidates = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Current executable directory & parent
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                AddCandidate(candidates, seen, baseDir);
                DirectoryInfo parent = Directory.GetParent(baseDir);
                if (parent != null)
                    AddCandidate(candidates, seen, parent.FullName);
            }
            catch { }

            // 2. Steam Registry + libraryfolders.vdf
            List<string> steamRoots = GetSteamRoots();
            for (int i = 0; i < steamRoots.Count; i++)
            {
                string root = steamRoots[i];
                AddCandidate(candidates, seen, Path.Combine(root, "steamapps", "common", "Buttracers"));

                string vdfPath = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdfPath))
                {
                    try
                    {
                        string content = File.ReadAllText(vdfPath);
                        MatchCollection matches = Regex.Matches(content, "\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase);
                        foreach (Match m in matches)
                        {
                            string libPath = m.Groups[1].Value.Replace("\\\\", "\\");
                            AddCandidate(candidates, seen, Path.Combine(libPath, "steamapps", "common", "Buttracers"));
                        }
                    }
                    catch { }
                }
            }

            // 3. Common drive fallback scan
            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                for (int i = 0; i < drives.Length; i++)
                {
                    if (!drives[i].IsReady || drives[i].DriveType != DriveType.Fixed)
                        continue;

                    string root = drives[i].RootDirectory.FullName;
                    AddCandidate(candidates, seen, Path.Combine(root, "SteamLibrary", "steamapps", "common", "Buttracers"));
                    AddCandidate(candidates, seen, Path.Combine(root, "Steam", "steamapps", "common", "Buttracers"));
                    AddCandidate(candidates, seen, Path.Combine(root, "Program Files (x86)", "Steam", "steamapps", "common", "Buttracers"));
                    AddCandidate(candidates, seen, Path.Combine(root, "Program Files", "Steam", "steamapps", "common", "Buttracers"));
                    AddCandidate(candidates, seen, Path.Combine(root, "Games", "Buttracers"));
                }
            }
            catch { }

            List<string> valid = new List<string>();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (IsValidGameDir(candidates[i]))
                    valid.Add(candidates[i]);
            }
            return valid;
        }

        private static void AddCandidate(List<string> list, HashSet<string> seen, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            try
            {
                string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (seen.Add(full))
                    list.Add(full);
            }
            catch { }
        }

        private static List<string> GetSteamRoots()
        {
            List<string> roots = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            TryAddRegistryPath(roots, seen, Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath");
            TryAddRegistryPath(roots, seen, Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath");
            TryAddRegistryPath(roots, seen, Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath");
            return roots;
        }

        private static void TryAddRegistryPath(List<string> roots, HashSet<string> seen, RegistryKey hive, string subKey, string valueName)
        {
            try
            {
                using (RegistryKey key = hive.OpenSubKey(subKey))
                {
                    if (key == null)
                        return;
                    string val = key.GetValue(valueName) as string;
                    if (string.IsNullOrWhiteSpace(val))
                        return;
                    string norm = Path.GetFullPath(val.Replace('/', '\\'));
                    if (Directory.Exists(norm) && seen.Add(norm))
                        roots.Add(norm);
                }
            }
            catch { }
        }
    }
}
