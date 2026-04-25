using System;
using UnityEngine;

public abstract class ScreenObject : MonoBehaviour
{
	public Vector2Int radius, position, velocity;

	private Vector2Int prevPosition;

	public Vector2 scale;

	internal GFX GFX;

	public GameObject groundObject;

	private BoxCollider2D hitbox;

	public int pushRadius = 10;

	[Range(0f, 255f)]
	public byte angle;

	[Range(0f, 255f)]
	public byte alpha;

	[HideInInspector]
	public byte rotation; // Rotation is used for display, angle is the actual representation of the rotation of the player for calculations

	public int groundSpeed, zIndex;

	public LayerMask collisionPlane;

	public bool facingRight = true;
	public bool underwater, grounded, clicked;
	
	public virtual bool Pushable => false;

	/// <summary>
	/// Returns 1 if facing right, -1 if facing left
	/// </summary>
	public int Direction => ScreenMath.Direction(facingRight);

	public void Awake()
	{
		try
		{
			GFX = transform.Find("GFX").GetComponent<GFX>();
		}
		catch (Exception)
		{
			Debug.LogWarning($"{name} has no sprite GFX child, please add one if sprite manipulation is needed");
		}

		try
		{
			hitbox = GetComponent<BoxCollider2D>();
		}
		catch (Exception)
		{
			Debug.LogWarning($"{name} has no collider, please add one if a hitbox is needed");
		}

		position.x = ScreenMath.DecimalToSubpixels(transform.position.x);
		position.y = ScreenMath.DecimalToSubpixels(ScreenMath.AdjustY(transform.position.y));
	}

	public void SetScreenPosition(float x, float y) => transform.position = new Vector3(x, ScreenMath.AdjustY(y), transform.position.z);
	public void SetScreenPosition(float x, float y, float z) => transform.position = new Vector3(x, ScreenMath.AdjustY(y), -z);
	public void SetScreenRotation(byte angle) => transform.eulerAngles = new Vector3(transform.eulerAngles.x, transform.eulerAngles.y, ScreenMath.HexToDegrees(angle));
}