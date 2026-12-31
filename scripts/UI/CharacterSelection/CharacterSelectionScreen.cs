using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static HudArt;

public partial class CharacterSelectionScreen : VBoxContainer
{
    private const int AccountLimit = 5;
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");

    public event Action<CreateGameSessionApiResponse>? SessionCreated;
    public event Action? LogoutRequested;
    private CharacterSelectionManager? _manager;
    private readonly ScrollContainer _scroll = new()
    {
        CustomMinimumSize = new Vector2(0, 432),
        SizeFlagsVertical = SizeFlags.ExpandFill,
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        FollowFocus = true
    };
    private readonly VBoxContainer _roster = new();
    private readonly HBoxContainer _statsRow = new();
    private readonly VBoxContainer _creation = new();
    private readonly Label _creationTitle = new();
    private readonly Label _nameHint = new()
    {
        Text = "Use de 3 a 20 caracteres.",
        HorizontalAlignment = HorizontalAlignment.Center
    };
    private readonly Label _counter = new();
    private readonly Label _fighter = new();
    private readonly Label _nickname = new();
    private readonly Label _region = new();
    private readonly TextureRect _portrait = new();
    private readonly Label[] _stats = new Label[3];
    private readonly Label _status = AuthUi.Status();
    private readonly Button _enter = AuthUi.PrimaryButton("Entrar no jogo");
    private readonly Button _create = AuthUi.PrimaryButton("Criar", true);
    private readonly Button _refresh = AuthUi.LinkButton("Atualizar");
    private readonly Button _logout = AuthUi.PrimaryButton("Sair da conta", true);
    private readonly LineEdit _name = AuthUi.Input("Nome do novo personagem");
    private bool _busy;

    public override void _Ready()
    {
        var header = AuthUi.Title("Seleção de personagens");
        AddChild(header);
        _logout.Pressed += () => LogoutRequested?.Invoke();
        header.AddChild(_logout);

        var body = new HBoxContainer();
        body.AddThemeConstantOverride("separation", 28);
        AddChild(body);
        var details = new VBoxContainer { CustomMinimumSize = new Vector2(512, 0) };
        body.AddChild(details);
        details.AddChild(BuildPreview());
        _enter.Pressed += () => _ = EnterAsync();
        _enter.AddThemeFontSizeOverride("font_size", 25);
        details.AddChild(_enter);

        var gallery = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddChild(gallery);
        var tools = new HBoxContainer();
        gallery.AddChild(tools);
        ModalArt.Text(_counter, Gold, 22);
        _counter.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        tools.AddChild(_counter);
        _refresh.Pressed += () => _ = RefreshAsync();
        tools.AddChild(_refresh);
        gallery.AddChild(_scroll);
        _roster.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _roster.AddThemeConstantOverride("separation", 8);
        _scroll.AddChild(_roster);

        gallery.AddChild(_creation);
        _creation.Alignment = BoxContainer.AlignmentMode.Center;
        _creation.AddThemeConstantOverride("separation", 9);
        ModalArt.Text(_creationTitle, Gold, 24);
        _creation.AddChild(_creationTitle);
        var row = new HBoxContainer();
        _creation.AddChild(row);
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _name.TextSubmitted += _input => _ = CreateAsync();
        _create.CustomMinimumSize = new Vector2(124, 58);
        _create.Pressed += () => _ = CreateAsync();
        row.AddChild(_name);
        row.AddChild(_create);
        ModalArt.Text(_nameHint, ModalArt.Blue, 18);
        _creation.AddChild(_nameHint);
        AddChild(_status);
        SetBusy(false);
    }

    private Control BuildPreview()
    {
        var panel = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        panel.AddThemeStyleboxOverride("panel", ModalArt.Box(Ink, new Color("37527c"), 16));
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 9);
        panel.AddChild(content);
        _nickname.HorizontalAlignment = HorizontalAlignment.Center;
        _nickname.ClipText = true;
        _nickname.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        ModalArt.Text(_nickname, Paper, 34);
        content.AddChild(_nickname);

        var display = new Control { CustomMinimumSize = new Vector2(0, 258), SizeFlagsVertical = SizeFlags.ExpandFill };
        ModalArt.Showcase(display, true);
        content.AddChild(display);
        _portrait.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        _portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        _portrait.TextureFilter = TextureFilterEnum.Linear;
        display.AddChild(_portrait);
        _portrait.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 9);
        _fighter.HorizontalAlignment = _region.HorizontalAlignment = HorizontalAlignment.Center;
        ModalArt.Text(_fighter, Gold, 26);
        ModalArt.Text(_region, ModalArt.Blue, 18);
        content.AddChild(_fighter);
        content.AddChild(_region);
        content.AddChild(_statsRow);
        string[] titles = ["NÍVEL", "RESET", "PODER"];
        for (int i = 0; i < titles.Length; i++)
        {
            var group = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            group.AddThemeConstantOverride("separation", 2);
            _statsRow.AddChild(group);
            var caption = new Label { Text = titles[i], HorizontalAlignment = HorizontalAlignment.Center };
            ModalArt.Text(caption, ModalArt.Blue, 16);
            group.AddChild(caption);
            var value = new Label { HorizontalAlignment = HorizontalAlignment.Center };
            ModalArt.Text(value, Colors.White, 23);
            group.AddChild(value);
            _stats[i] = value;
        }
        return panel;
    }

    public void Initialize(CharacterSelectionManager manager) => _manager = manager;

    public Task ActivateAsync(CancellationToken cancellationToken = default)
    {
        _name.Clear();
        Populate([]);
        return RefreshAsync(cancellationToken);
    }

    private async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (_manager is null || _busy) return;
        SetBusy(true, "Carregando personagens...");
        try
        {
            Guid? previous = _roster.GetChildCount() > 0 ? _manager.SelectedCharacter?.Id : null;
            var characters = await _manager.RefreshAsync(cancellationToken);
            if (previous is { } id && characters.Any(c => c.Id == id))
                _manager.Select(id);
            Populate(characters);
            _status.Text = "";
            if (characters.Count == 0)
                _name.CallDeferred(Control.MethodName.GrabFocus);
        }
        catch (Exception exception) when (
            exception is ApiRequestException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            _status.Text = AuthErrorMessages.From(exception);
        }
        finally { SetBusy(false); }
    }

    private async Task CreateAsync()
    {
        if (_manager is null || _busy || !_creation.IsVisibleInTree()) return;
        string name = _name.Text.Trim();
        if (name.Length is < 3 or > 20)
        {
            _status.Text = "O nome deve ter entre 3 e 20 caracteres.";
            _name.GrabFocus();
            return;
        }
        SetBusy(true, "Criando personagem...");
        try
        {
            await _manager.CreateAsync(name);
            _name.Clear();
            Populate(_manager.Characters);
            _status.Text = "";
        }
        catch (Exception exception) { _status.Text = AuthErrorMessages.From(exception); }
        finally { SetBusy(false); }
    }

    private async Task EnterAsync()
    {
        if (_manager?.SelectedCharacter is null || _busy || _roster.GetChildCount() == 0) return;
        SetBusy(true, "Criando sessão de jogo...");
        try
        {
            var session = await _manager.CreateGameSessionAsync();
            SessionCreated?.Invoke(session);
        }
        catch (Exception exception)
        {
            _status.Text = AuthErrorMessages.From(exception);
            SetBusy(false);
        }
    }

    private void Populate(IReadOnlyList<CharacterApiResponse> characters)
    {
        foreach (Node child in _roster.GetChildren())
        {
            _roster.RemoveChild(child);
            child.QueueFree();
        }

        _creation.Visible = characters.Count < AccountLimit;
        bool first = characters.Count == 0;
        _creation.SizeFlagsVertical = first ? SizeFlags.ExpandFill : SizeFlags.Fill;
        _scroll.Visible = !first;
        _counter.Text = characters.Count switch
        {
            0 => "",
            1 => "1 personagem",
            _ => $"{characters.Count} personagens"
        };
        _creationTitle.Text = first ? "Crie seu primeiro personagem" : "Novo personagem";
        _creationTitle.HorizontalAlignment = first ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _nameHint.Visible = first;
        _name.PlaceholderText = first ? "Nome do personagem" : "Nome do novo personagem";
        _statsRow.Visible = _enter.Visible = !first;
        ModalArt.ButtonStyle(_create, !first);
        foreach (var character in characters)
        {
            Texture2D portrait = Portrait(character.ActiveCharacterId);
            string fighterName = GetActiveCharacterName(character.ActiveCharacterId);
            var card = new Button
            {
                ToggleMode = true, CustomMinimumSize = new Vector2(0, characters.Count == AccountLimit ? 80 : 96),
                MouseDefaultCursorShape = CursorShape.PointingHand,
                AccessibilityName = $"{character.Name}, {fighterName}, nível {character.Level}"
            };
            card.AddThemeStyleboxOverride("normal", ModalArt.Box(Ink, new Color("37527c"), 8));
            card.AddThemeStyleboxOverride("hover", ModalArt.Box(Steel, ModalArt.Blue, 8));
            var selected = ModalArt.Box(new Color("45242b"), Gold, 8, 4);
            card.AddThemeStyleboxOverride("pressed", selected);
            card.AddThemeStyleboxOverride("hover_pressed", selected);
            card.AddThemeStyleboxOverride("focus", ModalArt.Box(Colors.Transparent, Paper, 0, 2));
            card.Pressed += () =>
            {
                if (_busy || _manager?.Select(character.Id) != true) return;
                ShowCharacter(character);
                _status.Text = "";
            };
            card.TooltipText = character.Name;
            card.Draw += () => DrawCard(card, character, portrait, fighterName);
            _roster.AddChild(card);
        }
        ShowCharacter(characters.Count == 0 ? null : _manager?.SelectedCharacter);
    }

    private static Texture2D Portrait(string id) =>
        id == CharacterRegistry.DefaultCharacterId ? Icon(Face)
            : CharacterRegistry.TryGet(id, out var fighter) ? FighterPortrait.Load(fighter) : Icon(Sphere);

    private static void DrawCard(Button card, CharacterApiResponse character, Texture2D portrait, string fighterName)
    {
        bool selected = card.ButtonPressed;
        Color color = selected ? Gold : Paper;
        float width = card.Size.X;
        if (selected)
            Slash(card, 5, 7, 13, card.Size.Y - 14, 9, Orange);
        float h = card.Size.Y;
        card.DrawTextureRect(portrait, new Rect2(20, 5, h - 10, h - 10), false);
        int fontSize = 26;
        float available = width - 255;
        while (fontSize > 16 && Bold.GetStringSize(character.Name, fontSize: fontSize).X > available)
            fontSize--;
        card.DrawString(Bold, new Vector2(120, h / 2 - 7), character.Name,
            HorizontalAlignment.Left, available, fontSize, color);
        card.DrawString(Bold, new Vector2(120, h / 2 + 24), fighterName,
            HorizontalAlignment.Left, available, 18, ModalArt.Blue);
        Badge(card, new Rect2(width - 132, h / 2 - 20, 115, 40), $"Nv. {character.Level}", 19, selected);
    }

    private void ShowCharacter(CharacterApiResponse? selected)
    {
        for (int i = 0; i < _roster.GetChildCount(); i++)
        {
            bool active = selected != null && _manager?.Characters[i].Id == selected.Id;
            _roster.GetChild<Button>(i).SetPressedNoSignal(active);
        }

        _nickname.Text = selected?.Name ?? CharacterRegistry.Default.Name;
        _nickname.TooltipText = _nickname.Text;
        int size = 34;
        while (size > 20 && Display.GetStringSize(_nickname.Text, fontSize: size).X > 463)
            size--;
        _nickname.AddThemeFontSizeOverride("font_size", size);
        string id = selected?.ActiveCharacterId ?? CharacterRegistry.DefaultCharacterId;
        _portrait.Texture = Portrait(id);
        _fighter.Text = selected == null ? "Lutador inicial" : GetActiveCharacterName(id);
        _region.Text = DragonRadar.Location(selected?.MapId ?? WorldMaps.KameHouse);
        _stats[0].Text = selected?.Level.ToString() ?? "—";
        _stats[1].Text = selected?.Reset.ToString("N0", Portuguese) ?? "—";
        _stats[2].Text = selected?.BaseBattlePower.ToString("N0", Portuguese) ?? "—";
        _enter.Disabled = _busy || selected == null;
    }

    private static string GetActiveCharacterName(string activeCharacterId) =>
        CharacterRegistry.TryGet(activeCharacterId, out CharacterDefinition definition)
            ? definition.Name : activeCharacterId;

    public void ResumeSelection()
    {
        _status.Text = "";
        SetBusy(false);
    }

    private void SetBusy(bool busy, string message = "")
    {
        _busy = busy;
        foreach (Button card in _roster.GetChildren())
            card.Disabled = busy;
        _refresh.Disabled = _create.Disabled = _logout.Disabled = busy;
        _name.Editable = !busy;
        _enter.Disabled = busy || _roster.GetChildCount() == 0 || _manager?.SelectedCharacter is null;
        if (message.Length > 0) _status.Text = message;
    }
}
