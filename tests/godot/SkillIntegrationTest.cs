using Godot;
using System;
using System.Linq;

public partial class SkillIntegrationTest : NetworkManager
{
    public override void _Ready()
    {
        var players = new Node2D { Name = "Players" };
        var enemies = new Node2D { Name = "NPCs" };
        AddChild(players);
        AddChild(enemies);
        var bodies = GD.Load<PackedScene>("res://scenes/Player.tscn");
        var dummy = GD.Load<PackedScene>("res://scenes/Sidra.tscn");
        try
        {
            int peer = 2;
            var start = WorldMaps.CleanPathBounds.GetCenter();
            foreach (var entry in CharacterRegistry.All)
            {
                var actor = bodies.Instantiate<Player>();
                actor.OwnerPeerId = peer++;
                actor.Name = actor.OwnerPeerId.ToString();
                actor.ActiveCharacterId = entry.Id;
                actor.BaseBattlePower = 100;
                actor.MapId = WorldMaps.CleanPath;
                actor.Position = start;
                players.AddChild(actor);
                actor.Health.CurrentHealth = actor.MaxHealth - 20;
                var npc = dummy.Instantiate<NpcBase>();
                npc.AreaId = WorldMaps.CleanPath;
                npc.Position = start + Vector2.Right * (entry.Skill.Range + 40);
                enemies.AddChild(npc);
                npc.Health.Configure("Alvo", 5000, 3);
                npc.Health.CurrentHealth = 5000;
                int ki = actor.CurrentMana;
                int life = actor.CurrentHealth;
                Assert(!actor.TryCastSkill() && actor.CurrentMana == ki, "Magia fora de alcance.");
                npc.Position = start + Vector2.Right * 65;
                npc.AreaId = WorldMaps.BearThief01;
                Assert(!actor.TryCastSkill() && actor.SkillTicks == 0, "Dano entre salas.");
                npc.AreaId = actor.MapId;
                actor.Set(nameof(Player.CurrentMana), entry.Skill.Cost - 1);
                Assert(!actor.TryCastSkill(), "Magia sem Ki.");
                actor.Set(nameof(Player.CurrentMana), ki);
                actor.SetServerAutoHunt(true);
                Assert(!actor.IsAutoHunting, "Caça indevida na estrada.");
                var shield = npc.Defense;
                if (entry.Skill.Pattern == SkillPattern.Pierce)
                    shield /= 2;
                long attack = actor.CurrentCombatStats.KiAttack;
                if (entry.Skill.Pattern == SkillPattern.Quake)
                    attack += actor.CurrentCombatStats.Attack / 2;
                long expected = new PhysicalDamageCalculator().Calculate(attack, shield, entry.Skill.Multiplier);
                var second = dummy.Instantiate<NpcBase>();
                second.Position = start + new Vector2(100, 4);
                second.AreaId = actor.MapId;
                enemies.AddChild(second);
                second.Health.Configure("Segundo", 5000, 3);
                second.Health.CurrentHealth = 5000;
                if (entry.Skill.Pattern == SkillPattern.Finisher)
                {
                    npc.Health.CurrentHealth = 2000;
                    expected = new PhysicalDamageCalculator().Calculate(attack, shield, entry.Skill.Multiplier * 2);
                }
                int hp = npc.Health.CurrentHealth;
                Assert(actor.TryCastSkill() && npc.Health.CurrentHealth == hp - expected,
                    $"Dano incorreto: {entry.Name}.");
                bool single = entry.Skill.Pattern is SkillPattern.Finisher or SkillPattern.Shot or SkillPattern.Drain;
                Assert((second.Health.CurrentHealth == 5000) == single, $"Área de {entry.Name} inválida.");
                enemies.RemoveChild(second);
                second.QueueFree();
                Assert(actor.CurrentMana == ki - entry.Skill.Cost && actor.SkillTicks > 0
                    && !actor.TryCastSkill(), "Custo ou recarga incorreta.");
                Assert((actor.CurrentHealth > life) == (entry.Skill.Pattern == SkillPattern.Drain), "Cura da Absorção.");
                actor.SetPhysicsProcess(false);
                actor._PhysicsProcess(1);
                Assert(actor.CurrentMana > ki - entry.Skill.Cost && !actor.TryCastSkill(), "Recarga ou regeneração de Ki.");
                actor._PhysicsProcess(10);
                Assert(actor.CurrentMana <= ki && actor.SkillTicks == 0 && actor.TryCastSkill(), "Magia bloqueada após recarga.");
                enemies.RemoveChild(npc);
                npc.QueueFree();
                players.RemoveChild(actor);
                actor.QueueFree();
            }
            GD.Print("[PASS] Magias dos oito lutadores validadas.");
            GetTree().Quit(0);
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
