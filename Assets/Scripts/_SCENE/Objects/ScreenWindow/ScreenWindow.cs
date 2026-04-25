using System.Windows.Forms;
using ManagedWinapi.Windows;
using UnityEngine;

public class ScreenWindow : ScreenObject
{
    public SystemWindow WindowObj;

	public RECT bounds, lastBounds;

    public override bool Pushable => WindowObj.Movable;

    public void Update()
	{
		bounds = WindowObj.Rectangle;

		position.x = bounds.Location.X;
		position.y = bounds.Location.Y;

		scale.x = bounds.Width;
		scale.y = bounds.Height;
        
		if (scale.x == 0 || scale.y == 0 || !WindowObj.Visible || WindowObj.WindowState == FormWindowState.Minimized || WindowObj.WindowState == FormWindowState.Maximized || (scale.x >= UnityEngine.Screen.width && scale.y >= UnityEngine.Screen.height))
		{
			if (gameObject.name != "Shell_TrayWnd")
			{
				Screenbound.hwnds.Remove(this);
				Destroy(gameObject);
				return;
			}
			position.x = lastBounds.Location.X;
			position.y = lastBounds.Location.Y;
			scale.x = lastBounds.Width;
			scale.y = lastBounds.Height;
			bounds = lastBounds;
		}

		SetScreenPosition(position.x, position.y, zIndex);
		transform.localScale = new Vector3(scale.x, scale.y, 1f);
		lastBounds = bounds;
	}

	public void OnDestroy()
	{
		if (Screenbound.hwnds.Contains(this))
			Screenbound.hwnds.Remove(this);
	}
}
