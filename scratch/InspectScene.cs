using System;
using System.IO;
using System.Text.RegularExpressions;

class Program
{
    static void Main()
    {
        string text = File.ReadAllText("Assets/Scenes/MainScene.unity");
        // Find InteriorPanel GameObject
        Match mPanel = Regex.Match(text, @"--- !u!1 &(\d+)\r?\nGameObject:\r?\n[\s\S]*?m_Name: InteriorPanel");
        if (mPanel.Success)
        {
            string panelGoId = mPanel.Groups[1].Value;
            Console.WriteLine("InteriorPanel GO ID: " + panelGoId);

            // Find its RectTransform
            Match mRect = Regex.Match(text, @"--- !u!224 &(\d+)\r?\nRectTransform:\r?\n[\s\S]*?m_GameObject: \{fileID: " + panelGoId + @"\}");
            if (mRect.Success)
            {
                string panelRectId = mRect.Groups[1].Value;
                Console.WriteLine("InteriorPanel RectTransform ID: " + panelRectId);

                // Find all RectTransforms whose m_Father is panelRectId
                MatchCollection children = Regex.Matches(text, @"--- !u!224 &(\d+)\r?\nRectTransform:\r?\n[\s\S]*?m_GameObject: \{fileID: (\d+)\}[\s\S]*?m_Father: \{fileID: " + panelRectId + @"\}");
                foreach (Match child in children)
                {
                    string childRectId = child.Groups[1].Value;
                    string childGoId = child.Groups[2].Value;

                    // Find GameObject name
                    Match goMatch = Regex.Match(text, @"--- !u!1 &" + childGoId + @"\r?\nGameObject:\r?\n[\s\S]*?m_Name: ([^\r\n]+)");
                    string goName = goMatch.Success ? goMatch.Groups[1].Value : "Unknown";
                    Console.WriteLine($"Child: {goName} (GO: {childGoId}, Rect: {childRectId})");

                    // Find Button component on this GO if any
                    Match btnMatch = Regex.Match(text, @"--- !u!114 &(\d+)\r?\nMonoBehaviour:\r?\n[\s\S]*?m_GameObject: \{fileID: " + childGoId + @"\}[\s\S]*?m_OnClick:\r?\n([\s\S]*?)(?=\r?\n  m_\w+:|\r?\n---)");
                    if (btnMatch.Success)
                    {
                        Console.WriteLine("  Button onClick:\n" + btnMatch.Groups[2].Value);
                    }
                }
            }
        }
    }
}
