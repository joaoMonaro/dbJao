using Godot;
using System;

public partial class FloatingDamageNumberTest : Node2D
{
    public override void _Ready()
    {
        CallDeferred(MethodName.RunTests);
    }

    private async void RunTests()
    {
        try
        {
            PackedScene playerScene = GD.Load<PackedScene>("res://scenes/Player.tscn");
            Player player = playerScene.Instantiate<Player>();
            player.Name = "2";
            player.OwnerPeerId = 2;
            AddChild(player);

            Assert(player.FloatingDamageNumberScene is not null,
                "Player não possui a cena de número de dano configurada.");

            player.GlobalPosition = new Vector2(260, 316);
            Assert(!player.ShowLocalDamageNumber(0, Vector2.Zero, false),
                "Dano zero gerou um número.");

            Vector2 dealtOrigin = new(180.0f, 220.0f);
            Assert(player.ShowLocalDamageNumber(321, dealtOrigin, isReceivedDamage: false),
                "Não foi possível criar o número de dano causado.");
            FloatingDamageNumber dealt = FindNewestDamageNumber();
            Assert(dealt.DamageLabel.Text == "321"
                && dealt.DamageLabel.Modulate == FloatingDamageNumber.DealtDamageColor,
                "Dano causado não foi exibido em branco com o valor correto.");

            Vector2 receivedOrigin = new(260.0f, 220.0f);
            Assert(player.ShowLocalDamageNumber(17, receivedOrigin, isReceivedDamage: true),
                "Não foi possível criar o número de dano recebido.");
            FloatingDamageNumber received = FindNewestDamageNumber();
            Assert(received.DamageLabel.Text == "17"
                && received.DamageLabel.Modulate == FloatingDamageNumber.ReceivedDamageColor,
                "Dano recebido não foi exibido em vermelho com o valor correto.");

            Assert(dealt.DamageLabel.GetThemeFont("font") == HudArt.Display
                && received.DamageLabel.GetThemeConstant("outline_size") >= 6,
                "O número perdeu a fonte ou o contorno da HUD.");
            Vector2 start = dealt.Position;
            Vector2 receivedStart = received.Position;

            player.MapId = WorldMaps.OolongBoss;
            Assert(player.ShowLocalDamageNumber(long.MaxValue, dealtOrigin, false),
                "Falha ao exibir dano no chefe.");
            FloatingDamageNumber boss = FindNewestDamageNumber();
            Assert(boss.Position.Y < dealtOrigin.Y - 80
                && boss.DamageLabel.Text == long.MaxValue.ToString()
                && boss.DamageLabel.GetRect().GetCenter().IsEqualApprox(Vector2.Zero),
                "O dano do chefe deve ficar centralizado acima da barra e do aviso.");

            await ToSignal(GetTree().CreateTimer(0.2f), SceneTreeTimer.SignalName.Timeout);
            Assert(dealt.Position.Y < start.Y && received.Position.Y < receivedStart.Y
                && dealt.Position.X < start.X && boss.Scale.X * boss.DamageLabel.Size.X < 300,
                "Os números de dano não subiram após serem exibidos.");

            await ToSignal(GetTree().CreateTimer(0.35f), SceneTreeTimer.SignalName.Timeout);
            Assert(dealt.Modulate.A < 1.0f && received.Modulate.A < 1.0f,
                "Os números de dano não iniciaram o fade esperado.");

            await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
            Assert(!GodotObject.IsInstanceValid(dealt) && !GodotObject.IsInstanceValid(received)
                && !GodotObject.IsInstanceValid(boss),
                "Os números de dano não desapareceram após a animação.");

            GD.Print("[PASS] Feedback visual de dano validado.");
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            GD.PushError($"[DAMAGE NUMBER TEST] {exception.Message}");
            GetTree().Quit(1);
        }
    }

    private FloatingDamageNumber FindNewestDamageNumber()
    {
        for (int i = GetChildCount() - 1; i >= 0; i--)
        {
            if (GetChild(i) is FloatingDamageNumber number)
                return number;
        }

        throw new InvalidOperationException("Número de dano não foi adicionado à cena atual.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
