using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using PimDeWitte.UnityMainThreadDispatcher;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityRawInput;

public class Window : MonoBehaviour
{
    [SerializeField]
    private Sprite ActiveSprite, InactiveSprite;

    [SerializeField]
    private int dragPadding, resizePadding;

    public bool dragging;

    public bool resizable = true;

    public Vector2 minSize;

    private Vector2 prevMousePosition, internalWindowSize, resizeOffset;

    [Flags]
    public enum ResizeMode
    {
        None = 0,
        Top = 1,
        Left = 2,
        Right = 4,
        Bottom = 8,
        TopLeft = Top | Left,
        TopRight = Top | Right,
        BottomLeft = Bottom | Left,
        BottomRight = Bottom | Right
    }

    public enum WindowsCursor
    {
        StandardArrow = 32512,
        DoublePointedArrowPointingNorthwestAndSoutheast = 32642,
        DoublePointedArrowPointingNortheastAndSouthwest = 32643,
        DoublePointedArrowPointingWestAndEast = 32644,
        DoublePointedArrowPointingNorthAndSouth = 32645,
    }

    private ResizeMode resizeMode;

    [DllImport("user32.dll", EntryPoint = "SetCursor")]
    public static extern IntPtr SetCursor(IntPtr hCursor);

    [DllImport("user32.dll", EntryPoint = "LoadCursor")]
    public static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);

    private void OnEnable()
    {
        RawInput.OnKeyDown += OnKeyPress;
        RawInput.OnKeyUp += OnKeyRelease;
    }

    private void OnDisable()
    {
        RawInput.OnKeyDown -= OnKeyPress;
        RawInput.OnKeyUp -= OnKeyRelease;
    }

    private void Start()
    {
        internalWindowSize = gameObject.GetComponent<RectTransform>().sizeDelta;
    }

    private void Update()
    {
        if (dragging)
        {
            Vector2 mouseDiff = new Vector2(Input.mousePosition.x - prevMousePosition.x, Input.mousePosition.y - prevMousePosition.y);
            transform.position = new Vector3(transform.position.x + mouseDiff.x, transform.position.y + mouseDiff.y);
            prevMousePosition = Input.mousePosition;
            SetCursor(LoadCursor(IntPtr.Zero, (int)WindowsCursor.StandardArrow));
            return;
        }

        Vector2 offset = new Vector2(Input.mousePosition.x - transform.position.x, transform.position.y - Input.mousePosition.y);

        if (!resizable)
        {
            resizeMode = ResizeMode.None;
            return;
        }

        if (resizeMode != ResizeMode.None)
        {
            Vector2 prevPosition = transform.position;

            if (resizeMode.HasFlag(ResizeMode.Top))
            {
                transform.position = new Vector3(transform.position.x, Mathf.Max(Input.mousePosition.y + resizeOffset.y, transform.position.y - internalWindowSize.y + minSize.y),  transform.position.z);
                internalWindowSize = new Vector2(internalWindowSize.x, internalWindowSize.y + (transform.position.y - prevPosition.y));
            }
            else if (resizeMode.HasFlag(ResizeMode.Bottom))
                internalWindowSize = new Vector2(internalWindowSize.x, transform.position.y - Input.mousePosition.y + resizeOffset.y);

            if (resizeMode.HasFlag(ResizeMode.Left))
            {
                transform.position = new Vector3(Mathf.Min(Input.mousePosition.x - resizeOffset.x, transform.position.x + internalWindowSize.x - minSize.x), transform.position.y,  transform.position.z);
                internalWindowSize = new Vector2(internalWindowSize.x - (transform.position.x - prevPosition.x), internalWindowSize.y);
            }
            else if (resizeMode.HasFlag(ResizeMode.Right))
                internalWindowSize = new Vector2(Input.mousePosition.x - transform.position.x + resizeOffset.x, internalWindowSize.y);

            gameObject.GetComponent<RectTransform>().sizeDelta = Vector2.Max(internalWindowSize, minSize);
            SetCursorFromResizeMode(resizeMode);
            return;
        }

        PointerEventData pointer = new PointerEventData(EventSystem.current);
        pointer.position = new Vector2(Input.mousePosition.x, Input.mousePosition.y - 1);

        List<RaycastResult> raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, raycastResults);

        ResizeMode hoverResizeMode = ResizeMode.None;

        if (!RawInput.IsKeyDown(RawKey.LeftButton) && raycastResults.Count > 0 && raycastResults[0].gameObject == gameObject)
            SetResizeModeFromOffset(offset, ref hoverResizeMode);

        ResizeMode setResizeCursor = (resizeMode != ResizeMode.None) ? resizeMode : hoverResizeMode;
        
        SetCursorFromResizeMode(setResizeCursor);
    }

    private void OnKeyPress(RawKey key)
    {
        if (key == RawKey.LeftButton || key == RawKey.RightButton)
        {
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                PointerEventData pointer = new PointerEventData(EventSystem.current);
                pointer.position = new Vector2(Input.mousePosition.x, Input.mousePosition.y - 1);

                List<RaycastResult> raycastResults = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, raycastResults);

                if (raycastResults.Count <= 0 || raycastResults[0].gameObject != gameObject)
                {
                    gameObject.GetComponent<Image>().sprite = InactiveSprite;
                    return;
                }

                Vector2 offset = new Vector2(Input.mousePosition.x - transform.position.x, transform.position.y - Input.mousePosition.y);

                transform.SetAsLastSibling();
                gameObject.GetComponent<Image>().sprite = ActiveSprite;

                prevMousePosition = Input.mousePosition;

                if (resizable)
                    SetResizeModeFromOffset(offset, ref resizeMode);
                
                if (resizeMode == ResizeMode.None)
                {
                    if (offset.y <= dragPadding)
                        dragging = true;

                    return;
                }

                SetCursorFromResizeMode(resizeMode);
                Vector2 windowSize = gameObject.GetComponent<RectTransform>().sizeDelta;
                resizeOffset = new Vector2(Mathf.Min(offset.x, Mathf.Abs(offset.x - windowSize.x)), Mathf.Min(offset.y, Mathf.Abs(offset.y - windowSize.y)));
            });
        }
    }

    private void SetResizeModeFromOffset(Vector2 offset, ref ResizeMode resizeMode)
    {
        Vector2 windowSize = gameObject.GetComponent<RectTransform>().sizeDelta;

        if (offset.x <= resizePadding)
            resizeMode |= ResizeMode.Left;
        else if (windowSize.x - offset.x <= resizePadding)
            resizeMode |= ResizeMode.Right;

        if (offset.y <= resizePadding)
            resizeMode |= ResizeMode.Top;
        else if (windowSize.y - offset.y <= resizePadding)
            resizeMode |= ResizeMode.Bottom;
    }

    private void SetCursorFromResizeMode(ResizeMode resizeMode)
    {
        switch (resizeMode)
        {
            case ResizeMode.Top:
            case ResizeMode.Bottom:
                SetCursor(LoadCursor(IntPtr.Zero, (int)WindowsCursor.DoublePointedArrowPointingNorthAndSouth));
                break;

            case ResizeMode.Left:
            case ResizeMode.Right:
                SetCursor(LoadCursor(IntPtr.Zero, (int)WindowsCursor.DoublePointedArrowPointingWestAndEast));
                break;

            case ResizeMode.TopLeft:
            case ResizeMode.BottomRight:
                SetCursor(LoadCursor(IntPtr.Zero, (int)WindowsCursor.DoublePointedArrowPointingNorthwestAndSoutheast));
                break;

            case ResizeMode.TopRight:
            case ResizeMode.BottomLeft:
                SetCursor(LoadCursor(IntPtr.Zero, (int)WindowsCursor.DoublePointedArrowPointingNortheastAndSouthwest));
                  break;
        }
    }

    private void OnKeyRelease(RawKey key)
    {
        dragging = false;
        resizeOffset = Vector2.zero;
        resizeMode = ResizeMode.None;
    }
}