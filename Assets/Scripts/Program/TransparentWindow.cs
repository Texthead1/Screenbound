using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

public class TransparentWindow : MonoBehaviour
{
    private bool isClickThrough;
    public static bool isOnOpaquePixel = true;

    private float opaqueThreshold = 0.5f;

    private Camera currentCamera;
    private Texture2D colorPickerTexture;
    private IntPtr hWnd;

    private struct MARGINS
    {
        public int cxLeftWidth;
        public int cxRightWidth;
        public int cyTopHeight;
        public int cyBottomHeight;
    }

    [DllImport("User32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);

    [DllImport("User32.dll")]
    private static extern int SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("Dwmapi.dll")]
    private static extern uint DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

#if !UNITY_EDITOR
    private void Awake()
    {
        hWnd = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;

        const int GWL_STYLE = -16;
        const uint WS_POPUP = 0x80000000;

        SetWindowLong(hWnd, GWL_STYLE, WS_POPUP);
        SetClickThrough(true);

        IntPtr HWND_TOPMOST = new IntPtr(-1);

        const uint SWP_NOSIZE = 0x0001;
        const uint SWP_NOMOVE = 0x0002;
        const uint SWP_NOACTIVE = 0x0010;
        const uint SWP_SHOWWINDOW = 0x0040;

        SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVE | SWP_SHOWWINDOW);

        MARGINS margins = new MARGINS
        {
            cxLeftWidth = -1
        };

        DwmExtendFrameIntoClientArea(hWnd, ref margins);
    }

    private void SetClickThrough(bool through)
    {
        const int GWL_EXSTYLE = -20;
        const uint WS_EX_LAYERD = 0x080000;
        const uint WS_EX_TRANSPARENT = 0x00000020;
        const uint WS_EX_LEFT = 0x00000000;
        const uint WS_EX_TOOLWINDOW = 0x00000080;

        if (through)
        {
            SetWindowLong(hWnd, GWL_EXSTYLE, WS_EX_LAYERD | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW);
            return;
        }
        SetWindowLong(hWnd, GWL_EXSTYLE, WS_EX_LEFT | WS_EX_TOOLWINDOW);
    }

    private void Start()
    {
        if (!currentCamera)
        {
            currentCamera = Camera.main;
            if (!currentCamera)
            {
                currentCamera = FindObjectOfType<Camera>();
            }
        }
        colorPickerTexture = new Texture2D(1, 1, TextureFormat.ARGB32, false);
        StartCoroutine(PickColorCoroutine());
    }

    private void Update()
    {
        UpdateClickThrough();
    }

    private void UpdateClickThrough()
    {
        if (isClickThrough)
        {
            if (isOnOpaquePixel)
            {
                SetClickThrough(false);
                isClickThrough = false;
                return;
            }
        }
        else if (!isOnOpaquePixel)
        {
            SetClickThrough(true);
            isClickThrough = true;
        }
    }

    private IEnumerator PickColorCoroutine()
    {
        while (Application.isPlaying)
        {
            yield return new WaitForEndOfFrame();
            ObservePixelUnderCursor(currentCamera);
        }
        yield return null;
    }

    private void ObservePixelUnderCursor(Camera cam)
    {
        if (!cam)
            return;

        Vector2 mousePos = Input.mousePosition;
        if (cam.pixelRect.Contains(mousePos))
        {
            try
            {
                colorPickerTexture.ReadPixels(new Rect(mousePos, Vector2.one), 0, 0);
                Color pixel = colorPickerTexture.GetPixel(0, 0);
                isOnOpaquePixel = pixel.a >= opaqueThreshold;
                return;
            }
            catch (Exception ex)
            {
                Debug.LogError(ex.Message);
            }
        }
        isOnOpaquePixel = false;
    }
#endif
}