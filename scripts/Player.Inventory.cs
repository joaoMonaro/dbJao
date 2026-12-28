using Godot;
using System;

public partial class Player
{
    [Signal] public delegate void InventoryReplyEventHandler(int action, string message, bool success);

    private const float TalkDistance = 155f;
    private const ulong ShopRequestInterval = 160;
    private int _equippedItems;
    private bool _talkingToKame;
    private ulong _nextShopRequest;
    private bool _savingEquipment;

    public InventoryState Inventory { get; private set; } = new();
    public bool InventoryOpen { get; set; }

    // Other players need the combat modifiers. Balance and purchases go only to the owner.
    [Export]
    public int EquippedItems
    {
        get => _equippedItems;
        private set
        {
            if (_equippedItems == value)
                return;
            _equippedItems = value;
            RecalculateCombatStats();
        }
    }

    public bool NearKame => CanTalkTo("MasterKame");

    internal bool CanTalkTo(string npc) => CanAct && MapId == WorldMaps.KameHouse
        && GetTree().CurrentScene?.GetNodeOrNull<Node2D>(npc) is { } merchant
        && GlobalPosition.DistanceSquaredTo(merchant.GlobalPosition) <= TalkDistance * TalkDistance;

    private void SetInventory(InventoryState state)
    {
        Inventory = state;
        EquippedItems = state.EquippedItems;
    }

    internal void GrantZeni(long amount)
    {
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || amount <= 0)
            return;
        Inventory = Inventory.Earn(amount);
        if (IsPeerConnected(OwnerPeerId))
            RpcId(OwnerPeerId, MethodName.ReceiveZeni, Inventory.Zeni, Inventory.Revision);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveZeni(long balance, long revision)
    {
        if (NetworkManager.RunningAsServer || OwnerPeerId != Multiplayer.GetUniqueId()
            || revision <= Inventory.Revision)
            return;
        Inventory = Inventory with { Zeni = balance, Revision = revision };
        EmitSignal(SignalName.InventoryReply, -1, string.Empty, true);
    }

    public void SendGearRequest(GearAction action, int item = -1)
    {
        if (NetworkManager.RunningAsServer || OwnerPeerId != Multiplayer.GetUniqueId())
            return;
        RpcId(NetworkConstants.ServerPeerId, MethodName.RequestGear, (int)action, item, Inventory.Revision);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void RequestGear(int actionCode, int itemId, long revision)
    {
        if (!TryValidateSender(out int sender, "mochila"))
            return;

        ulong now = Time.GetTicksMsec();
        if (now < _nextShopRequest)
        {
            ReplyGear(sender, actionCode, "Aguarde um instante.", false);
            return;
        }
        GearAction action = (GearAction)actionCode;
        if (action is not (GearAction.OpenBag or GearAction.Talk))
            _nextShopRequest = now + ShopRequestInterval;
        if (!CanAct || _savingEquipment || _savingFighter)
        {
            ReplyGear(sender, actionCode, _savingEquipment || _savingFighter ? "Salvando a mochila…" : "Aguarde o renascimento.", false);
            return;
        }

        if (action is GearAction.Talk or GearAction.OpenBag)
        {
            _talkingToKame = action == GearAction.Talk && NearKame;
            if (action == GearAction.Talk && !_talkingToKame)
            {
                ReplyGear(sender, actionCode, "Chegue mais perto do Mestre Kame.", false);
                return;
            }
            ReplyGear(sender, actionCode, "", true);
            return;
        }

        if (!TryChangeGear(action, itemId, revision, out string message))
        {
            ReplyGear(sender, actionCode, message, false);
            return;
        }

        _savingEquipment = true;
        bool saved = GetTree().CurrentScene is NetworkManager manager
            && TryCaptureAuthenticatedState(out AuthenticatedPlayerState? snapshot)
            && snapshot is not null && await manager.SavePlayerSnapshotAsync(snapshot);
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
            return;
        _savingEquipment = false;
        ReplyGear(sender, actionCode, saved ? message
            : "Alteração em memória. Falha ao salvar. Tente novamente antes de sair.", saved);
    }

    internal bool TryChangeGear(GearAction action, int itemId, long revision, out string message)
    {
        message = "Ação indisponível.";
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || !CanAct)
            return false;
        if (!Inventory.TryChange(action, itemId, revision, _talkingToKame && NearKame,
                out InventoryState next, out message))
            return false;

        // Preserve missing HP on both changes. Refuse a removal that would make the wearer die.
        if (next.EquippedItems != EquippedItems)
        {
            CombatStats basic = CombatStatsCalculator.Calculate(BaseBattlePower, ActiveCharacterDefinition);
            if (InventoryState.Apply(basic, next.EquippedItems).MaxHealth <= MaxHealth - CurrentHealth)
            {
                message = "Recupere vida antes de retirar as botas.";
                return false;
            }
        }
        SetInventory(next);
        return true;
    }

    private void ReplyGear(int peer, int action, string message, bool success)
    {
        if (!IsPeerConnected(peer))
            return;
        RpcId(peer, MethodName.ReceiveGear, action, Inventory.Zeni, Inventory.OwnedItems,
            Inventory.EquippedItems, Inventory.Revision, message, success);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveGear(int action, long zeni, int owned, int worn, long revision,
        string message, bool success)
    {
        if (NetworkManager.RunningAsServer || OwnerPeerId != Multiplayer.GetUniqueId())
            return;

        SetInventory(new(zeni, owned, worn, revision));
        EmitSignal(SignalName.InventoryReply, action, message, success);
    }
}
