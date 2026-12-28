using System;
using System.Collections.Generic;
using System.Linq;

public static class CharacterRegistry
{
    public const string DefaultCharacterId = "goku";

    public const string PortraitAtlas = "res://assets/collection/classic.png";
    private const string Scene = "res://scenes/Player.tscn";

    // Each form has its own stable id and atlas index. Order here controls the gallery only.
    private static readonly CharacterDefinition[] Roster =
    [
        new(DefaultCharacterId, "Goku", 1.10m, 0.95m, 0.90m, 1.05m,
            Scene, "res://assets/player_hub/goku_portrait.tres", FighterRarity.Common, "Equilibrado", 0,
            "Monte Paozu", "Criado pelo vovô Gohan, saiu de casa com seu bastão e a esfera de quatro estrelas."),
        new("bear_thief", "Bear Thief", 1.35m, 1.15m, 0.40m, 1.50m,
            Scene, PortraitAtlas, FighterRarity.Uncommon, "Tanque físico", 1,
            "Estrada", "Um ladrão enorme com uma espada à altura. Foi um dos primeiros a cruzar o caminho de Goku e Bulma."),
        new("oolong", "Oolong", 0.80m, 0.90m, 0.90m, 1.40m,
            Scene, PortraitAtlas, FighterRarity.Common, "Resistência", 2,
            "Vila de Oolong", "Pode assumir quase qualquer forma, mas depois de cinco minutos precisa descansar."),
        new("yamcha", "Yamcha", 1.75m, 1.00m, 0.95m, 1.10m,
            Scene, PortraitAtlas, FighterRarity.Rare, "Ataque físico", 3,
            "Deserto", "O parceiro de Pual domina o Punho do Lobo. Encarar a Bulma é que dá medo nele."),
        new("monster_carrot", "Monster Carrot", 0.85m, 1.10m, 1.65m, 1.20m,
            Scene, PortraitAtlas, FighterRarity.Rare, "Técnicas de Ki", 4,
            "Gangue dos Coelhos", "O chefe da gangue usa luvas por um bom motivo. Um toque de suas mãos transforma gente em cenoura."),
        new("pilaf", "Imperador Pilaf", 0.90m, 1.50m, 1.60m, 1.20m,
            Scene, PortraitAtlas, FighterRarity.Epic, "Defesa e Ki", 5,
            "Castelo de Pilaf", "Com Mai e Shu ao seu lado, sonha em reunir as sete esferas e dominar o mundo."),
        new("kame", "Mestre Kame", 1.25m, 1.10m, 2.05m, 1.20m,
            Scene, PortraitAtlas, FighterRarity.Legendary, "Mestre do Ki", 6,
            "Ilha Kame", "O criador do Kamehameha leva uma vida tranquila na ilha. Até chegar a hora do treino."),
        new("bulma", "Bulma", 0.65m, 0.90m, 1.80m, 1.05m,
            Scene, PortraitAtlas, FighterRarity.Uncommon, "Especialista em Ki", 7,
            "Corporação Cápsula", "Inventei o Radar do Dragão pra procurar as esferas. Agora também acompanho sua coleção!"),
    ];

    private static readonly IReadOnlyDictionary<string, CharacterDefinition> Definitions =
        Roster.ToDictionary(fighter => fighter.Id, StringComparer.Ordinal);

    public static CharacterDefinition Default => Definitions[DefaultCharacterId];
    public static IReadOnlyList<CharacterDefinition> All { get; } = Array.AsReadOnly(Roster);

    public static bool Contains(string? id) =>
        !string.IsNullOrWhiteSpace(id) && Definitions.ContainsKey(id.Trim());

    public static bool TryGet(string? id, out CharacterDefinition definition)
    {
        if (!string.IsNullOrWhiteSpace(id)
            && Definitions.TryGetValue(id.Trim(), out CharacterDefinition? found))
        {
            definition = found;
            return true;
        }

        definition = null!;
        return false;
    }

    public static CharacterDefinition Get(string id)
    {
        if (TryGet(id, out CharacterDefinition definition))
            return definition;

        throw new KeyNotFoundException($"Personagem configurável não encontrado: '{id}'.");
    }

    public static CharacterDefinition ResolveOrDefault(string? id, out bool usedFallback)
    {
        if (TryGet(id, out CharacterDefinition definition))
        {
            usedFallback = false;
            return definition;
        }

        usedFallback = true;
        return Default;
    }
}
