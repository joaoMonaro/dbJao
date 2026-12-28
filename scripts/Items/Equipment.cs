using System;
using System.Collections.Generic;

public enum GearAction { Talk, OpenBag, Buy, Equip, Remove }

public sealed record GearItem(int Id, string Name, int Price, string Bonus);

// Item ids are stable slot numbers in the save format, not client-supplied prices or stats.
public sealed record InventoryState(long Zeni = 100, int OwnedItems = 0, int EquippedItems = 0, long Revision = 0)
{
    public static readonly IReadOnlyList<GearItem> Catalog = Array.AsReadOnly<GearItem>(
    [
        new(0, "Luvas de treino", 80, "+10% ataque físico"),
        new(1, "Gi da Tartaruga", 140, "+10% defesa"),
        new(2, "Botas de viagem", 110, "+20% vida máxima"),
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

    public static CombatStats Apply(CombatStats stats, int slots) => stats with
    {
        Attack = (slots & 1) != 0 ? Boost(stats.Attack, 10) : stats.Attack,
        Defense = (slots & 2) != 0 ? Boost(stats.Defense, 10) : stats.Defense,
        MaxHealth = (slots & 4) != 0 ? Boost(stats.MaxHealth, 20) : stats.MaxHealth,
    };

    private static long Boost(long value, int percent) =>
        (long)Math.Min(long.MaxValue, decimal.Floor(value * (100m + percent) / 100m));
}
