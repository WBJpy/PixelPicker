using System;
using System.Drawing;
using System.IO;

namespace PixelPicker
{
    internal static class Settings
    {
        public static string Hotkey = "Ctrl+Shift+P";
        public static Point Location = Point.Empty;
        public static bool TopMost = false;

        private static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PixelPicker"); }
        }

        private static string FilePath
        {
            get { return Path.Combine(Dir, "settings.txt"); }
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return;

                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0)
                        continue;

                    string key = line.Substring(0, i).Trim();
                    string value = line.Substring(i + 1).Trim();

                    if (key == "hotkey" && value.Length > 0)
                        Hotkey = value;
                    else if (key == "topmost")
                        TopMost = value == "1";
                    else if (key == "x" || key == "y")
                    {
                        int n;
                        if (int.TryParse(value, out n))
                        {
                            if (key == "x") Location.X = n;
                            else Location.Y = n;
                        }
                    }
                }
            }
            catch
            {
            }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                using (StreamWriter writer = new StreamWriter(FilePath, false))
                {
                    writer.WriteLine("hotkey=" + Hotkey);
                    writer.WriteLine("topmost=" + (TopMost ? "1" : "0"));
                    writer.WriteLine("x=" + Location.X);
                    writer.WriteLine("y=" + Location.Y);
                }
            }
            catch
            {
            }
        }
    }
}
