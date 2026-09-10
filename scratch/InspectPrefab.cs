using System;
using System.IO;
using System.Text.RegularExpressions;

class Program
{
    static void Main()
    {
        string path = "Assets/Prefabs/AR_R8_Customizer.prefab";
        if (!File.Exists(path)) { Console.WriteLine("File not found"); return; }

        string[] lines = File.ReadAllLines(path);
        string currentName = "";
        for (int i = 0; i < lines.Length; i++)
        {
            var match = Regex.Match(lines[i], @"m_Name:\s+(.+)");
            if (match.Success)
            {
                currentName = match.Groups[1].Value.Trim();
            }

            if (lines[i].Contains("m_Materials:"))
            {
                Console.WriteLine($"Renderer: {currentName}");
                for (int j = i + 1; j < Math.Min(i + 5, lines.Length); j++)
                {
                    if (lines[j].Trim().StartsWith("-"))
                    {
                        Console.WriteLine($"   {lines[j].Trim()}");
                    }
                    else if (!lines[j].Trim().StartsWith("m_"))
                    {
                        break;
                    }
                }
            }
        }
    }
}
