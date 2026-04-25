using System.Windows.Forms;
using UnityEngine;
using System.Drawing;
using System;
using PimDeWitte.UnityMainThreadDispatcher;
using System.Runtime.InteropServices;

public class ProgramNotifyIcon
{
    public static NotifyIcon notifyIcon;

    public static GameObject contextMenu;

    [DllImport("user32.dll")]
	private static extern int SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);

	[DllImport("user32.dll")]
	private static extern int SetWindowPos(IntPtr hWnd, IntPtr hwndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

	[DllImport("Dwmapi.dll")]
	private static extern uint DwmExtendFrameIntoClientArea(IntPtr hWnd, ref ScreenManager.MARGINS margins);

    public static void Initialize()
    {
        contextMenu = ScreenManager.Instance.ContextMenu;
        notifyIcon = new NotifyIcon()
        {
            Icon = new Icon(UnityEngine.Application.streamingAssetsPath + "/appicon.ico"),
            Text = "WindowsZone",
            Visible = true,
        };
        notifyIcon.MouseClick += NotifyIcon_Click;
        notifyIcon.MouseDoubleClick += NotifyIcon_DoubleClick;
    }

    private static void NotifyIcon_Click(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                contextMenu.GetComponent<ContextMenu>().Show();
                ScreenManager.BringAppToFront();
            });
        }
    }

    private static void NotifyIcon_DoubleClick(object sender, MouseEventArgs e)
    {
        // What the hell is this elaborate set-up, you may ask?
        // To fix the error where when you double click the NotifyIcon, the single click code can never execute again
        // You might notice a small visual error when you double click as a new NotifyIcon has taken the place of the previous one
        // Why is this an issue? No idea
        NotifyIcon prevNotifyIcon = notifyIcon;
        notifyIcon = new NotifyIcon()
        {
            Icon = new Icon(UnityEngine.Application.streamingAssetsPath + "/appicon.ico"),
            Text = "WindowsZone",
            Visible = true,
        };
        prevNotifyIcon.Visible = false;
        prevNotifyIcon.Dispose();
        notifyIcon.MouseClick += NotifyIcon_Click;
        notifyIcon.MouseDoubleClick += NotifyIcon_DoubleClick;
    }

    public static void OnClosing()
    {
        notifyIcon.Visible = false;
    }
}