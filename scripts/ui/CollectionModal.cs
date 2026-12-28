using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class CollectionModal : ColorRect
{
    private sealed record Entry(string Id, string Name, string Region, string Story);

    private static readonly Entry[] Roster =
    [
        new(CharacterRegistry.DefaultCharacterId, "Goku", "Monte Paozu", "Criado pelo vovô Gohan, saiu de casa com seu bastão e a esfera de quatro estrelas."),
        new(StageIds.BearThief, "Bear Thief", "Estrada", "Um ladrão enorme com uma espada à altura. Foi um dos primeiros a cruzar o caminho de Goku e Bulma."),
        new(StageIds.Oolong, "Oolong", "Vila de Oolong", "Pode assumir quase qualquer forma, mas depois de cinco minutos precisa descansar."),
        new("yamcha", "Yamcha", "Deserto", "O parceiro de Pual domina o Punho do Lobo. Encarar a Bulma é que dá medo nele."),
        new("monster_carrot", "Monster Carrot", "Gangue dos Coelhos", "O chefe da gangue usa luvas por um bom motivo. Um toque de suas mãos transforma gente em cenoura."),
        new("pilaf", "Imperador Pilaf", "Castelo de Pilaf", "Com Mai e Shu ao seu lado, sonha em reunir as sete esferas e dominar o mundo."),
        new("kame", "Mestre Kame", "Ilha Kame", "O criador do Kamehameha leva uma vida tranquila na ilha. Até chegar a hora do treino."),
        new("bulma", "Bulma", "Corporação Cápsula", "Inventei o Radar do Dragão pra procurar as esferas. Agora também acompanho sua coleção!")
    ];

    private Player? _hero;
    private readonly HashSet<string> _owned = new();
    private readonly Label _count = TextLabel(27, "ffc65b");
    private readonly Label _name = TextLabel(35, "ffffff");
    private readonly Label _place = TextLabel(19, "74dedd");
    private readonly Label _story = TextLabel(21, "d1e1f5");
    private readonly Label _state = TextLabel(20, "ffffff");
    private readonly TextureRect _portrait = Portrait(262);
    private readonly GridContainer _grid = new() { Columns = 4 };
    private readonly Button[] _filters = new Button[3];
    private readonly List<(int Index, Button Card)> _shown = new();
    private Texture2D _atlas = null!;

    public override void _Ready()
    {
        Hide();
        Color = new Color("041027d6");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = new Theme { DefaultFont = GD.Load<Font>("res://scenes/ui/InterfaceBold.tres") };
        _atlas = GD.Load<Texture2D>("res://assets/collection/classic.png");
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Box("101e35", "456381", 30));
        center.AddChild(panel);
        var layout = new VBoxContainer();
        panel.AddChild(layout);
        layout.AddThemeConstantOverride("separation", 22);
        var header = new HBoxContainer();
        layout.AddChild(header);
        header.AddThemeConstantOverride("separation", 30);
        var title = TextLabel(36, "ffffff");
        title.Text = "Coleção de personagens";
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(title);
        header.AddChild(_count);
        var close = ActionButton("Fechar   [Esc]");
        close.Pressed += Close;
        header.AddChild(close);

        var body = new HBoxContainer();
        layout.AddChild(body);
        body.AddThemeConstantOverride("separation", 24);
        var gallery = new VBoxContainer();
        body.AddChild(gallery);
        gallery.AddThemeConstantOverride("separation", 18);
        var tabs = new HBoxContainer();
        gallery.AddChild(tabs);
        string[] labels = ["Todos", "Coletados", "A coletar"];
        for (int i = 0; i < labels.Length; i++)
        {
            int filter = i;
            var tab = ActionButton(labels[i]);
            tab.Pressed += () => Filter(filter);
            tabs.AddChild(tab);
            _filters[i] = tab;
        }
        gallery.AddChild(_grid);
        _grid.AddThemeConstantOverride("h_separation", 12);
        _grid.AddThemeConstantOverride("v_separation", 12);
        var detail = new PanelContainer { CustomMinimumSize = new Vector2(366, 525) };
        detail.AddThemeStyleboxOverride("panel", Box("192e4a", "345376", 22));
        body.AddChild(detail);
        var info = new VBoxContainer();
        detail.AddChild(info);
        info.AddThemeConstantOverride("separation", 9);
        info.AddChild(_place);
        info.AddChild(_portrait);
        info.AddChild(_name);
        _story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _story.SizeFlagsVertical = SizeFlags.ExpandFill;
        info.AddChild(_story);
        info.AddChild(_state);
    }

    public void Bind(Player? hero)
    {
        if (IsInstanceValid(_hero))
        {
            _hero!.CollectionReceived -= Present;
            Close();
        }
        _hero = hero;
        if (hero != null)
            hero.CollectionReceived += Present;
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_hero) || !_hero!.IsInsideTree())
            return;
        if (Visible && !_hero.CanTalkTo("Bulma"))
            Close();
        if (GetTree().CurrentScene?.GetNodeOrNull<Label>("Bulma/Prompt") is { } hint)
        {
            hint.GetParent<Node2D>().Visible = _hero.MapId == WorldMaps.KameHouse;
            string text = _hero.CanTalkTo("Bulma") ? "[E] Conversar" : "Coleção de personagens";
            if (hint.Text != text)
                hint.Text = text;
        }
    }

    public bool Handle(InputEvent input)
    {
        if (Visible)
        {
            if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
                Close();
            return true;
        }
        if (!IsInstanceValid(_hero) || !_hero!.CanTalkTo("Bulma"))
            return false;
        bool talk = input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.E };
        bool click = input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
            && GetTree().CurrentScene.GetNodeOrNull<Node2D>("Bulma") is { } bulma
            && new Rect2(-65, -175, 130, 245).HasPoint(bulma.GetLocalMousePosition());
        if (!talk && !click)
            return false;
        _hero.TalkToBulma();
        return true;
    }

    private void Close()
    {
        if (Visible && IsInstanceValid(_hero))
            _hero!.InventoryOpen = false;
        Hide();
    }

    private void Present(string[] ids)
    {
        if (!IsInstanceValid(_hero) || !_hero!.CanTalkTo("Bulma") || _hero.InventoryOpen)
            return;
        _owned.Clear();
        _owned.UnionWith(ids);
        _hero.InventoryOpen = true;
        _count.Text = $"{Roster.Count(Owned)} / {Roster.Length} coletados";
        Filter(0);
        Show();
    }

    private bool Owned(Entry entry) => _owned.Contains(entry.Id);

    private void Filter(int filter)
    {
        for (int i = 0; i < _filters.Length; i++)
            _filters[i].AddThemeStyleboxOverride("normal", i == filter
                ? Box("126963", "62e1cf", 12) : Box("223956", "334e70", 12));

        foreach (Node child in _grid.GetChildren())
        {
            _grid.RemoveChild(child);
            child.QueueFree();
        }
        _shown.Clear();
        for (int i = 0; i < Roster.Length; i++)
        {
            bool owned = Owned(Roster[i]);
            if ((filter == 1 && !owned) || (filter == 2 && owned))
                continue;
            int index = i;
            var card = new Button { CustomMinimumSize = new Vector2(200, 225) };
            card.Pressed += () => Select(index);
            _grid.AddChild(card);
            _shown.Add((index, card));
            var stack = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            card.AddChild(stack);
            stack.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 10);
            var icon = Portrait(132);
            icon.Texture = Art(i);
            if (!owned)
                icon.Modulate = new Color("a5b5cb");
            stack.AddChild(icon);
            var name = TextLabel(20, "ffffff");
            name.Text = Roster[i].Name;
            name.HorizontalAlignment = HorizontalAlignment.Center;
            stack.AddChild(name);
            var status = TextLabel(16, owned ? "67e6c9" : "bdcbe0");
            status.Text = owned ? "COLETADO" : "A COLETAR";
            status.HorizontalAlignment = HorizontalAlignment.Center;
            stack.AddChild(status);
        }
        if (_shown.Count == 0)
        {
            var empty = TextLabel(23, "bad3e9");
            empty.Text = filter == 1 ? "Sua coleção está vazia." : "Coleção completa!";
            _grid.AddChild(empty);
        }
        Select(_shown.Count == 0 ? 0 : _shown[0].Index);
    }

    private void Select(int index)
    {
        foreach (var (id, card) in _shown)
            card.AddThemeStyleboxOverride("normal", id == index
                ? Box("314661", "ffc65b", 6) : Box("1c304c", "344f6e", 6));
        var entry = Roster[index];
        _portrait.Texture = Art(index);
        _name.Text = entry.Name;
        _place.Text = entry.Region.ToUpperInvariant();
        _story.Text = entry.Story;
        _state.Text = Owned(entry) ? "Na sua coleção" : "Ainda não coletado";
        _state.AddThemeColorOverride("font_color", new Color(Owned(entry) ? "67e6c9" : "ffcd60"));
    }

    private AtlasTexture Art(int id) => new()
    {
        Atlas = _atlas,
        Region = new Rect2(id % 3 * 418, id / 3 * 418, 418, 418),
        FilterClip = true
    };

    private static TextureRect Portrait(int size) => new()
    {
        CustomMinimumSize = new Vector2(0, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = MouseFilterEnum.Ignore
    };

    private static Label TextLabel(int size, string color)
    {
        var label = new Label { MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }

    private static Button ActionButton(string text)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(158, 48) };
        button.AddThemeFontSizeOverride("font_size", 19);
        button.AddThemeStyleboxOverride("normal", Box("253d5a", "395574", 12));
        button.AddThemeStyleboxOverride("hover", Box("345372", "94def4", 12));
        return button;
    }

    private static StyleBoxFlat Box(string fill, string line, int margin)
    {
        var box = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(line) };
        box.SetCornerRadiusAll(14);
        box.SetBorderWidthAll(2);
        box.SetContentMarginAll(margin);
        return box;
    }
}
