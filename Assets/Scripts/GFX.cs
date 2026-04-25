using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class GFX : MonoBehaviour
{
    SpriteRenderer sprRenderer;
    [HideInInspector] public Material mat;

    Vector2Int _offset;
    public Vector2Int Offset
    {
        get => _offset;

        set
        {
            _offset = value;
            mat.SetFloat("_OffsetX", value.x);
            mat.SetFloat("_OffsetY", value.y);
        }
    }

    bool _flipX;
    public bool FlipX
    {
        get => _flipX;
        
        set
        {
            _flipX = value;
            sprRenderer.flipX = value;
            mat.SetInt("_FlipX", value ? -1 : 1);
        }
    }

    bool _flipY;
    public bool FlipY
    {
        get => _flipY;
        
        set
        {
            _flipY = value;
            sprRenderer.flipY = value;
            mat.SetInt("_FlipY", value ? -1 : 1);
        }
    }

    float _angle;
    public float Angle
    {
        get => _angle;

        set
        {
            _angle = value;
            mat.SetFloat("_Angle", ScreenMath.HexToDegrees((byte)value));
        }
    }

    float _alpha;
    public float Alpha
    {
        get => _alpha;

        set
        {
            _alpha = value;
            mat.SetFloat("_Alpha", value / 255f);
        }
    }

    Vector2 _scale;
    public Vector2 Scale
    {
        get => _scale;

        set
        {
            _scale = value;
            mat.SetFloat("_ScaleX", value.x);
            mat.SetFloat("_ScaleY", value.y);
        }
    }

    private float _phase;
    public float Phase
    {
        get => _phase;

        set
        {
            value = Mathf.Clamp01(value);
            _phase = value;
            mat.SetFloat("_Phase", value);
        }
    }

    void Start()
    {
        sprRenderer = gameObject.GetComponent<SpriteRenderer>();
        mat = sprRenderer.material;
    }
}
