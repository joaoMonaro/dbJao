using Godot;
using System.Collections.Generic;

public partial class Player
{
    private SpriteFrames? _originalFrames;
    private static readonly Dictionary<string, SpriteFrames> FighterFrames = new();

    private void UpdateFighterVisual()
    {
        if (_animatedSprite is null || _originalFrames is null || NetworkManager.RunningAsServer)
            return;
        if (ActiveCharacterId == CharacterRegistry.DefaultCharacterId)
            _animatedSprite.SpriteFrames = _originalFrames;
        else
        {
            if (!FighterFrames.TryGetValue(ActiveCharacterId, out var frames))
            {
                frames = LoadFighterFrames(ActiveCharacterId);
                FighterFrames.Add(ActiveCharacterId, frames);
            }
            _animatedSprite.SpriteFrames = frames;
        }

        // Large fighters use a 256 px canvas with their feet 95 px below the origin.
        int size = _animatedSprite.SpriteFrames.GetFrameTexture(IdleAnimation, 0).GetHeight();
        _animatedSprite.Position = new Vector2(0, (192 - size) / 2f);
        _animatedSprite.Play(IsAttacking ? AttackAnimation : IdleAnimation);
    }

    private static SpriteFrames LoadFighterFrames(string id)
    {
        string folder = "res://assets/frame/" + (id == "kame" ? "master_kame" : id);
        var frames = new SpriteFrames();
        frames.RemoveAnimation("default");
        var idle = GD.Load<Texture2D>($"{folder}/idle/idle_front.png");
        void Add(StringName name, int fps, bool loop)
        {
            frames.AddAnimation(name);
            frames.SetAnimationSpeed(name, fps);
            frames.SetAnimationLoopMode(name, loop ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None);
            for (int i = 1; i <= 4; i++)
            {
                string path = $"{folder}/{name}/{name}_{i:00}.png";
                if (!ResourceLoader.Exists(path))
                    break;
                frames.AddFrame(name, GD.Load<Texture2D>(path));
            }
            if (frames.GetFrameCount(name) == 0)
                frames.AddFrame(name, idle);
        }
        Add(IdleAnimation, 4, true);
        Add(WalkAnimation, 9, true);
        Add(AttackAnimation, 12, false);
        return frames;
    }
}
