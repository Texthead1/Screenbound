using System.Collections.Generic;
using System.IO;
using UnityEngine;

public struct CharConfig
{
    public string Name;
    public Color[] Palette;
    public Color[] SuperPalette0;
    public Color[] SuperPalette1;

    public CharConfig(string name)
    {
        Name = name;
        Palette = new Color[32];
        SuperPalette0 = new Color[32];
        SuperPalette1 = new Color[32];
    }

    public bool ParsePalette(string[] colors, ref Color[] dest)
    {
        bool flag = true;

        for (int i = 0; i < colors.Length; i++)
        {
            string hex = colors[i].Trim();

            if (ColorUtility.TryParseHtmlString("#" + hex, out Color col))
                dest[i] = col;
            else
                flag = false;
        }
        return flag;
    }
}

public class CharacterImporter
{
    public static string charPath = "Characters";
    public static string configName = "config";
    public static string configExt = ".txt";

    public static List<CharConfig> CharacterConfigs = new List<CharConfig>();

    /*static CharacterImporter()
    {
        InitChars();
    }
    */

    public static void InitChars()
    {
        string characterPath = Path.Combine(Application.streamingAssetsPath, charPath);

        string[] dirs = Directory.GetDirectories(characterPath, "*", SearchOption.TopDirectoryOnly);
        
        foreach (string dir in dirs)
        {
            string configPath = Path.Combine(dir, configName + configExt);

            // Check if a config file exists in our directory
            if (File.Exists(configPath))
            {
                StreamReader sr = new StreamReader(configPath);
                string[] lines = sr.ReadToEnd().Split("\n");

                bool validFile = false;

                foreach (string _line in lines)
                {
                    // Find that the file has a name so we can construct player at least
                    if (KeyValid("name", _line, out string name))
                    {
                        CharConfig character = new CharConfig(name);
                        validFile = true;

                        Debug.Log($"began constructing {name}");

                        bool flag = false;
                        bool flag2 = false;
                        bool flag3 = false;

                        // Obtain the basic, super0, and super1 palettes for this player
                        foreach (string line in lines)
                        {
                            if (KeyValid("palette", line, out string[] palette))
                            {
                                if (flag)
                                    Debug.LogWarning("duplicate key: palette");
                                
                                flag = character.ParsePalette(palette, ref character.Palette);
                            }

                            else if (KeyValid("super0", line, out string[] super0))
                            {
                                if (flag2)
                                    Debug.LogWarning("duplicate key: super0");

                                flag2 = character.ParsePalette(super0, ref character.SuperPalette0);
                            }

                            else if (KeyValid("super1", line, out string[] super1))
                            {
                                if (flag3)
                                    Debug.LogWarning("duplicate key: super1");

                                flag3 = character.ParsePalette(super1, ref character.SuperPalette1);
                            }
                        }

                        if (flag && flag2 && flag3)
                        {
                            Debug.Log($"Successfully constructed {name}");
                            CharacterConfigs.Add(character);
                        }
                        else
                        {
                            Debug.LogError($"Unable to construct player from {configPath}");
                            // Garbage disposal releases this
                        }
                        break;
                    }
                }

                if (!validFile)
                    Debug.LogError($"No valid config file found in {dir}");
            }
            else
                Debug.LogWarning($"No character config found in {dir}");
        }
    }

    public static bool KeyValid(string key, string line, out string target)
    {
        string fullKey = $"{key} = ";

        if (line.StartsWith(fullKey))
        {
            target = line.Replace(fullKey, "").Trim();
            return true;
        }

        target = null;
        return false;
    }

    public static bool KeyValid(string key, string line, out string[] target)
    {
        string fullKey = $"{key} = ";

        if (line.StartsWith(fullKey))
        {
            target = line.Replace(fullKey, "").Split(", ");
            return true;
        }

        target = null;
        return false;
    }
}