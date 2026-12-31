using Godot;
using System;

public partial class Player
{
    [Signal] public delegate void InventoryReplyEventHandler(int action, string message, bool success);

    private const float TalkDistance = 155f;
    private const ulong ShopRequestInterval = 160;
    private string _equippedSignature = InventoryState.EmptySignature;
    private bool _talkingToKame;
    private ulong _nextShopRequest;
    private bool _savingEquipment;

    public InventoryState Inventory { get; private set; } = new();
    public bool InventoryOpen { get; set; }

    // Other players need only the equipped definition ids for combat stats.
    // Bag contents, item instance ids and Zeni are private to the owner.
    [Export]
    public string EquippedSignature
    {
        get => _equippedSignature;
        private set
        {
            string normalized = string.IsNullOrEmpty(value) ? InventoryState.EmptySignature : value;
            if (_equippedSignature == normalized)
                return;
            _equippedSignature = normalized;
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
        EquippedSignature = state.EquippedSignature;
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

    public void SendGearRequest(GearAction action, string targetId = "")
    {
        if (NetworkManager.RunningAsServer || OwnerPeerId != Multiplayer.GetUniqueId())
            return;
        RpcId(NetworkConstants.ServerPeerId, MethodName.RequestGear,
            (int)action, targetId ?? string.Empty, Inventory.Revision);
    }

    public void SendPickupRequest(Guid itemInstanceId)
    {
        if (NetworkManager.RunningAsServer || OwnerPeerId != Multiplayer.GetUniqueId()
            || itemInstanceId == Guid.Empty)
            return;
        RpcId(NetworkConstants.ServerPeerId, MethodName.RequestPickupItem, itemInstanceId.ToString("N"));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void RequestGear(int actionCode, string targetId, long revision)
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
            ReplyGear(sender, actionCode,
                _savingEquipment || _savingFighter ? "Salvando a mochila…" : "Aguarde o renascimento.",
                false);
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
            ReplyGear(sender, actionCode, string.Empty, true);
            return;
        }

        InventoryState previous = Inventory;
        ItemInstance? dropped = null;
        string message;
        bool ok = false;

        if (action == GearAction.Buy)
        {
            ok = TryBuyGear(targetId, revision, out message);
        }
        else if (Guid.TryParse(targetId, out Guid instanceId))
        {
            ok = action switch
            {
                GearAction.Equip => TryEquipGear(instanceId, revision, out message),
                GearAction.Remove => TryUnequipGear(instanceId, revision, out message),
                GearAction.Drop => TryDropGear(instanceId, revision, out dropped, out message),
                _ => InvalidGearMessage(out message)
            };
        }
        else
        {
            message = "Item inválido.";
        }

        if (!ok)
        {
            ReplyGear(sender, actionCode, message, false);
            return;
        }

        _savingEquipment = true;
        bool saved = GetTree().CurrentScene is NetworkManager manager
            && TryCaptureAuthenticatedState(out AuthenticatedPlayerState? snapshot)
            && snapshot is not null
            && await manager.SavePlayerSnapshotAsync(snapshot);
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
            return;
        _savingEquipment = false;

        if (!saved)
        {
            SetInventory(previous);
            ReplyGear(sender, actionCode, "Não foi possível salvar a alteração. Tente novamente.", false);
            return;
        }

        if (action == GearAction.Drop && dropped is not null
            && GetTree().CurrentScene is NetworkManager dropManager)
        {
            Vector2 dropOffset = FacingDirection.LimitLength(1.0f) * 34.0f;
            dropManager.SpawnWorldItem(dropped, MapId, GlobalPosition + dropOffset);
        }

        ReplyGear(sender, actionCode, message, true);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void RequestPickupItem(string itemInstanceIdText)
    {
        if (!TryValidateSender(out int sender, "coleta de item"))
            return;

        ulong now = Time.GetTicksMsec();
        if (now < _nextShopRequest)
        {
            ReplyGear(sender, (int)GearAction.OpenBag, "Aguarde um instante.", false);
            return;
        }
        _nextShopRequest = now + ShopRequestInterval;

        if (!CanAct || _savingEquipment || _savingFighter)
        {
            ReplyGear(sender, (int)GearAction.OpenBag, "Aguarde a ação atual.", false);
            return;
        }

        if (!Guid.TryParse(itemInstanceIdText, out Guid itemId)
            || GetTree().CurrentScene is not NetworkManager manager
            || manager.FindWorldItem(itemId) is not { } worldItem
            || !GodotObject.IsInstanceValid(worldItem))
        {
            ReplyGear(sender, (int)GearAction.OpenBag, "Item não encontrado no chão.", false);
            return;
        }

        if (worldItem.AreaId != MapId
            || GlobalPosition.DistanceSquaredTo(worldItem.GlobalPosition)
                > WorldItem.PickupDistance * WorldItem.PickupDistance)
        {
            ReplyGear(sender, (int)GearAction.OpenBag, "Chegue mais perto do item para pegar.", false);
            return;
        }

        if (!worldItem.TryBeginClaim())
        {
            ReplyGear(sender, (int)GearAction.OpenBag, "Esse item já foi coletado.", false);
            return;
        }

        InventoryState previous = Inventory;
        var item = new ItemInstance(worldItem.ItemInstanceId, worldItem.DefinitionId, worldItem.Quantity);
        if (!Inventory.TryAddItem(item, out InventoryState next, out string message))
        {
            worldItem.CancelClaim();
            ReplyGear(sender, (int)GearAction.OpenBag, message, false);
            return;
        }

        SetInventory(next);
        _savingEquipment = true;
        bool saved = TryCaptureAuthenticatedState(out AuthenticatedPlayerState? snapshot)
            && snapshot is not null
            && await manager.SavePlayerSnapshotAsync(snapshot);
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
        {
            if (GodotObject.IsInstanceValid(worldItem))
                worldItem.CancelClaim();
            return;
        }
        _savingEquipment = false;

        if (!saved)
        {
            SetInventory(previous);
            if (GodotObject.IsInstanceValid(worldItem))
                worldItem.CancelClaim();
            ReplyGear(sender, (int)GearAction.OpenBag, "Falha ao salvar a coleta. Tente novamente.", false);
            return;
        }

        if (GodotObject.IsInstanceValid(worldItem))
            worldItem.CompleteClaim();
        ReplyGear(sender, (int)GearAction.OpenBag, message, true);
    }

    internal bool TryBuyGear(string definitionId, long revision, out string message)
    {
        message = "Ação indisponível.";
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || !CanAct)
            return false;
        if (!Inventory.TryBuy(definitionId, revision, _talkingToKame && NearKame,
                Guid.CreateVersion7(), out InventoryState next, out message))
            return false;
        SetInventory(next);
        return true;
    }

    internal bool TryEquipGear(Guid instanceId, long revision, out string message)
    {
        message = "Ação indisponível.";
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || !CanAct)
            return false;
        if (!Inventory.TryEquip(instanceId, revision, out InventoryState next, out message))
            return false;
        if (!CanSurviveSignatureChange(next.EquippedSignature, out message))
            return false;
        SetInventory(next);
        return true;
    }

    internal bool TryUnequipGear(Guid instanceId, long revision, out string message)
    {
        message = "Ação indisponível.";
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || !CanAct)
            return false;
        if (!Inventory.TryUnequip(instanceId, revision, out InventoryState next, out message))
            return false;
        if (!CanSurviveSignatureChange(next.EquippedSignature, out message))
            return false;
        SetInventory(next);
        return true;
    }

    internal bool TryDropGear(Guid instanceId, long revision, out ItemInstance? dropped, out string message)
    {
        dropped = null;
        message = "Ação indisponível.";
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || !CanAct)
            return false;
        if (!Inventory.TryDrop(instanceId, revision, out InventoryState next, out dropped, out message))
            return false;
        if (!CanSurviveSignatureChange(next.EquippedSignature, out message))
        {
            dropped = null;
            return false;
        }
        SetInventory(next);
        return true;
    }

    internal bool TryPickupWorldItem(WorldItem worldItem, out string message)
    {
        message = "Ação indisponível.";
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || !CanAct
            || !GodotObject.IsInstanceValid(worldItem))
            return false;
        if (worldItem.AreaId != MapId
            || GlobalPosition.DistanceSquaredTo(worldItem.GlobalPosition)
                > WorldItem.PickupDistance * WorldItem.PickupDistance)
        {
            message = "Chegue mais perto do item para pegar.";
            return false;
        }
        if (!worldItem.TryBeginClaim())
        {
            message = "Esse item já foi coletado.";
            return false;
        }
        var item = new ItemInstance(worldItem.ItemInstanceId, worldItem.DefinitionId, worldItem.Quantity);
        if (!Inventory.TryAddItem(item, out InventoryState next, out message))
        {
            worldItem.CancelClaim();
            return false;
        }
        SetInventory(next);
        worldItem.CompleteClaim();
        return true;
    }

    private bool CanSurviveSignatureChange(string nextSignature, out string message)
    {
        message = string.Empty;
        if (nextSignature == EquippedSignature)
            return true;
        CombatStats basic = CombatStatsCalculator.Calculate(BaseBattlePower, ActiveCharacterDefinition);
        if (InventoryState.Apply(basic, nextSignature).MaxHealth <= MaxHealth - CurrentHealth)
        {
            message = "Recupere vida antes de retirar essa peça.";
            return false;
        }
        return true;
    }

    private static bool InvalidGearMessage(out string message)
    {
        message = "Pedido inválido.";
        return false;
    }

    private void ReplyGear(int peer, int action, string message, bool success)
    {
        if (!IsPeerConnected(peer))
            return;
        RpcId(peer, MethodName.ReceiveGear, action, Inventory.Serialize(), message, success);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveGear(int action, string serializedInventory, string message, bool success)
    {
        if (NetworkManager.RunningAsServer || OwnerPeerId != Multiplayer.GetUniqueId())
            return;

        if (InventoryState.TryDeserialize(serializedInventory, out InventoryState state))
            SetInventory(state);
        EmitSignal(SignalName.InventoryReply, action, message, success);
    }
}
