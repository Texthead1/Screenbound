using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ManagedWinapi.Windows;
using UnityEngine;
using UnityRawInput;

public class ScreenManager : MonoBehaviour
{
    private MARGINS margins;

    public static System.Diagnostics.Process process;
    public static IntPtr hWnd;

    public GameObject ContextMenu;

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_APPWINDOW = 0x00040000;
    private const uint WS_EX_LAYERED = 0x00080000;
    private const uint WS_EX_TRANSPARENT = 0x00000020;
    private const uint WS_EX_TOOLWINDOW = 0x00000080;

    private Camera camera;

    private Vector2 prevScreenSize;

#if UNITY_EDITOR
    [SerializeField]
    private bool ForceNotifyIconInEditor;
#endif

    public static ScreenManager Instance;

    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

    internal static List<RawKey> pressedKeys = new List<RawKey>();

    public struct MARGINS
    {
        public int cxLeftWidth;
        public int cxRightWidth;
        public int cyTopHeight;
        public int cyBottomHeight;
    }

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);

    [DllImport("user32.dll")]
    private static extern int SetWindowPos(IntPtr hWnd, IntPtr hwndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("Dwmapi.dll")]
    private static extern uint DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS margins);

    private void OnEnable()
    {
        RawInput.OnKeyDown += AddKeyToPressedKeys;
    }

    private void OnDisable()
    {
        RawInput.OnKeyDown -= AddKeyToPressedKeys;
    }

    void AddKeyToPressedKeys(RawKey key)
    {
        pressedKeys.Add(key);
    }

    private void Awake()
    {
        Instance = this;
        System.Windows.Forms.Application.EnableVisualStyles();

        Screenbound.hwnds.Clear();
        
        camera = Camera.main;
        camera.backgroundColor = default;
        camera.clearFlags = CameraClearFlags.Color;

        process = System.Diagnostics.Process.GetCurrentProcess();
        hWnd = process.MainWindowHandle;
        
        UnityEngine.Application.runInBackground = true;

        RawInput.Start();
        RawInput.WorkInBackground = true;

#if UNITY_EDITOR
        if (ForceNotifyIconInEditor)
            ProgramNotifyIcon.Initialize();
#else
        ProgramNotifyIcon.Initialize();
        BringAppToFront();
#endif
    }

    private void Start()
    {
        UpdateScreenWindows();

        foreach (Type type in Assembly.GetAssembly(typeof(ScreenObject)).GetTypes())
        {
            if (type.IsSubclassOf(typeof(ScreenObject)))
                Debug.Log(type.Name);
        }
        Screenbound.CreateObject<DefaultCube>();
    }

    private void Update()
    {
        UpdateScreenWindows();

#if !UNITY_EDITOR
        if (UnityEngine.Screen.width != prevScreenSize.x || UnityEngine.Screen.height != prevScreenSize.y)
        {
            SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0, 0);
        }
#endif

        prevScreenSize = new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height);
    }

    private void LateUpdate()
    {
        ClearPressedKeys();
    }

    private void UpdateScreenWindows()
    {
        SystemWindow[] allToplevelWindows = SystemWindow.AllToplevelWindows;
        try
        {
            using List<SystemWindow>.Enumerator enumerator = (from sw in allToplevelWindows
            where sw.ClassName != "Button" && sw.Title != "Start" && sw.ClassName != "XamlExplorerHostIslandWindow" && sw.ClassName != "WorkerW" && sw.ClassName != "Chrome_WidgetWin_0" && sw.ClassName != "WindowsDashboard" && sw.ClassName != "EdgeUiInputTopWndClass" && sw.ClassName != "ThumbnailDeviceHelperWnd" && sw.ClassName != "Windows.UI.Core.CoreWindow" && sw.Rectangle.Width != 0 && sw.Rectangle.Height != 0 && sw.Visible && sw.WindowState != FormWindowState.Minimized && sw.WindowState != FormWindowState.Maximized && (sw.Rectangle.Width < UnityEngine.Screen.width || sw.Rectangle.Height < UnityEngine.Screen.height) && (!(sw.ClassName == "ApplicationFrameWindow"))
            select sw).ToList().GetEnumerator();
            while (enumerator.MoveNext())
            {
                SystemWindow systemWindow = enumerator.Current;
                if (!Screenbound.hwnds.Any((ScreenWindow hWnd) => hWnd.WindowObj == systemWindow))
                {
                    ScreenWindow window = Screenbound.CreateObject<ScreenWindow>();
                    window.WindowObj = systemWindow;
                    window.gameObject.name = systemWindow.ClassName;
                    Screenbound.hwnds.Add(window);
                }
            }
        }
        catch (Win32Exception)
        {
        }
    }

    private void ClearPressedKeys() { if (pressedKeys.Count != 0) pressedKeys.Clear(); }

    private void OnApplicationQuit()
    {
        if (ProgramNotifyIcon.notifyIcon != null)
        {
            ProgramNotifyIcon.OnClosing();
            ProgramNotifyIcon.notifyIcon.Visible = false;
            ProgramNotifyIcon.notifyIcon.Dispose();
        }
        RawInput.Stop();
    }

    public static void BringAppToFront()
    {
#if !UNITY_EDITOR
        MARGINS margins = new MARGINS
        {
            cxLeftWidth = -1
        };

        DwmExtendFrameIntoClientArea(hWnd, ref margins);
        SetWindowLong(hWnd, GWL_EXSTYLE, WS_EX_LAYERED | WS_EX_TOOLWINDOW);
        SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0, 0);
#endif
    }
}