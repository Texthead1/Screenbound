using UnityEngine;
using System;
using System.Linq;

// Merge with Assets/Scripts/GFX.cs?
public class ColorReplacer : MonoBehaviour
{
    // Should in future auto-obtain the material attached to the GFX
    [SerializeField]
    private GFX gfx;

    [Range(0, 1)]
    public float transitionPhase;

    public Color[] colors = new Color[32];
    public Color[] replace = new Color[32];

    public void Start()
    {
        CharacterImporter.InitChars();
        colors = CharacterImporter.CharacterConfigs[0].Palette;
        replace = CharacterImporter.CharacterConfigs[0].SuperPalette0;

        gfx = transform.Find("GFX").GetComponent<GFX>();
    }

    // We essentially need to use a fixed array size as shaders only support runtime constants
    void Update()
    {
        Color[] bufColArr = colors.Where(c => c.a == 1).ToArray();
        int count = bufColArr.Length;

        // Sort colors into a buffer to order non-null colors first and only iterate them, discarding empty colors that the shader will ignore anyways to help performance
        Color[] filteredList = new Color[32];
        Array.Copy(bufColArr, filteredList, count);

        gfx.Phase = transitionPhase;

        // The iterate count in the shader, the color keys that belong to the original palette, and the modified color values that the shader will output
        gfx.mat.SetInt("_ColorCount", count);
        gfx.mat.SetColorArray("_OriginalColors", filteredList);

        // Filter replacement colors as well, assuming they follow the same order (or a similar one that would have the same results)
        bufColArr = replace.Where(c => c.a == 1).ToArray();
        filteredList = new Color[32];
        Array.Copy(bufColArr, filteredList, bufColArr.Length);

        gfx.mat.SetColorArray("_ReplaceColors", filteredList);
    }
}
