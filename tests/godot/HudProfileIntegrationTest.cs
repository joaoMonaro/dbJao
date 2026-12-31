using Godot;
using System;
using System.Linq;

public partial class HudProfileIntegrationTest : Node
{
    private CanvasLayer _hud = null!;
    private Player _player = null!;

    public override void _Ready()
    {
        Node2D players = new() { Name = "Players" };
        AddChild(players);

        _player = GD.Load<PackedScene>("res://scenes/Player.tscn").Instantiate<Player>();
        _player.Name = "1";
        _player.OwnerPeerId = 1;
        _player.CharacterId = "hud-test-character";
        players.AddChild(_player);

        _hud = GD.Load<PackedScene>("res://scenes/ui/HUD.tscn").Instantiate<CanvasLayer>();
        AddChild(_hud);

        CallDeferred(MethodName.RunTests);
    }

    private void RunTests()
    {
        try
        {
            const string hudRoot = "Status";
            var radar = _hud.GetNode<DragonRadar>("Radar");
            var dock = _hud.GetNode<ActionDock>("Actions");
            Assert(radar.Visible && dock.Visible && !dock.Attack.Disabled, "HUD local incompleto.");
            Button portraitButton = _hud.GetNode<Button>($"{hudRoot}/PortraitButton");
            TextureRect portrait = _hud.GetNode<TextureRect>(
                $"{hudRoot}/PortraitButton/Portrait");
            Label healthLabel = _hud.GetNode<Label>($"{hudRoot}/Bars/HealthBar/Label");
            Label kiLabel = _hud.GetNode<Label>($"{hudRoot}/Bars/ManaBar/Label");
            Label xpLabel = _hud.GetNode<Label>($"{hudRoot}/Bars/ExperienceBar/Label");
            PlayerProfileModal modal = _hud.GetNode<PlayerProfileModal>("PlayerProfileModal");

            Label level = _hud.GetNode<Label>($"{hudRoot}/PortraitButton/Level");
            Assert(level.Text == "Nv. 0", "Nível inicial ausente no retrato.");
            Button hunt = _hud.GetNode<Button>("Actions/AutoHuntButton");
            Assert(!hunt.Visible, "Caça visível na Ilha Kame.");
            _player.MapId = WorldMaps.BearThief01;
            Assert(hunt.Visible && hunt.Text.Contains("Iniciar"), "Caça não apareceu na trilha.");
            _player.Set(nameof(Player.IsAutoHunting), true);
            Assert(hunt.Text.Contains("Caça ativa") && hunt.Text.Contains("Mova-se"),
                "Caça confirmada sem indicação de controle manual.");
            _player.Set(nameof(Player.IsAutoHunting), false);
            Assert(hunt.Text.Contains("Iniciar"), "Indicador ativo após voltar ao manual.");
            _player.MapId = WorldMaps.BearThiefBoss;
            Assert(!hunt.Visible, "Caça visível na arena do chefe.");
            _player.MapId = WorldMaps.KameHouse;

            Assert(portrait.Texture is not null,
                "HUD não carregou o portrait do personagem ativo.");
            Assert(healthLabel.Text == "HP 10 / 10"
                && kiLabel.Text == "KI 100 / 100"
                && xpLabel.Text.Contains("XP", StringComparison.Ordinal),
                "HUD compacto não mostrou somente as três barras essenciais.");
            Assert(_hud.GetNodeOrNull<Label>($"{hudRoot}/Bars/ProgressionLabel") is null
                && _hud.GetNodeOrNull<Label>($"{hudRoot}/Bars/BattlePowerLabel") is null
                && _hud.GetNodeOrNull<Label>($"{hudRoot}/Bars/CombatStatsLabel") is null,
                "Dados detalhados continuam expostos no HUD permanente.");
            Assert(!modal.Visible, "Modal de perfil abriu automaticamente.");

            portraitButton.EmitSignal(Button.SignalName.Pressed);
            Assert(modal.Visible, "Clique no portrait não abriu o modal.");
            Assert(ProfileLabel("Header/Identity/CharacterName").Text == "GOKU",
                "Modal não resolveu o nome pela definição ativa.");
            Assert(ProfileLabel("Attributes/AttackMultiplier").Text == "110%"
                && ProfileLabel("Attributes/DefenseMultiplier").Text == "95%"
                && ProfileLabel("Attributes/KiAttackMultiplier").Text == "90%"
                && ProfileLabel("Attributes/MaxHealthMultiplier").Text == "105%",
                "Modal não exibiu os multiplicadores da definição.");

            _player.TotalXp = 100;
            _player.Level = 1;
            Assert(level.Text == "Nv. 1", "Nível do retrato desatualizado.");
            _player.Reset = 0;
            _player.BaseBattlePower = 110;
            _player.Health.CurrentHealth = 55;

            Assert(healthLabel.Text == "HP 55 / 115",
                "HUD de HP não reagiu ao sinal de vida.");
            Assert(ProfileLabel("Overview/Progression/BattlePowerValue").Text.Contains(
                    "110", StringComparison.Ordinal)
                && ProfileLabel("Overview/Progression/LevelReset/LevelValue").Text == "NÍVEL 1"
                && ProfileLabel("Attributes/AttackValue").Text.Contains(
                    "121", StringComparison.Ordinal)
                && ProfileLabel("Attributes/DefenseValue").Text.Contains(
                    "104", StringComparison.Ordinal)
                && ProfileLabel("Attributes/KiAttackValue").Text.Contains(
                    "99", StringComparison.Ordinal)
                && ProfileLabel("Attributes/MaxHealthValue").Text == "115",
                "Modal aberto não atualizou progressão e atributos em tempo real.");
            Assert(ProfileLabel("Attributes/AttackGearMultiplier").Text == "—", "Bônus sem equipamento.");
            _player.Set(nameof(Player.EquippedSignature),
                InventoryState.BuildSignature(ItemRegistry.TrainingGlovesId, ItemRegistry.TurtleGiId, ItemRegistry.TravelBootsId));
            Assert(ProfileLabel("Attributes/AttackGearMultiplier").Text == "×1,10"
                && ProfileLabel("Attributes/DefenseGearMultiplier").Text == "×1,10"
                && ProfileLabel("Attributes/MaxHealthGearMultiplier").Text == "×1,20"
                && ProfileLabel("Attributes/KiAttackGearMultiplier").Text == "—"
                && ProfileLabel("Attributes/AttackValue").Text == "133"
                && ProfileLabel("Attributes/AttackMultiplier").Text == "110%", "Multiplicadores da mochila no perfil.");
            _player.Set(nameof(Player.EquippedSignature), InventoryState.EmptySignature);
            Assert(ProfileLabel("Attributes/AttackGearMultiplier").Text == "—"
                && ProfileLabel("Attributes/AttackValue").Text == "121", "Bônus permaneceu após desequipar.");
            Assert(!GetTree().Paused, "Abrir o perfil pausou a árvore multiplayer.");

            Button closeButton = _hud.GetNode<Button>(
                "PlayerProfileModal/ProfilePanel/MarginContainer/Content/Header/CloseButton");
            closeButton.EmitSignal(Button.SignalName.Pressed);
            Assert(!modal.Visible, "Botão X não fechou o modal.");

            portraitButton.EmitSignal(Button.SignalName.Pressed);
            modal._UnhandledInput(new InputEventKey
            {
                Keycode = Key.Escape,
                Pressed = true,
            });
            Assert(!modal.Visible, "Tecla Esc não fechou o modal.");

            ValidateBag();
            ValidateCollection();
            ValidateStageSelector();

            GD.Print("[PASS] HUD, perfil e seletor de fases validados.");
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            GD.PushError($"[HUD PROFILE TEST] {exception.Message}");
            GetTree().Quit(1);
        }
    }

    private Label ProfileLabel(string relativePath) =>
        _hud.GetNode<Label>(
            $"PlayerProfileModal/ProfilePanel/MarginContainer/Content/{relativePath}");

    private void ValidateBag()
    {
        EquipmentModal bag = _hud.GetChildren().OfType<EquipmentModal>().Single();
        bag.Show();
        _player.EmitSignal(Player.SignalName.InventoryReply, (int)GearAction.OpenBag, "", true);
        var equipSlots = bag.FindChildren("EquipSlot_*", "Button", true, false).ToArray();
        var bagSlots = bag.FindChildren("BagSlot_*", "Button", true, false).ToArray();
        Assert(equipSlots.Length == 4, "Os 4 slots equipáveis devem aparecer na mochila.");
        Assert(bagSlots.Length == InventoryState.BagCapacity, "A mochila deve exibir os 20 slots.");
        bag.Handle(new InputEventKey { Keycode = Key.Escape, Pressed = true });
        Assert(!bag.Visible, "Esc não fechou a mochila.");
    }

    private void ValidateCollection()
    {
        var bulma = GD.Load<PackedScene>("res://scenes/Bulma.tscn").Instantiate<Node2D>();
        AddChild(bulma);
        bulma.Position = new Vector2(540, 642);
        _player.Position = bulma.Position + new Vector2(250, 0);
        var collection = _hud.GetChildren().OfType<CollectionModal>().Single();
        void Reply(params string[] ids) => _player.EmitSignal(Player.SignalName.CollectionReceived, (Variant)ids);
        Reply("goku");
        Assert(!collection.Visible, "Conversa fora do alcance.");
        _player.Position = bulma.Position;
        Reply("goku", "oolong", "oolong", "unknown");
        var grid = collection.FindChildren("*", "GridContainer", true, false).OfType<GridContainer>().Single(g => g.Columns == 4 && g.GetChildCount() == 8);
        Assert(collection.Visible && _player.InventoryOpen && grid.GetChildCount() == 8, "Catálogo incompleto.");
        var labels = collection.FindChildren("*", "Label", true, false).OfType<Label>().ToArray();
        Assert(labels.Count(l => l.Text == "EM CAMPO") == 1
            && labels.Count(l => l.Text == "COLETADO") == 1
            && labels.Count(l => l.Text == "A COLETAR") == 6,
            "Estados de posse ou seleção incorretos nos cartões da Bulma.");
        grid.GetChild<Button>(7).EmitSignal(Button.SignalName.Pressed);
        Assert(labels.Any(l => l.Text == "180%") && labels.Any(l => l.Text == "198")
            && labels.Any(l => l.Text.Contains("440%")), "Projeção da Bulma incorreta.");
        Assert(collection.FindChildren("*", "Button", true, false).OfType<Button>()
            .Any(b => b.Disabled && b.Text == "Ainda não coletado"), "Troca de lutador bloqueado habilitada.");
        _player.Set(nameof(Player.EquippedSignature),
            InventoryState.BuildSignature(ItemRegistry.TrainingGlovesId, null, ItemRegistry.TravelBootsId, ItemRegistry.KiBandId));
        Assert(labels.Any(label => label.Name == "GearRate0" && label.Text == "×1,10")
            && labels.Any(label => label.Name == "GearRate1" && label.Text == "—")
            && labels.Any(label => label.Name == "GearRate2" && label.Text == "×1,20")
            && labels.Any(label => label.Name == "GearRate3" && label.Text == "×1,10")
            && labels.Any(label => label.Text == "78"), "Prévia com luvas, botas e faixa para a Bulma.");
        _player.Set(nameof(Player.EquippedSignature), InventoryState.EmptySignature);
        var controls = collection.FindChildren("*", "Button", true, false).OfType<Button>().ToArray();
        void Press(string name) => controls.Single(b => b.Text == name).EmitSignal(Button.SignalName.Pressed);
        Press("Coletados");
        Assert(grid.GetChildCount() == 2, "Posse duplicada ou personagem inválido.");
        grid.GetChild<Button>(1).EmitSignal(Button.SignalName.Pressed);
        Assert(collection.FindChildren("*", "Label", true, false).OfType<Label>()
            .Any(label => label.Text == "VILA DE OOLONG"), "Ficha de Oolong.");
        Press("A coletar");
        Assert(grid.GetChildCount() == 6, "Filtro dos que faltam.");
        collection.Handle(new InputEventKey { Pressed = true, Keycode = Key.Escape });
        Assert(!collection.Visible && !_player.InventoryOpen, "Movimento bloqueado ao sair.");
        Reply("goku");
        Assert(grid.GetChildCount() == 8, "Filtro herdado na reabertura.");
        collection.Handle(new InputEventKey { Pressed = true, Keycode = Key.Escape });
        Reply(CharacterRegistry.All.Select(fighter => fighter.Id).ToArray());
        Press("A coletar");
        Assert(!grid.Visible && grid.GetChildCount() == 0 && collection.FindChildren("*", "Label", true, false)
            .OfType<Label>().Any(label => label.Text == "Coleção completa!" && label.IsVisibleInTree()),
            "Coleção completa não exibiu o estado vazio.");
        Press("Todos");
        Assert(grid.Visible && grid.GetChildCount() == CharacterRegistry.All.Count,
            "Galeria não voltou após o estado vazio.");
        _player.Position += new Vector2(300, 0);
        collection._Process(0);
        Assert(!collection.Visible, "Coleção aberta longe da Bulma.");
    }

    private void ValidateStageSelector()
    {
        const string modalRoot = "MapModal/MapPanel/MarginContainer/Content";
        const string track = $"{modalRoot}/StageScroll/StageTrackCenter/StageTrack";
        const string detail = $"{modalRoot}/DetailPanel/Margin/DetailContent";

        TextureButton phaseButton = _hud.GetNode<TextureButton>("Actions/MapButton");
        Control phaseModal = _hud.GetNode<Control>("MapModal");
        Assert(phaseButton.TooltipText == "Fases" && !phaseModal.Visible,
            "Atalho de fases inconsistente.");

        _hud.GetNode<DragonRadar>("Radar").EmitSignal(TextureButton.SignalName.Pressed);
        Assert(phaseModal.Visible && !GetTree().Paused,
            "Seletor de fases não abriu como camada de UI multiplayer.");
        Assert(_hud.GetNode<Label>($"{modalRoot}/Header/Titles/Title").Text == "FASES"
            && _hud.GetNode<Label>($"{modalRoot}/Header/Titles/Saga").Text
                == "A BUSCA PELAS ESFERAS",
            "Cabeçalho narrativo do seletor está incorreto.");

        (string NodeName, string DisplayName)[] expectedStages =
        {
            ("Spawn", "ILHA KAME"),
            ("Stage01", "BEAR THIEF"),
            ("Stage02", "OOLONG"),
            ("Stage03", "YAMCHA"),
            ("Stage04", "MONSTER CARROT"),
            ("Stage05", "IMPERADOR PILAF"),
        };
        foreach ((string nodeName, string displayName) in expectedStages)
        {
            Assert(_hud.GetNode<Button>($"{track}/{nodeName}/Marker").AccessibilityName == displayName,
                $"Marcador sem identificação: {displayName}.");
            Assert(_hud.GetNode<Label>($"{track}/{nodeName}/Name").Text == displayName,
                $"Destino {nodeName} não apresentou o nome esperado.");
        }

        Assert(_hud.GetNode<Label>($"{track}/Spawn/State").Text == "ATUAL"
            && _hud.GetNode<Label>($"{track}/Spawn/Selection").Text == "▲"
            && _hud.GetNodeOrNull<Control>($"{track}/SpawnGap") is not null
            && _hud.GetNodeOrNull<ColorRect>($"{track}/SpawnGap/Line") is null,
            "Spawn isolado não recebeu estado, seleção ou separação corretos.");
        Assert(_hud.GetNode<Label>($"{detail}/PhaseNumber").Text == "PONTO DE PARTIDA"
            && _hud.GetNode<Label>($"{detail}/BossTitle").Text == "ILHA KAME"
            && _hud.GetNode<Label>($"{detail}/Footer/BossInfo/Label").Text == "PRÓXIMA FASE"
            && _hud.GetNode<Label>($"{detail}/Footer/BossInfo/BossName").Text == "BEAR THIEF",
            "Ficha do ponto de partida não apresentou a Kame House.");
        Button kameHouseAction = _hud.GetNode<Button>(
            $"{detail}/Footer/ActionArea/KameHouseButton");
        Button nextStage = _hud.GetNode<Button>($"{detail}/Footer/ActionArea/NextStageButton");
        Assert(!kameHouseAction.Visible && nextStage.Visible
            && !_hud.GetNode<Control>($"{detail}/Footer/StatusInfo").Visible,
            "A ilha atual deve sugerir a próxima fase sem repetir o status.");

        nextStage.EmitSignal(Button.SignalName.Pressed);
        Assert(!nextStage.Visible && _hud.GetNode<Control>($"{detail}/Footer/StatusInfo").Visible,
            "A prévia da próxima fase não restaurou o status.");
        Assert(_hud.GetNode<Label>($"{detail}/PhaseNumber").Text == "FASE 01"
            && _hud.GetNode<Label>($"{detail}/BossTitle").Text == "BEAR THIEF"
            && _hud.GetNode<Label>($"{detail}/Subtitle").Text == "O Ladrão da Estrada"
            && _hud.GetNode<Label>($"{detail}/Description").Text.Contains(
                "bloqueia o caminho", StringComparison.Ordinal)
            && _hud.GetNode<Label>($"{detail}/Footer/BossInfo/BossName").Text == "BEAR THIEF",
            "Painel narrativo não atualizou para Bear Thief.");
        Button cleanPathAction = _hud.GetNode<Button>(
            $"{detail}/Footer/ActionArea/CleanPathButton");
        Assert(cleanPathAction.Visible && !cleanPathAction.Disabled
            && cleanPathAction.Text == "VIAJAR"
            && _hud.GetNode<Label>($"{track}/Stage01/State").Text == "DISPONÍVEL"
            && _player.MapId == WorldMaps.KameHouse,
            "Selecionar Bear Thief viajou imediatamente ou alterou a ação existente.");

        _hud.GetNode<Button>($"{track}/Stage02/Marker").EmitSignal(Button.SignalName.Pressed);
        Button lockedAction = _hud.GetNode<Button>(
            $"{detail}/Footer/ActionArea/LockedActionButton");
        Assert(_hud.GetNode<Label>($"{detail}/BossTitle").Text == "OOLONG"
            && _hud.GetNode<Label>($"{detail}/Subtitle").Text == "O Terror da Vila"
            && _hud.GetNode<Label>($"{track}/Stage02/State").Text == "BLOQUEADA"
            && _hud.GetNode<Label>($"{detail}/Footer/StatusInfo/Status").Text == "BLOQUEADA"
            && lockedAction.Visible && lockedAction.Disabled
            && _player.MapId == WorldMaps.KameHouse,
            "Fase futura não preservou seu estado apenas visual e bloqueado.");

        _player.SetCompletedStages(new[] { StageIds.BearThief });
        _hud.GetNode<Button>($"{track}/Stage02/Marker").EmitSignal(Button.SignalName.Pressed);
        Assert(cleanPathAction.Visible && !cleanPathAction.Disabled && !lockedAction.Visible
            && _hud.GetNode<Label>($"{track}/Stage02/State").Text == "DISPONÍVEL",
            "Conclusão de Bear Thief não liberou a viagem para Oolong.");
        _player.MapId = WorldMaps.Oolong02;
        Assert(_hud.GetNode<Button>("Actions/AutoHuntButton").Visible, "Caça não apareceu na vila.");
        _player.MapId = WorldMaps.OolongBoss;
        Assert(!_hud.GetNode<Button>("Actions/AutoHuntButton").Visible, "Caça habilitada na praça.");
        _player.MapId = WorldMaps.KameHouse;

        _hud.GetNode<Button>($"{track}/Stage03/Marker").EmitSignal(Button.SignalName.Pressed);
        Assert(lockedAction.Visible, "Deserto disponível antes de vencer Oolong.");
        _player.SetCompletedStages(new[] { StageIds.BearThief, StageIds.Oolong });
        _hud.GetNode<Button>($"{track}/Stage03/Marker").EmitSignal(Button.SignalName.Pressed);
        Assert(cleanPathAction.Visible && !lockedAction.Visible, "Viagem ao deserto bloqueada.");

        _hud.GetNode<Button>($"{track}/Stage05/Marker").EmitSignal(Button.SignalName.Pressed);
        Assert(_hud.GetNode<Label>($"{track}/Stage05/FinalBadge").Text == "FINAL"
            && _hud.GetNode<Label>($"{detail}/BossTitle").Text == "IMPERADOR PILAF"
            && _hud.GetNode<Label>($"{detail}/Subtitle").Text == "O Castelo de Pilaf",
            "Final da saga não recebeu a apresentação do Imperador Pilaf.");

        _hud.GetNode<Button>($"{modalRoot}/Header/CloseButton")
            .EmitSignal(Button.SignalName.Pressed);
        Assert(!phaseModal.Visible, "Botão X não fechou o seletor de fases.");

        phaseButton.EmitSignal(TextureButton.SignalName.Pressed);
        _hud._UnhandledInput(new InputEventKey
        {
            Keycode = Key.Escape,
            Pressed = true,
        });
        Assert(!phaseModal.Visible, "Tecla Esc não fechou o seletor de fases.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
