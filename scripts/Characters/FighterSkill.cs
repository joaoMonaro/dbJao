public enum SkillPattern { Pulse, Quake, Drain, Finisher, Pierce, Blast, Beam, Shot }

public sealed record FighterSkill(
    string Name, SkillPattern Pattern, int Cost, float Cooldown, float Range,
    decimal Multiplier, string Tint, string Description);
