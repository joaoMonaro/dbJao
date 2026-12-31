using Godot;
using static HudArt;

public partial class Hud : CanvasLayer
{
    private sealed record StagePresentation(
        string Title,
        string Subtitle,
        string Description,
        string BossName,
        string? MapId,
        string? Landscape,
        string? EnemyArt,
        bool IsSpawn = false);

    private static readonly StagePresentation[] Stages =
    [
        new(
            "ILHA KAME",
            "O Ponto de Partida",
            "A jornada começa na ilha do Mestre Kame.\n"
                + "Use este local como ponto de encontro, preparação e retorno antes de partir para as fases.",
            "BEAR THIEF",
            WorldMaps.KameHouse, "kame_house", null,
            IsSpawn: true),
        new(
            "BEAR THIEF",
            "O Ladrão da Estrada",
            "A jornada de Goku começa a ficar perigosa.\n"
                + "Um enorme ladrão bloqueia o caminho e ataca qualquer viajante que se aproxima.\n"
                + "Derrote Bear Thief e continue sua aventura.",
            "BEAR THIEF",
            WorldMaps.BearThief01, "bear_thief_01", "bear_thief"),
        new(
            "OOLONG",
            "O Terror da Vila",
            "Uma pequena comunidade vive com medo de uma criatura capaz de assumir diferentes formas.\n"
                + "Saia da faixa da investida e ataque quando Oolong voltar à forma normal.",
            "OOLONG",
            WorldMaps.Oolong01, "oolong_village", "oolong"),
        new(
            "YAMCHA",
            "O Bandido do Deserto",
            "No caminho pelas terras áridas, Goku encontra um adversário muito mais habilidoso.\n"
                + "Saia da faixa de areia e contra-ataque enquanto Yamcha recupera o fôlego.",
            "YAMCHA",
            WorldMaps.Yamcha01, "yamcha_desert", "yamcha"),
        new(
            "MONSTER CARROT",
            "A Gangue dos Coelhos",
            "Uma gangue peculiar domina a região e todos parecem temer seu líder.\n"
                + "Atravesse seus capangas e enfrente Monster Carrot.",
            "MONSTER CARROT",
            null, null, "monster_carrot"),
        new(
            "IMPERADOR PILAF",
            "O Castelo de Pilaf",
            "A busca pelas Esferas do Dragão leva Goku ao esconderijo do Imperador Pilaf.\n"
                + "Supere seus servos e avance pelo castelo até o confronto final desta jornada.",
            "IMPERADOR PILAF",
            null, null, "pilaf"),
    ];

    [Export] public StringName PlayerGroup { get; set; } = new("player");

    private FighterStatus _status = null!;
    private ActionDock _actions = null!;
    private DragonRadar _radar = null!;
    private Button _nextStageButton = null!;
    private Button _portraitButton = null!;
    private readonly CollectionModal _collection = new();
    private readonly EquipmentModal _gear = new();
    private PlayerProfileModal _profileModal = null!;
    private TextureButton _mapButton = null!;
    private Button _skillButton = null!;
    private int _lastSkillTick = -1;
    private double _missFeedback;
    private Button _autoHuntButton = null!;
    private Control _mapModal = null!;
    private Button _closeMapButton = null!;
    private Button _stageTravelButton = null!;
    private Button _kameHouseButton = null!;
    private Button _lockedActionButton = null!;
    private readonly StagePreview _preview = new();
    private readonly Texture2D?[] _stageArt = new Texture2D?[Stages.Length];
    private Button[] _stageButtons = [];
    private Label[] _stageStateLabels = [];
    private Label[] _stageSelectionLabels = [];
    private Label _phaseNumberLabel = null!;
    private Label _phaseBossTitle = null!;
    private Label _phaseSubtitle = null!;
    private Label _phaseDescription = null!;
    private Label _phaseEncounterLabel = null!;
    private Label _phaseBossName = null!;
    private Label _phaseStatus = null!;
    private Button _debugCommandsToggle = null!;
    private PanelContainer _debugCommandsPanel = null!;
    private Label _debugCommandOutput = null!;
    private LineEdit _debugCommandInput = null!;
    private Player? _boundPlayer;
    private int _selectedStageIndex;

    public override void _Ready()
    {
        _status = GetNode<FighterStatus>("Status");
        _actions = GetNode<ActionDock>("Actions");
        _radar = GetNode<DragonRadar>("Radar");
        _portraitButton = _status.Profile;
        _skillButton = _actions.Skill;
        _status.Hide();
        _actions.Hide();
        _radar.Hide();
        _profileModal = GetNode<PlayerProfileModal>("PlayerProfileModal");
        _mapButton = _actions.Stages;
        _autoHuntButton = _actions.Auto;
        _mapModal = GetNode<Control>("MapModal");
        _closeMapButton = GetNode<Button>(
            "MapModal/MapPanel/MarginContainer/Content/Header/CloseButton"
        );
        _stageTravelButton = GetNode<Button>(
            "MapModal/MapPanel/MarginContainer/Content/DetailPanel/Margin/DetailContent/"
                + "Footer/ActionArea/CleanPathButton"
        );
        _kameHouseButton = GetNode<Button>(
            "MapModal/MapPanel/MarginContainer/Content/DetailPanel/Margin/DetailContent/"
                + "Footer/ActionArea/KameHouseButton"
        );
        _lockedActionButton = GetNode<Button>(
            "MapModal/MapPanel/MarginContainer/Content/DetailPanel/Margin/DetailContent/"
                + "Footer/ActionArea/LockedActionButton"
        );
        string stageTrack =
            "MapModal/MapPanel/MarginContainer/Content/StageScroll/StageTrackCenter/StageTrack";
        _stageButtons =
        [
            GetNode<Button>($"{stageTrack}/Spawn/Marker"),
            GetNode<Button>($"{stageTrack}/Stage01/Marker"),
            GetNode<Button>($"{stageTrack}/Stage02/Marker"),
            GetNode<Button>($"{stageTrack}/Stage03/Marker"),
            GetNode<Button>($"{stageTrack}/Stage04/Marker"),
            GetNode<Button>($"{stageTrack}/Stage05/Marker"),
        ];
        _stageStateLabels =
        [
            GetNode<Label>($"{stageTrack}/Spawn/State"),
            GetNode<Label>($"{stageTrack}/Stage01/State"),
            GetNode<Label>($"{stageTrack}/Stage02/State"),
            GetNode<Label>($"{stageTrack}/Stage03/State"),
            GetNode<Label>($"{stageTrack}/Stage04/State"),
            GetNode<Label>($"{stageTrack}/Stage05/State"),
        ];
        _stageSelectionLabels =
        [
            GetNode<Label>($"{stageTrack}/Spawn/Selection"),
            GetNode<Label>($"{stageTrack}/Stage01/Selection"),
            GetNode<Label>($"{stageTrack}/Stage02/Selection"),
            GetNode<Label>($"{stageTrack}/Stage03/Selection"),
            GetNode<Label>($"{stageTrack}/Stage04/Selection"),
            GetNode<Label>($"{stageTrack}/Stage05/Selection"),
        ];
        string detail =
            "MapModal/MapPanel/MarginContainer/Content/DetailPanel/Margin/DetailContent";
        _nextStageButton = GetNode<Button>($"{detail}/Footer/ActionArea/NextStageButton");
        _phaseNumberLabel = GetNode<Label>($"{detail}/PhaseNumber");
        _phaseBossTitle = GetNode<Label>($"{detail}/BossTitle");
        _phaseSubtitle = GetNode<Label>($"{detail}/Subtitle");
        _phaseDescription = GetNode<Label>($"{detail}/Description");
        _phaseEncounterLabel = GetNode<Label>($"{detail}/Footer/BossInfo/Label");
        _phaseBossName = GetNode<Label>($"{detail}/Footer/BossInfo/BossName");
        _phaseStatus = GetNode<Label>($"{detail}/Footer/StatusInfo/Status");
        StyleMap();
        _debugCommandsToggle = GetNode<Button>("DebugCommandsToggle");
        _debugCommandsPanel = GetNode<PanelContainer>("DebugCommands");
        _debugCommandOutput = GetNode<Label>(
            "DebugCommands/MarginContainer/VBoxContainer/Output"
        );
        _debugCommandInput = GetNode<LineEdit>(
            "DebugCommands/MarginContainer/VBoxContainer/Input"
        );

        _mapButton.Pressed += OpenMapModal;
        _nextStageButton.Pressed += SelectStage01;
        _radar.Pressed += OpenMapModal;
        _actions.Attack.Pressed += Punch;
        _skillButton.Pressed += UseSkill;
        _autoHuntButton.Pressed += ToggleAutoHunt;
        _closeMapButton.Pressed += CloseMapModal;
        _stageTravelButton.Pressed += TravelToSelectedStage;
        _kameHouseButton.Pressed += TravelToKameHouse;
        _stageButtons[0].Pressed += SelectSpawn;
        _stageButtons[1].Pressed += SelectStage01;
        _stageButtons[2].Pressed += SelectStage02;
        _stageButtons[3].Pressed += SelectStage03;
        _stageButtons[4].Pressed += SelectStage04;
        _stageButtons[5].Pressed += SelectStage05;
        _portraitButton.Pressed += OpenProfileModal;
        AddChild(_gear);
        AddChild(_collection);
        var bag = _actions.Backpack;
        bag.TooltipText = "Mochila [B]";
        bag.Pressed += () => _gear.Open(false);
        _debugCommandsToggle.Pressed += ToggleDebugCommands;
        _debugCommandInput.TextSubmitted += SubmitDebugCommand;
        _debugCommandsToggle.Visible = OS.IsDebugBuild();
        SetDebugCommandsExpanded(false);

        GetTree().NodeAdded += OnNodeAdded;
        CallDeferred(MethodName.TryBindLocalPlayer);
    }

    public override void _ExitTree()
    {
        GetTree().NodeAdded -= OnNodeAdded;
        _radar.Pressed -= OpenMapModal;
        _actions.Attack.Pressed -= Punch;
        _portraitButton.Pressed -= OpenProfileModal;
        _mapButton.Pressed -= OpenMapModal;
        _nextStageButton.Pressed -= SelectStage01;
        _skillButton.Pressed -= UseSkill;
        _autoHuntButton.Pressed -= ToggleAutoHunt;
        _closeMapButton.Pressed -= CloseMapModal;
        _stageTravelButton.Pressed -= TravelToSelectedStage;
        _kameHouseButton.Pressed -= TravelToKameHouse;
        _stageButtons[0].Pressed -= SelectSpawn;
        _stageButtons[1].Pressed -= SelectStage01;
        _stageButtons[2].Pressed -= SelectStage02;
        _stageButtons[3].Pressed -= SelectStage03;
        _stageButtons[4].Pressed -= SelectStage04;
        _stageButtons[5].Pressed -= SelectStage05;
        _debugCommandsToggle.Pressed -= ToggleDebugCommands;
        _debugCommandInput.TextSubmitted -= SubmitDebugCommand;
        UnbindPlayer();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_profileModal.IsOpen)
            return;

        if (!_mapModal.Visible && !_debugCommandInput.HasFocus() && (_gear.Handle(input) || _collection.Handle(input)))
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        if (!_mapModal.Visible && !_collection.Visible && _boundPlayer is { InventoryOpen: false }
            && GetViewport().GuiGetFocusOwner() is not LineEdit
            && input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.M or Key.P } shortcut)
        {
            if (shortcut.Keycode == Key.M)
                OpenMapModal();
            else
                OpenProfileModal();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (_skillButton.Visible && !_mapModal.Visible && !_skillButton.Disabled
            && GetViewport().GuiGetFocusOwner() is not LineEdit
            && input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Q })
        {
            UseSkill();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (_autoHuntButton.Visible && !_mapModal.Visible
            && GetViewport().GuiGetFocusOwner() is not LineEdit
            && input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.H })
        {
            ToggleAutoHunt();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (_mapModal.Visible && input is InputEventKey mapKey
            && mapKey.Pressed && !mapKey.Echo && mapKey.Keycode == Key.Escape)
        {
            CloseMapModal();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (!_debugCommandsToggle.Visible || input is not InputEventKey key
            || !key.Pressed || key.Echo)
            return;

        if (key.Keycode == Key.Slash && !_debugCommandInput.HasFocus())
        {
            SetDebugCommandsExpanded(true);
            _debugCommandInput.Text = "/";
            _debugCommandInput.CaretColumn = 1;
            _debugCommandInput.GrabFocus();
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode == Key.Escape && _debugCommandsPanel.Visible)
        {
            SetDebugCommandsExpanded(false);
            GetViewport().SetInputAsHandled();
        }
    }

    private void OnNodeAdded(Node node)
    {
        if (node is Player)
            CallDeferred(MethodName.TryBindLocalPlayer);
    }

    private void TryBindLocalPlayer()
    {
        if (GodotObject.IsInstanceValid(_boundPlayer))
            return;

        int localPeerId = Multiplayer.GetUniqueId();
        foreach (Node node in GetTree().GetNodesInGroup(PlayerGroup))
        {
            if (node is not Player player || player.OwnerPeerId != localPeerId)
                continue;

            _boundPlayer = player;
            _status.Show();
            _actions.Show();
            _radar.Bind(player);
            if (!NetworkManager.RunningAsServer && Multiplayer.MultiplayerPeer is ENetMultiplayerPeer peer
                && peer.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Connected)
                player.SendGearRequest(GearAction.OpenBag);
            player.ProgressionChanged += OnProgressionChanged;
            OnProgressionChanged(player.Level, player.Reset);
            player.AutoHuntChanged += RefreshAutoHunt;
            RefreshAutoHunt();
            player.HealthChanged += OnHealthChanged;
            player.ManaChanged += OnManaChanged;
            player.SkillMissed += OnSkillMissed;
            player.ExperienceChanged += OnExperienceChanged;
            player.CombatStatsChanged += OnCombatStatsChanged;
            player.DebugCommandResult += OnDebugCommandResult;
            player.TreeExiting += OnBoundPlayerExiting;
            _profileModal.Bind(player);
            _gear.Bind(player);
            _collection.Bind(player);

            OnHealthChanged(player.CurrentHealth, player.MaxHealth);
            OnManaChanged(player.CurrentMana, player.MaxMana);
            OnExperienceChanged(player.CurrentExperience, player.MaxExperience);
            CombatStats stats = player.CurrentCombatStats;
            OnCombatStatsChanged(
                player.ActiveCharacterDefinition.Name,
                stats.Attack,
                stats.Defense,
                stats.KiAttack);
            return;
        }
    }

    private void OnBoundPlayerExiting()
    {
        UnbindPlayer();
    }

    private void OnProgressionChanged(int level, long reset)
    {
        _status.SetLevel(level);
    }

    private void Punch()
    {
        if (!_profileModal.IsOpen && !_mapModal.Visible && !_debugCommandInput.HasFocus())
            _boundPlayer?.AttackOnce();
    }

    private void UseSkill()
    {
        if (!_profileModal.IsOpen && !_mapModal.Visible && !_debugCommandInput.HasFocus())
            _boundPlayer?.CastSkill();
    }

    public override void _Process(double delta)
    {
        if (!GodotObject.IsInstanceValid(_boundPlayer))
            return;
        var hero = _boundPlayer!;
        _skillButton.Visible = hero.CanAct && hero.MapId != WorldMaps.KameHouse;
        bool wasMissing = _missFeedback > 0;
        _missFeedback = System.Math.Max(0, _missFeedback - delta);
        if (_skillButton.Visible && (_lastSkillTick != hero.SkillTicks || (wasMissing && _missFeedback == 0)))
            RefreshSkill();
    }

    private void OnSkillMissed()
    {
        _missFeedback = 1.1;
        RefreshSkill();
    }

    private void RefreshSkill()
    {
        if (_boundPlayer is not { } hero || !GodotObject.IsInstanceValid(hero))
            return;
        var skill = hero.ActiveCharacterDefinition.Skill;
        _lastSkillTick = hero.SkillTicks;
        _skillButton.Disabled = hero.CurrentMana < skill.Cost || hero.SkillTicks > 0;
        string state = hero.SkillTicks > 0 ? $"Recarga {hero.SkillTicks / 10f:0.0} s"
            : hero.CurrentMana < skill.Cost ? "Ki insuficiente" : _missFeedback > 0 ? "Sem alvo ao alcance" : "Pronta";
        _actions.UpdateSkill(skill, hero.SkillTicks, state);
    }

    private void ToggleAutoHunt() => _boundPlayer?.ToggleAutoHunt();

    private void RefreshAutoHunt()
    {
        _autoHuntButton.Visible = _boundPlayer is { IsHuntRoom: true, CanAct: true };
        bool active = _boundPlayer?.IsAutoHunting == true;
        _autoHuntButton.Text = active
            ? "Caça ativa   •   Parar [H]\nMova-se para assumir o controle"
            : "Iniciar caça  [H]";
        _actions.SetHunt(active);
        _actions.Attack.Disabled = _boundPlayer?.CanAct != true;
        _radar.UpdateZone();
    }

    private void UnbindPlayer()
    {
        _status.Clear();
        _actions.Hide();
        _radar.Bind(null);
        _skillButton.Visible = false;
        _missFeedback = 0;
        _lastSkillTick = -1;
        _autoHuntButton.Visible = false;
        if (!GodotObject.IsInstanceValid(_boundPlayer))
        {
            _collection.Bind(null);
            _gear.Bind(null);
            _profileModal.Bind(null);
            _boundPlayer = null;
            return;
        }

        _boundPlayer!.AutoHuntChanged -= RefreshAutoHunt;
        _boundPlayer.ProgressionChanged -= OnProgressionChanged;
        _boundPlayer.HealthChanged -= OnHealthChanged;
        _boundPlayer.ManaChanged -= OnManaChanged;
        _boundPlayer.SkillMissed -= OnSkillMissed;
        _boundPlayer.ExperienceChanged -= OnExperienceChanged;
        _boundPlayer.CombatStatsChanged -= OnCombatStatsChanged;
        _boundPlayer.DebugCommandResult -= OnDebugCommandResult;
        _boundPlayer.TreeExiting -= OnBoundPlayerExiting;
        _collection.Bind(null);
        _gear.Bind(null);
        _profileModal.Bind(null);
        _boundPlayer = null;
    }

    private void OnHealthChanged(int current, int maximum)
    {
        RefreshAutoHunt();
        _status.SetHealth(current, maximum);
    }

    private void OnManaChanged(int current, int maximum)
    {
        RefreshSkill();
        _status.SetMana(current, maximum);
    }

    private void OnExperienceChanged(long current, long maximum)
    {
        _status.SetExperience(current, maximum);
    }

    private void OnCombatStatsChanged(
        string characterName,
        long attack,
        long defense,
        long kiAttack)
    {
        if (GodotObject.IsInstanceValid(_boundPlayer))
        {
            _status.SetFighter(_boundPlayer!.ActiveCharacterDefinition);
            RefreshSkill();
        }
    }

    private void OpenProfileModal()
    {
        _profileModal.Open();
    }

    private void SubmitDebugCommand(string command)
    {
        if (_boundPlayer is null)
        {
            OnDebugCommandResult("Entre com um personagem antes de executar comandos.", false);
            return;
        }

        _debugCommandOutput.Text = "Executando...";
        _debugCommandOutput.Modulate = Colors.White;
        _debugCommandInput.Clear();
        _boundPlayer.SubmitDebugCommand(command);
    }

    private void OnDebugCommandResult(string message, bool success)
    {
        _debugCommandOutput.Text = message;
        _debugCommandOutput.Modulate = success
            ? new Color("b8f5b1")
            : new Color("ff9e9e");
    }

    private void ToggleDebugCommands()
    {
        SetDebugCommandsExpanded(!_debugCommandsPanel.Visible);
        if (_debugCommandsPanel.Visible)
            _debugCommandInput.GrabFocus();
    }

    private void SetDebugCommandsExpanded(bool expanded)
    {
        _debugCommandsPanel.Visible = expanded && _debugCommandsToggle.Visible;
        _debugCommandsToggle.Text = _debugCommandsPanel.Visible ? "×" : "XP";
        _debugCommandsToggle.TooltipText = _debugCommandsPanel.Visible
            ? "Recolher comandos de debug"
            : "Abrir comandos de debug de XP";

        if (!_debugCommandsPanel.Visible && _debugCommandInput.HasFocus())
            _debugCommandInput.ReleaseFocus();
    }

    private void StyleMap()
    {
        var panel = _mapModal.GetNode<PanelContainer>("MapPanel");
        var content = panel.GetNode<VBoxContainer>("MarginContainer/Content");
        ModalArt.Frame(panel);
        ModalArt.Heading(content.GetNode<HBoxContainer>("Header"), Map);
        ModalArt.Text(content.GetNode<Label>("Header/Titles/Title"), Gold, 16);
        ModalArt.Text(content.GetNode<Label>("Header/Titles/Saga"), Colors.White, 31);
        ModalArt.ButtonStyle(_closeMapButton);
        _closeMapButton.CustomMinimumSize = new Vector2(52, 48);

        var detail = content.GetNode<PanelContainer>("DetailPanel");
        detail.AddThemeStyleboxOverride("panel", ModalArt.Box(new Color("0b1427"), new Color("395e8a"), 0));
        detail.GetNode<MarginContainer>("Margin").AddThemeConstantOverride("margin_left", 336);
        detail.AddChild(_preview);
        _preview.MouseFilter = Control.MouseFilterEnum.Ignore;
        _preview.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        _preview.CustomMinimumSize = new Vector2(312, 0);
        ModalArt.Text(_phaseNumberLabel, Gold, 16);
        ModalArt.Text(_phaseBossTitle, Colors.White, 33);
        ModalArt.Text(_phaseSubtitle, ModalArt.Blue, 20);
        _phaseDescription.AddThemeFontSizeOverride("font_size", 19);
        _phaseDescription.AddThemeConstantOverride("line_spacing", 6);
        ModalArt.Text(_phaseBossName, Gold, 19);
        ModalArt.Text(_phaseStatus, Colors.White, 18);
        foreach (Button button in new[] { _nextStageButton, _stageTravelButton, _kameHouseButton, _lockedActionButton })
            ModalArt.ButtonStyle(button);
        for (int i = 0; i < _stageButtons.Length; i++)
        {
            var marker = _stageButtons[i];
            if (Stages[i].EnemyArt is { } enemy)
                _stageArt[i] = StagePreview.EnemyTexture(enemy);
            Texture2D icon = _stageArt[i] ?? Icon(Scope);
            string number = Stages[i].IsSpawn ? "" : marker.Text;
            Rect2 region = StagePreview.Fit(icon, new Vector2(39, 39), Stages[i].IsSpawn ? 78 : 61);
            marker.AccessibilityName = Stages[i].Title;
            marker.Text = "";
            marker.Draw += () =>
            {
                marker.DrawTextureRect(icon, region, false);
                if (!string.IsNullOrEmpty(number))
                    Badge(marker, new Rect2(43, 52, 46, 26), number, 14, true);
            };
            var stop = marker.GetParent<VBoxContainer>();
            ModalArt.Text(stop.GetNode<Label>("Name"), Colors.White, 17);
            ModalArt.Text(stop.GetNode<Label>("State"), Paper, 14);
            ModalArt.Text(stop.GetNode<Label>("Selection"), Gold, 14);
            marker.CustomMinimumSize = new Vector2(78, 78);
            marker.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
            marker.AddThemeStyleboxOverride("hover", Orb(Paper, Orange));
            marker.AddThemeStyleboxOverride("pressed", Orb(Orange, Gold));
        }
    }

    private static StyleBoxFlat Orb(Color fill, Color edge)
    {
        var orb = ModalArt.Box(fill, edge, 0, 5);
        orb.SetCornerRadiusAll(40);
        orb.ShadowColor = Ink;
        orb.ShadowSize = 4;
        return orb;
    }

    private void OpenMapModal()
    {
        _selectedStageIndex = Mathf.Max(GetCurrentStageIndex(), 0);
        RefreshStageSelection();
        _mapModal.Visible = true;
    }

    private void CloseMapModal()
    {
        _mapModal.Visible = false;
    }

    private void SelectSpawn() => SelectStage(0);

    private void SelectStage01() => SelectStage(1);

    private void SelectStage02() => SelectStage(2);

    private void SelectStage03() => SelectStage(3);

    private void SelectStage04() => SelectStage(4);

    private void SelectStage05() => SelectStage(5);

    private void SelectStage(int index)
    {
        if (index < 0 || index >= Stages.Length)
            return;

        _selectedStageIndex = index;
        RefreshStageSelection();
    }

    private bool IsLocked(StagePresentation stage) =>
        stage.MapId is null || _boundPlayer?.CanAccessArea(stage.MapId) == false;

    private void RefreshStageSelection()
    {
        int currentStageIndex = GetCurrentStageIndex();
        for (int index = 0; index < Stages.Length; index++)
        {
            bool isCurrent = index == currentStageIndex && _boundPlayer is not null;
            bool isLocked = IsLocked(Stages[index]);
            _stageSelectionLabels[index].Text = index == _selectedStageIndex ? "▲" : string.Empty;
            _stageStateLabels[index].Text = isLocked
                ? "BLOQUEADA"
                : isCurrent ? "ATUAL" : "DISPONÍVEL";
            bool selectedStop = index == _selectedStageIndex;
            Color status = isLocked ? new Color("a4b5cd") : isCurrent ? Gold : ModalArt.Blue;
            _stageStateLabels[index].AddThemeColorOverride("font_color", status);
            var marker = _stageButtons[index];
            marker.AddThemeStyleboxOverride("normal", Orb(isLocked ? new Color("8799af") : isCurrent ? Gold : ModalArt.Blue,
                selectedStop ? Orange : Ink));
            marker.GetParent().GetNode<Label>("Name").AddThemeColorOverride("font_color",
                selectedStop ? Gold : Colors.White);
        }

        StagePresentation selected = Stages[_selectedStageIndex];
        _preview.Select(selected.Landscape, _stageArt[_selectedStageIndex]);
        bool selectedIsCurrent = _boundPlayer is not null
            && IsSameStageLocation(selected.MapId, _boundPlayer.MapId);
        bool selectedIsLocked = IsLocked(selected);

        _phaseNumberLabel.Text = selected.IsSpawn
            ? "PONTO DE PARTIDA"
            : $"FASE {_selectedStageIndex:00}";
        _phaseBossTitle.Text = selected.Title;
        _phaseSubtitle.Text = selected.Subtitle;
        _phaseDescription.Text = selectedIsLocked && selected.MapId == WorldMaps.Yamcha01
            ? "Para liberar o deserto, cause dano ao Oolong e fique na praça até a vitória."
            : selectedIsLocked && selected.MapId == WorldMaps.Oolong01
            ? "Para liberar a vila, cause dano ao Bear Thief e fique na arena até a vitória."
            : selected.Description;
        _phaseEncounterLabel.Text = selected.IsSpawn ? "PRÓXIMA FASE" : "ADVERSÁRIO PRINCIPAL";
        _phaseBossName.Text = selected.BossName;
        _phaseStatus.GetParent<Control>().Visible = !selectedIsCurrent;
        _phaseStatus.Text = selectedIsLocked
            ? "BLOQUEADA"
            : "DISPONÍVEL";
        _phaseStatus.Modulate = selectedIsLocked
            ? new Color("aac3df")
            : new Color("b8d7f2");

        _nextStageButton.Visible = selectedIsCurrent && selected.IsSpawn;
        _stageTravelButton.Visible = !selectedIsCurrent && !selectedIsLocked
            && selected.MapId is WorldMaps.BearThief01 or WorldMaps.Oolong01 or WorldMaps.Yamcha01;
        _kameHouseButton.Visible = !selectedIsCurrent && selected.MapId == WorldMaps.KameHouse;
        _lockedActionButton.Visible = selectedIsLocked;

        Button? travelButton = selected.MapId switch
        {
            WorldMaps.BearThief01 or WorldMaps.Oolong01 or WorldMaps.Yamcha01 => _stageTravelButton,
            WorldMaps.KameHouse => _kameHouseButton,
            _ => null,
        };
        if (travelButton is not null)
            travelButton.Disabled = _boundPlayer is null || selectedIsCurrent;
    }

    private int GetCurrentStageIndex()
    {
        if (WorldMaps.IsYamchaArea(_boundPlayer?.MapId))
            return 3;
        if (WorldMaps.IsOolongArea(_boundPlayer?.MapId))
            return 2;
        if (WorldMaps.IsBearThiefArea(_boundPlayer?.MapId))
            return 1;
        if (_boundPlayer?.MapId == WorldMaps.KameHouse)
            return 0;
        return -1;
    }

    private static bool IsSameStageLocation(string? selectedMapId, string currentMapId) =>
        selectedMapId == currentMapId
        || selectedMapId == WorldMaps.BearThief01 && WorldMaps.IsBearThiefArea(currentMapId)
        || selectedMapId == WorldMaps.Yamcha01 && WorldMaps.IsYamchaArea(currentMapId)
        || selectedMapId == WorldMaps.Oolong01 && WorldMaps.IsOolongArea(currentMapId);

    private void TravelToSelectedStage()
    {
        string? destination = Stages[_selectedStageIndex].MapId;
        if (destination is not (WorldMaps.BearThief01 or WorldMaps.Oolong01 or WorldMaps.Yamcha01)
            || _boundPlayer?.CanAccessArea(destination) != true)
            return;
        _boundPlayer.TravelToMap(destination);
        CloseMapModal();
    }

    private void TravelToKameHouse()
    {
        _boundPlayer?.TravelToMap(WorldMaps.KameHouse);
        CloseMapModal();
    }
}
