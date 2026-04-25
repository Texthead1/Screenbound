using System;
using System.Linq;
using UnityEngine;

public class Tile : MonoBehaviour
{
    [SerializeField]
    private byte[] _heightArray = new byte[16];

    [SerializeField]
    private byte[] _widthArray = new byte[16];

    [SerializeField]
    private byte[] _heightArray2 = null;

    [SerializeField]
    private byte[] _widthArray2 = null;

    public byte[] HeightArray
    {
        get =>  FlipX ? _heightArray.Reverse().ToArray() : _heightArray;
    }

    public byte[] WidthArray
    {
        get =>  FlipY ? _widthArray.Reverse().ToArray() : _widthArray;
    }

    public byte[] HeightArray2
    {
        get =>  FlipX ? _heightArray2.Reverse().ToArray() : _heightArray2;
    }

    public byte[] WidthArray2
    {
        get =>  FlipY ? _widthArray2.Reverse().ToArray() : _widthArray2;
    }

    public bool HasLayer2CollisionInfo() => _heightArray2 != null && _widthArray2 != null && _heightArray2.Length == _heightArray.Length && _widthArray2.Length == _widthArray.Length;

    public enum CTYPE
    {
        FullSolid,
        TopSolid,
        SideBottom,
        Window
    }

	private SpriteRenderer renderer;

	private BoxCollider2D hitbox;

	[Range(0f, 255f)]
    public byte angle = 255;

    public CTYPE collisionType;

    public bool FlipX, FlipY;

	public void Awake()
	{
		try
		{
            renderer = transform.Find("GFX").GetComponent<SpriteRenderer>();
			hitbox = GetComponent<BoxCollider2D>();
		}
		catch (Exception)
		{
		}
	}

    private void Update()
    {
        // TODO: getter/setters
        renderer.flipX = FlipX;
        renderer.flipY = FlipY;

        Color pen = collisionType switch
        {
            CTYPE.FullSolid => Color.cyan,
            CTYPE.TopSolid => Color.white,
            CTYPE.SideBottom => Color.yellow,
            _ => Color.red,
        };
        pen.a = 0.5f;

        int i = 0;

        if (!FlipY)
        {
            foreach (int num in HeightArray)
            {
                Debug.DrawLine(new Vector3(transform.position.x + i + 0.5f, transform.position.y, transform.position.z), new Vector3(transform.position.x + i + 0.5f, transform.position.y + HeightArray[i], transform.position.z), pen);
                i++;
            }
        }
        else
        {
            foreach (int num in HeightArray)
            {
                Debug.DrawLine(new Vector3(transform.position.x + i + 0.5f, transform.position.y + 16, transform.position.z), new Vector3(transform.position.x + i + 0.5f, transform.position.y + (16 - HeightArray[i]), transform.position.z), pen);
                i++;
            }
        }

        i = 0;

        if (!FlipX)
        {
            pen.r = 255;
            foreach (int num2 in WidthArray)
            {
                Debug.DrawLine(new Vector3(transform.position.x + 16, transform.position.y + i + 0.5f, transform.position.z), new Vector3(transform.position.x + (16 - WidthArray[i]), transform.position.y + i + 0.5f, transform.position.z), pen);
                i++;
            }
        }
        else
        {
            pen.r = 255;
            foreach (int num2 in WidthArray)
            {
                Debug.DrawLine(new Vector3(transform.position.x, transform.position.y + i + 0.5f, transform.position.z), new Vector3(transform.position.x + WidthArray[i], transform.position.y + i + 0.5f, transform.position.z), pen);
                i++;
            }
        }
        
    }
}