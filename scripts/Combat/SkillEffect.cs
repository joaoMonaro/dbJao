using Godot;
using System;

// A short, purely visual burst driven by the server's accepted impact points.
public partial class SkillEffect : Node2D
{
    private Vector2[] _points = [];
    private FighterSkill _skill = null!;
    private Color _color;
    private float _age;

    public void Play(FighterSkill skill, Vector2 origin, Vector2[] points)
    {
        GlobalPosition = origin + Vector2.Up * 12;
        ZIndex = 12;
        _points = points;
        _skill = skill;
        _color = new Color(skill.Tint);
        foreach (ref Vector2 point in _points.AsSpan())
            point -= origin;
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= .42f)
            QueueFree();
        else
            QueueRedraw();
    }

    public override void _Draw()
    {
        float t = Mathf.Min(_age / .42f, 1);
        Color light = new(_color, 1f - t * t);
        Color core = new(Colors.White, 1f - t);
        float progress = Mathf.Min(1, t * 4);
        var pattern = _skill.Pattern;
        if (pattern is SkillPattern.Pulse or SkillPattern.Quake)
        {
            float radius = _skill.Range * Mathf.Sqrt(t);
            DrawSetTransform(Vector2.Down * 68, 0, new Vector2(1, .34f));
            DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 44, light, 10);
            DrawArc(Vector2.Zero, radius * .83f, 0, Mathf.Tau, 44, core, 4);
            DrawSetTransform(Vector2.Zero);
        }
        if (pattern == SkillPattern.Beam)
        {
            var end = _points[0].Normalized() * _skill.Range * progress;
            DrawLine(Vector2.Zero, end, new Color(_color, light.A * .35f), 42);
            DrawLine(Vector2.Zero, end, light, 24);
            DrawLine(Vector2.Zero, end, core, 12);
        }
        if (pattern == SkillPattern.Blast)
            DrawArc(_points[0], 125 * Mathf.Sqrt(t), 0, Mathf.Tau, 32, light, 6);

        foreach (var hit in _points)
        {
            if (pattern == SkillPattern.Drain)
                DrawCircle(hit.Lerp(Vector2.Zero, t), 12, light);
            else if (pattern is SkillPattern.Shot or SkillPattern.Pierce or SkillPattern.Finisher or SkillPattern.Blast)
            {
                Vector2 head = hit * progress;
                DrawLine(head * .52f, head, light, 8);
                DrawLine(head * .65f, head, core, 4);
            }

            DrawCircle(hit, 13 * (1 - t), core);
            for (int i = 0; i < 8; i++)
            {
                var dir = Vector2.Right.Rotated(i * Mathf.Tau / 8 + .15f);
                DrawLine(hit + dir * (8 + 22 * t), hit + dir * (18 + 38 * t), light, 4);
            }
        }
    }
}
