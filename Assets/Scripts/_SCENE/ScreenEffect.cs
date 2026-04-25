using System;
using System.Drawing;
using Unity.Mathematics;
using UnityEngine;

public abstract class ScreenEffect : MonoBehaviour
{
	public Vector2Int position, scale;
	public Vector2Int prevPosition;

	public SpriteRenderer renderer;

	public GameObject groundObject;

	[Range(0f, 255f)]
	public byte angle;
	public byte alpha, rotation;

	public int zIndex;

	public bool facingRight = true;
	public bool underwater, onGround;
	
	public virtual bool Pushable => false;

	public int Direction => facingRight ? 1 : -1;

	public void Awake()
	{
		try
		{
			renderer = transform.Find("GFX").GetComponent<SpriteRenderer>();
		}
		catch (Exception)
		{
		}
	}

	public void SetScreenPosition(float x, float y, float z) => transform.position = new Vector3(x, ScreenMath.AdjustY(y), -z);
}