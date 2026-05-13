using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class Tile : MonoBehaviour
{
    public static event System.Action<Tile> OnTileClicked;

    static readonly Color[] TileColors =
    {
        new Color(0.82f, 0.82f, 0.82f), // Empty
        new Color(0.92f, 0.22f, 0.22f), // Red
        new Color(0.22f, 0.78f, 0.22f), // Green
        new Color(0.98f, 0.85f, 0.10f), // Yellow
    };

    SpriteRenderer _sr;
    TileType _type;
    bool _interactable;
    bool _selected;
    Vector3 _baseScale;

    public TileType Type    => _type;
    public bool     IsEmpty => _type == TileType.Empty;

    void Awake()
    {
        _sr        = GetComponent<SpriteRenderer>();
        _baseScale = transform.localScale;
    }

    public void Init(TileType type)
    {
        _selected = false;
        _type     = type;
        ApplyVisuals();
    }

    public void SetInteractable(bool v) => _interactable = v;

    public void SetSelected(bool selected)
    {
        _selected = selected;
        ApplyVisuals();
    }

    void OnMouseDown()
    {
        if (!_interactable) return;
        OnTileClicked?.Invoke(this);
    }

    void ApplyVisuals()
    {
        var baseColor = TileColors[(int)_type];
        _sr.color          = _selected ? Color.Lerp(baseColor, Color.white, 0.4f) : baseColor;
        transform.localScale = _selected ? _baseScale * 1.12f : _baseScale;
    }
}
