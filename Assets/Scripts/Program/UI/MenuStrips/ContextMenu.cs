using System;
using System.Collections.Generic;
using System.Windows.Forms;
using UnityEditor;

public class ContextMenu : MenuStrip
{
    private void Awake()
    {
        buttons.AddRange(new List<ButtonData>
        {
            new ButtonData("Pause", Pause_Click),
            new ButtonData("Create Random Objects", CreateRandomObjects_Click),
            new ButtonData("Options", Options_Click),
            new ButtonData("Quit", Quit_Click)
        });
    }

    public void Pause_Click()
    {
        if (Screenbound.isPaused)
        {
            Screenbound.Unpause();
            gameObject.SetActive(false);
            return;
        }
        Screenbound.Pause();
        gameObject.SetActive(false);
    }

    public void Reset_Click()
    {
        Screenbound.Reset();
        gameObject.SetActive(false);
    }

    public void LoadPlayer_Click()
    {
        gameObject.SetActive(false);
    }

    public void LoadLevel_Click()
    {
        gameObject.SetActive(false);
    }

    public void CreateRandomObjects_Click()
    {
        bool wasPaused = Screenbound.isPaused;
        Screenbound.Pause();

        if (Screenbound.objectTest)
        {
            MessageBox.Show("This feature is disabled when Emulate April 11th Object Test Build is activated, sorry!", "WindowsZone", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            if (!wasPaused) Screenbound.Unpause();
            return;
        }
        if (!wasPaused) Screenbound.Unpause();
    }

    public void Options_Click()
    {
        gameObject.SetActive(false);
    }

    public void Quit_Click()
    {
        try
        {
            ProgramNotifyIcon.notifyIcon.Visible = false;
            ProgramNotifyIcon.notifyIcon.Dispose();
        }
        catch (Exception)
        {
        }

#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        ScreenManager.process.Kill();
#endif
    }
}