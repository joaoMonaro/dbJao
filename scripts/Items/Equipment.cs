using System;
using System.Collections.Generic;

public enum GearAction { Talk, OpenBag, Buy, Equip, Remove }

public enum GearStat { Attack, Defense, MaxHealth, KiAttack }

public sealed record GearItem(int Id, string Name, int Price, GearStat Stat, int Percent, string AttributeName)
{
    public string Bonus => $"+{Percent}% {AttributeName}";
}

// Item ids are stable slot numbers in the save format, not client-supplied prices or stats.
public sealed record InventoryState(long Zeni = 100, int OwnedItems = 0, int EquippedItems = 0, long Revision = 0)
{
    public static readonly IReadOnlyList<GearItem> Catalog = Array.AsReadOnly<GearItem>(
    [
        new(0, "Luvas de treino", 80, GearStat.Attack, 10, "ataque físico"),
        new(1, "Gi da Tartaruga", 140, GearStat.Defense, 10, "defesa"),
        new(2, "Botas de viagem", 110, GearStat.MaxHealth, 20, "vida máxima"),
    ]);

    public bool IsValid => Zeni >= 0 && Revision >= 0 && OwnedItems is >= 0 and <= 7
        && (EquippedItems & ~OwnedItems) == 0;

    public bool Owns(GearItem item) => (OwnedItems & (1 << item.Id)) != 0;
    public bool Wears(GearItem item) => (EquippedItems & (1 << item.Id)) != 0;

    public InventoryState Earn(long amount) =>
        amount <= 0 || Revision == long.MaxValue ? this : this with
        {
            Zeni = Zeni > long.MaxValue - amount ? long.MaxValue : Zeni + amount,
            Revision = Revision + 1,
        };

    public bool TryChange(GearAction action, int id, long revision, bool nearKame,
        out InventoryState next, out string message)
    {
        next = this;
        message = "Pedido inválido.";
        if (id < 0 || id >= Catalog.Count || !IsValid || Revision == long.MaxValue)
            return false;

        if (revision != Revision)
        {
            message = "A mochila mudou. Confira os itens e tente de novo.";
            return false;
        }

        GearItem item = Catalog[id];
        int slot = 1 << id;
        switch (action)
        {
            case GearAction.Buy:
                if (!nearKame)
                {
                    message = "Fale com o Mestre Kame na ilha.";
                    return false;
                }
                if (Owns(item))
                {
                    message = "Você já tem essa peça.";
                    return false;
                }
                if (Zeni < item.Price)
                {
                    message = $"Faltam {item.Price - Zeni} Zeni.";
                    return false;
                }
                next = this with { Zeni = Zeni - item.Price, OwnedItems = OwnedItems | slot };
                message = "Compra concluída. Equipe a peça para ativar o bônus.";
                break;
            case GearAction.Equip when Owns(item) && !Wears(item):
                next = this with { EquippedItems = EquippedItems | slot };
                message = "Equipamento ativo em todos os lutadores.";
                break;
            case GearAction.Remove when Wears(item):
                next = this with { EquippedItems = EquippedItems & ~slot };
                message = "Peça guardada na mochila.";
                break;
            default:
                return false;
        }
        next = next with { Revision = Revision + 1 };
        return true;
    }

    public static GearItem? EquippedFor(int slots, GearStat stat)
    {
        foreach (var item in Catalog)
            if (item.Stat == stat && (slots & (1 << item.Id)) != 0)
                return item;
        return null;
    }

    public static CombatStats Apply(CombatStats stats, int slots) => stats with
    {
        Attack = Boost(stats.Attack, EquippedFor(slots, GearStat.Attack)),
        Defense = Boost(stats.Defense, EquippedFor(slots, GearStat.Defense)),
        MaxHealth = Boost(stats.MaxHealth, EquippedFor(slots, GearStat.MaxHealth)),
        KiAttack = Boost(stats.KiAttack, EquippedFor(slots, GearStat.KiAttack))
    };

    private static long Boost(long value, GearItem? item) => item is null ? value :
        (long)Math.Min(long.MaxValue, decimal.Floor(value * (100m + item.Percent) / 100m));
}
