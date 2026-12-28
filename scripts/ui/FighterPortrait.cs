using Godot;

internal static class FighterPortrait
{
    public static Texture2D Load(CharacterDefinition definition)
    {
        var source = GD.Load<Texture2D>(definition.PortraitTexturePath);
        return definition.PortraitTexturePath == CharacterRegistry.PortraitAtlas
            ? FromAtlas(source, definition.PortraitIndex) : source;
    }

    public static AtlasTexture FromAtlas(Texture2D atlas, int slot) => new()
    {
        Atlas = atlas,
        Region = new Rect2(slot % 3 * 418, slot / 3 * 418, 418, 418),
        FilterClip = true
    };
}
