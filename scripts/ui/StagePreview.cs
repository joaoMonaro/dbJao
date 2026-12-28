using Godot;
using static HudArt;

public partial class StagePreview : Control
{
    private Texture2D? _landscape;
    private Texture2D? _enemy;

    // The animation frames include transparent space for the feet and attack poses.
    public static AtlasTexture EnemyTexture(string id)
    {
        var texture = GD.Load<Texture2D>($"res://assets/frame/{id}/idle/idle_front.png");
        using var image = texture.GetImage();
        if (image.IsCompressed())
            image.Decompress();
        return new AtlasTexture { Atlas = texture, Region = image.GetUsedRect(), FilterClip = true };
    }

    public static Rect2 Fit(Texture2D art, Vector2 center, float extent)
    {
        Vector2 size = art.GetSize();
        size *= extent / Mathf.Max(size.X, size.Y);
        return new Rect2(center - size / 2, size);
    }

    public void Select(string? landscape, Texture2D? enemy)
    {
        _landscape = landscape == null ? null : GD.Load<Texture2D>($"res://assets/maps/{landscape}.png");
        _enemy = enemy;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float w = Size.X, h = Size.Y;
        DrawRect(new Rect2(Vector2.Zero, Size), Ink);
        var area = new Rect2(5, 5, w - 10, h - 10);
        DrawRect(area, new Color("24518a"));
        if (_landscape != null)
        {
            var source = _landscape.GetSize();
            float width = source.Y * area.Size.Aspect();
            DrawTextureRectRegion(_landscape, area, new Rect2((source.X - width)/2, 0, width, source.Y));
        }
        else
        {
            for (int i = 0; i < 24; i++)
            {
                Vector2 ray = Vector2.Right.Rotated(Mathf.Tau * i / 24);
                DrawColoredPolygon([Size / 2, Size / 2 + ray * 110, Size / 2 + ray.Rotated(.12f) * 110], new Color("ffffff24"));
            }
        }
        if (_enemy != null)
        {
            float side = Mathf.Min(w, h) * (_landscape == null ? .74f : .68f);
            DrawTextureRect(_enemy, Fit(_enemy, Size / 2, side), false);
        }
    }
}
