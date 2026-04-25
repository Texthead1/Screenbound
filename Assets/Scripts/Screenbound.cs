using System;
using System.Collections.Generic;
using UnityEngine;
using UnityRawInput;

public sealed class Screenbound
{
    public static class Info
    {
        public static uint objectsCreated;
    }

    public static List<ScreenWindow> hwnds = new List<ScreenWindow>();

    public static bool playSounds = true;

    public static bool showDebug, standOnScreenBottom, infiniteLives, objectTest, isPaused;

    public static ScreenboundMode screenboundMode;

    public ScreenObject Player, Player2;

    public enum ScreenboundMode
    {
        Solid,
        Ignore,
        Wrap,
        Rebound
    }

    public enum CollisionMode
    {
        Floor,
        RWall,
        Ceiling,
        LWall
    }

    // Stores ScreenObject/ScreenEffect prefabs on their respective first call so we don't have to reload them from Resources every time
    private static Dictionary<string, object> resourceCache = new Dictionary<string, object>();

    public static void Reset()
    {
        Debug.Log("reset");
    }

    public static void Pause()
    {
        Time.timeScale = 0;
        isPaused = true;
        Debug.Log("paused");
    }

    public static void Unpause()
    {
        Time.timeScale = 1;
        isPaused = false;
        Debug.Log("unpaused");
    }

    public static bool GetKeyDown(RawKey key) => RawInput.IsKeyDown(key);

    public static bool GetKeyPressed(RawKey key) => ScreenManager.pressedKeys.Contains(key);

    public static T CreateObject<T>(int x = 0, int y = 0, string prefabPath = null, bool useCache = true) where T : ScreenObject
    {
        string key = prefabPath ?? typeof(T).Name;

        T go;
        if (useCache && resourceCache.TryGetValue(key, out object resource))
        {
            Info.objectsCreated++;

            go = GameObject.Instantiate((T)resource, new Vector3(x, ScreenMath.AdjustY(y)), Quaternion.identity);
            go.name = typeof(T).Name;
            return go;
        }
        resource = Resources.Load<T>("ScreenObjects/" + key);
        resourceCache.Add(key, resource);
        Debug.Log($"ScreenObject \"{key}\" loaded for the first time. Now cached");

        Info.objectsCreated++;

        go = GameObject.Instantiate((T)resource, new Vector3(x, ScreenMath.AdjustY(y)), Quaternion.identity);
        go.name = typeof(T).Name;
        return go;
    }

    public static T CreateEffect<T>(string prefabPath = null, bool useCache = true) where T : ScreenEffect
    {
        string key = prefabPath ?? typeof(T).Name;
        
        if (useCache && resourceCache.TryGetValue(key, out object resource))
            return GameObject.Instantiate((T)resource);

        resource = Resources.Load<T>("ScreenEffects/" + key);
        resourceCache.Add(key, resource);
        Debug.Log($"ScreenEffect \"{key}\" loaded for the first time. Now cached");

        return GameObject.Instantiate((T)resource);
    }
}

public static class ScreenMath
{
    public static int SubpixelsToUnits(int num) => (num < 0) ? (num - 256) / 256 : num / 256;

    public static int FloorSubpixels(int num) => (num < 0) ? (num - 256) / 256 << 8 : num / 256 << 8;

    public static float SubpixelsToDecimal(int num) => num / 256;

    public static int DecimalToSubpixels(float num) => (int)(num * 256);

    public static float HexToDegrees(byte angle) => (256 - (float)angle) / 256 * 360;

    public static short Sin(byte angle) => SINCOSLIST[angle % 256];

    public static short Cos(byte angle) => SINCOSLIST[(angle + 64) % 256];

    public static float AdjustY(float y) => Screen.height - y;

    public static int Direction(bool flag) => flag ? 1 : -1;

    public static byte PointDirection(Vector2 point)
    {
        if (point.x == 0f && point.y == 0f)
            return 0x40;

        int num = (int)Mathf.Abs(point.x);
        int num2 = (int)Mathf.Abs(point.y);
        int angle;

        if (num2 >= num)
        {
            int index = num * 0x80 / num2;
            angle = 0x40 - ANGLELIST[index];
        }
        else
        {
            int index2 = num2 * 0x80 / num;
            angle = ANGLELIST[index2];
        }

        if (point.x <= 0f)
        {
            angle = -angle;
            angle += 0x80;
        }

        if (point.y <= 0f)
        {
            angle = -angle;
            angle += 0x0100;
        }
        return (byte)angle;
    }

    public static List<short> SINCOSLIST = new List<short>
    {
        0,
        6,
        12,
        18,
        25,
        31,
        37,
        43,
        49,
        56,
        62,
        68,
        74,
        80,
        86,
        92,
        97,
        103,
        109,
        115,
        120,
        126,
        131,
        136,
        142,
        147,
        152,
        157,
        162,
        167,
        171,
        176,
        181,
        185,
        189,
        193,
        197,
        201,
        205,
        209,
        212,
        216,
        219,
        222,
        225,
        228,
        231,
        234,
        236,
        238,
        241,
        243,
        244,
        246,
        248,
        249,
        251,
        252,
        253,
        254,
        254,
        255,
        255,
        255,
        256,
        255,
        255,
        255,
        254,
        254,
        253,
        252,
        251,
        249,
        248,
        246,
        244,
        243,
        241,
        238,
        236,
        234,
        231,
        228,
        225,
        222,
        219,
        216,
        212,
        209,
        205,
        201,
        197,
        193,
        189,
        185,
        181,
        176,
        171,
        167,
        162,
        157,
        152,
        147,
        142,
        136,
        131,
        126,
        120,
        115,
        109,
        103,
        97,
        92,
        86,
        80,
        74,
        68,
        62,
        56,
        49,
        43,
        37,
        31,
        25,
        18,
        12,
        6,
        0,
        -6,
        -12,
        -18,
        -25,
        -31,
        -37,
        -43,
        -49,
        -56,
        -62,
        -68,
        -74,
        -80,
        -86,
        -92,
        -97,
        -103,
        -109,
        -115,
        -120,
        -126,
        -131,
        -136,
        -142,
        -147,
        -152,
        -157,
        -162,
        -167,
        -171,
        -176,
        -181,
        -185,
        -189,
        -193,
        -197,
        -201,
        -205,
        -209,
        -212,
        -216,
        -219,
        -222,
        -225,
        -228,
        -231,
        -234,
        -236,
        -238,
        -241,
        -243,
        -244,
        -246,
        -248,
        -249,
        -251,
        -252,
        -253,
        -254,
        -254,
        -255,
        -255,
        -255,
        -256,
        -255,
        -255,
        -255,
        -254,
        -254,
        -253,
        -252,
        -251,
        -249,
        -248,
        -246,
        -244,
        -243,
        -241,
        -238,
        -236,
        -234,
        -231,
        -228,
        -225,
        -222,
        -219,
        -216,
        -212,
        -209,
        -205,
        -201,
        -197,
        -193,
        -189,
        -185,
        -181,
        -176,
        -171,
        -167,
        -162,
        -157,
        -152,
        -147,
        -142,
        -136,
        -131,
        -126,
        -120,
        -115,
        -109,
        -103,
        -97,
        -92,
        -86,
        -80,
        -74,
        -68,
        -62,
        -56,
        -49,
        -43,
        -37,
        -31,
        -25,
        -18,
        -12,
        -6
    };

    public static List<byte> ANGLELIST = new List<byte>
    {
        0,
        0,
        0,
        0,
        1,
        1,
        1,
        1,
        1,
        1,
        2,
        2,
        2,
        2,
        2,
        2,
        3,
        3,
        3,
        3,
        3,
        3,
        3,
        4,
        4,
        4,
        4,
        4,
        4,
        5,
        5,
        5,
        5,
        5,
        5,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        7,
        7,
        7,
        7,
        7,
        7,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        9,
        9,
        9,
        9,
        9,
        9,
        10,
        10,
        10,
        10,
        10,
        10,
        10,
        11,
        11,
        11,
        11,
        11,
        11,
        11,
        12,
        12,
        12,
        12,
        12,
        12,
        12,
        13,
        13,
        13,
        13,
        13,
        13,
        13,
        14,
        14,
        14,
        14,
        14,
        14,
        14,
        15,
        15,
        15,
        15,
        15,
        15,
        15,
        16,
        16,
        16,
        16,
        16,
        16,
        16,
        17,
        17,
        17,
        17,
        17,
        17,
        17,
        17,
        18,
        18,
        18,
        18,
        18,
        18,
        18,
        19,
        19,
        19,
        19,
        19,
        19,
        19,
        19,
        20,
        20,
        20,
        20,
        20,
        20,
        20,
        20,
        21,
        21,
        21,
        21,
        21,
        21,
        21,
        21,
        21,
        22,
        22,
        22,
        22,
        22,
        22,
        22,
        22,
        23,
        23,
        23,
        23,
        23,
        23,
        23,
        23,
        23,
        24,
        24,
        24,
        24,
        24,
        24,
        24,
        24,
        24,
        25,
        25,
        25,
        25,
        25,
        25,
        25,
        25,
        25,
        25,
        26,
        26,
        26,
        26,
        26,
        26,
        26,
        26,
        26,
        27,
        27,
        27,
        27,
        27,
        27,
        27,
        27,
        27,
        27,
        28,
        28,
        28,
        28,
        28,
        28,
        28,
        28,
        28,
        28,
        28,
        29,
        29,
        29,
        29,
        29,
        29,
        29,
        29,
        29,
        29,
        29,
        30,
        30,
        30,
        30,
        30,
        30,
        30,
        30,
        30,
        30,
        30,
        31,
        31,
        31,
        31,
        31,
        31,
        31,
        31,
        31,
        31,
        31,
        31,
        32,
        32,
        32,
        32,
        32,
        32,
        32,
        0
    };
}