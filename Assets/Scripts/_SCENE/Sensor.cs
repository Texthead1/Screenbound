using System;
using System.Security.Principal;
using ManagedWinapi.Windows;
using UnityEngine;

public enum SensorDirection
{
    Right = 0,
    Up = 64,
    Left = 128,
    Down = 192
}

public enum ShiftType
{
    Extention = 1,
    Regression = -1,
}

[Flags]
public enum VisualizeMode
{
    None = 0x00,
    Height = 0x01,
    Width = 0x02,
    Height2 = 0x04,
    Width2 = 0x08,
    Both = Height | Width,
    Both2 = Height2 | Width2,
    BothHeight = Height | Height2,
    BothWidth = Width | Width2,
    All = BothHeight | BothWidth
}

// The info to be returned from the sensor
public struct SensorReturnData
{
    public int Distance;
    public byte Angle;
    public Vector2Int TilePos;

    public SensorReturnData(int distance, byte angle, Vector2Int pos)
    {
        Distance = distance;
        Angle = angle;
        TilePos = pos;
    }
}

public static class SensorExtentions
{
    public static bool Found(this RaycastHit2D ray) => ray.transform != null;
}

public class Sensor
{
    public static VisualizeMode VisualizeMode;

    public Vector2 Position;
    public SensorDirection Direction;
    public int LayerMask;

    public Sensor(Vector2 position, SensorDirection direction, int layerMask)
    {
        Position = position;
        Direction = direction;
        LayerMask = layerMask;
    }

    // Moves the sensor 16 pixels in or away from a given direction
    void Shift(ShiftType shiftType, SensorDirection direction) => Position += new Vector2(ScreenMath.Cos((byte)direction) / 16f, ScreenMath.Sin((byte)direction) / 16f) * (int)shiftType;

    public SensorReturnData Check()
    {
        Vector2Int cachePos = new Vector2Int(Mathf.RoundToInt(Position.x), Mathf.RoundToInt(Position.y));
        Vector2 rayDir = new Vector2(ScreenMath.Cos((byte)Direction) / -256f, ScreenMath.Sin((byte)Direction) / -256f);

        RaycastHit2D target0 = Physics2D.Raycast(Position, rayDir, 0.1f, LayerMask);

        byte index, angle = 0;
        int distance = 0, difference = 0;

        Vector2Int foundPos = cachePos;

        // If we've found a tile in the first pass, then calculate the correct distance, and afterward figure out what to further do
        if (target0.Found())
        {
            if (target0.transform.gameObject.layer == UnityEngine.LayerMask.NameToLayer("Screen Windows"))
            {
                ScreenWindow window = target0.transform.GetComponent<ScreenWindow>();
                angle = 0xFF;

                switch (Direction)
                {
                    case SensorDirection.Left:
                        difference = cachePos.x - window.bounds.Right;
                        break;

                    case SensorDirection.Right:
                        difference = window.bounds.Left - cachePos.x;
                        break;

                    case SensorDirection.Down:
                        difference = (int)(cachePos.y - ScreenMath.AdjustY(window.bounds.Top));
                        break;

                    case SensorDirection.Up:
                        difference = (int)(ScreenMath.AdjustY(window.bounds.Bottom) - cachePos.y);
                        break;
                }
            }
            else
            {
                foundPos = new Vector2Int(Mathf.RoundToInt(target0.transform.position.x), Mathf.RoundToInt(target0.transform.position.y));
                Tile tile = target0.transform.GetComponent<Tile>();

                angle = tile.angle;

                switch (Direction)
                {
                    case SensorDirection.Left:
                        index = (byte)(Mathf.RoundToInt(cachePos.y) - foundPos.y);

                        if (tile.FlipX)
                            distance = tile.WidthArray[index];
                        else if (tile.WidthArray[index] == 0)
                            distance = 0;
                        else
                            distance = 16;

                        difference = cachePos.x - foundPos.x - distance;
                        break;

                    case SensorDirection.Right:
                        index = (byte)(Mathf.RoundToInt(cachePos.y) - foundPos.y);

                        if (!tile.FlipX)
                            distance = tile.WidthArray[index];
                        else if (tile.WidthArray[index] == 0)
                            distance = 0;
                        else
                            distance = 16;

                        difference = foundPos.x - cachePos.x + (15 - distance);
                        break;

                    case SensorDirection.Down:
                        index = (byte)(Mathf.RoundToInt(cachePos.x) - foundPos.x);

                        if (!tile.FlipY)
                            distance = tile.HeightArray[index];
                        else if (tile.HeightArray[index] == 0)
                            distance = 0;
                        else
                            distance = 16;

                        difference = cachePos.y - foundPos.y - distance;
                        break;

                    case SensorDirection.Up:
                        index = (byte)(Mathf.RoundToInt(cachePos.x) - foundPos.x);

                        if (tile.FlipY)
                            distance = tile.HeightArray[index];
                        else if (tile.HeightArray[index] == 0)
                            distance = 0;
                        else
                            distance = 16;

                        difference = foundPos.y - cachePos.y + (15 - distance);
                        break;
                }
            }
        }
        
        // If the distance found is nothing or a full tile, extend/regress
        if (distance == 0)
        {
            Shift(ShiftType.Extention, Direction);
            SensorReturnData extend = Recur(cachePos, out bool failed);

            if (!failed)
            {
                difference = extend.Distance;
                angle = extend.Angle;
            }
            else
                difference = 32;
        }
        else if (distance == 16)
        {
            Shift(ShiftType.Regression, Direction);
            SensorReturnData retract = Recur(cachePos, out bool failed);

            if (!failed)
            {
                difference = retract.Distance;
                angle = retract.Angle;
            }
        }
        return new SensorReturnData(difference, angle, foundPos);
    }

    SensorReturnData Recur(Vector2Int pos, out bool failed)
    {
        Vector2Int cachePos = pos;
        Vector2 rayDir = new Vector2(ScreenMath.Cos((byte)Direction) / -256f, ScreenMath.Sin((byte)Direction) / -256f);

        RaycastHit2D target0 = Physics2D.Raycast(Position, rayDir, 0.1f, LayerMask);
        failed = true;

        byte index, angle = 0;
        int distance = 0, difference = 0;
        Vector2Int foundPos = cachePos;

        // Find a new tile after the original, get the distance, same calculations etc...
        if (target0.Found())
        {
            failed = false;

            if (target0.transform.gameObject.layer == UnityEngine.LayerMask.NameToLayer("Screen Windows"))
            {
                ScreenWindow window = target0.transform.GetComponent<ScreenWindow>();
                angle = 0xFF;

                switch (Direction)
                {
                    case SensorDirection.Left:
                        difference = cachePos.x - window.bounds.Right;
                        break;

                    case SensorDirection.Right:
                        difference = window.bounds.Left - cachePos.x;
                        break;

                    case SensorDirection.Down:
                        difference = (int)(cachePos.y - ScreenMath.AdjustY(window.bounds.Top));
                        break;

                    case SensorDirection.Up:
                        difference = (int)(ScreenMath.AdjustY(window.bounds.Bottom) - cachePos.y);
                        break;
                }
            }
            else
            {
                foundPos = new Vector2Int(Mathf.RoundToInt(target0.transform.position.x), Mathf.RoundToInt(target0.transform.position.y));
                Tile tile = target0.transform.GetComponent<Tile>();

                angle = tile.angle;

                switch (Direction)
                {
                    case SensorDirection.Left:
                        index = (byte)(Mathf.RoundToInt(cachePos.y) - foundPos.y);

                        if (tile.FlipX)
                            distance = tile.WidthArray[index];
                        else if (tile.WidthArray[index] == 0)
                            distance = 0;
                        else
                            distance = 16;

                        difference = cachePos.x - foundPos.x - distance;
                        break;

                    case SensorDirection.Right:
                        index = (byte)(Mathf.RoundToInt(cachePos.y) - foundPos.y);

                        if (!tile.FlipX)
                            distance = tile.WidthArray[index];
                        else if (tile.WidthArray[index] == 0)
                            distance = 0;
                        else
                            distance = 16;

                        difference = foundPos.x - cachePos.x + (15 - distance);
                        break;

                    case SensorDirection.Down:
                        index = (byte)(Mathf.RoundToInt(cachePos.x) - foundPos.x);

                        if (!tile.FlipY)
                            distance = tile.HeightArray[index];
                        else if (tile.HeightArray[index] == 0)
                            distance = 0;
                        else
                            distance = 16;

                        difference = cachePos.y - foundPos.y - distance;
                        break;

                    case SensorDirection.Up:
                        index = (byte)(Mathf.RoundToInt(cachePos.x) - foundPos.x);

                        if (tile.FlipY)
                            distance = tile.HeightArray[index];
                        else if (tile.HeightArray[index] == 0)
                            distance = 0;
                        else
                            distance = 16;

                        difference = foundPos.y - cachePos.y + (15 - distance);
                        break;
                }
            }
        }
        return new SensorReturnData(difference, angle, foundPos);
    }
}