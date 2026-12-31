using Godot;
using System;

public partial class Player
{
    [Signal] public delegate void CollectionReceivedEventHandler(string[] collected);

    private string[] _collectedFighters = [CharacterRegistry.DefaultCharacterId];
    private ulong _nextCollectionRequest;
    private bool _savingFighter;
    private bool _browsingCollection;

    [Signal] public delegate void FighterSelectionReplyEventHandler(string message);

    public CombatStats PreviewStats(CharacterDefinition fighter) =>
        InventoryState.Apply(CombatStatsCalculator.Calculate(BaseBattlePower, fighter), EquippedSignature);

    public void ChooseFighter(string id)
    {
        if (!NetworkManager.RunningAsServer && OwnerPeerId == Multiplayer.GetUniqueId())
            RpcId(NetworkConstants.ServerPeerId, MethodName.RequestFighter, id);
    }

    internal bool TrySelectFighter(string id, out string message)
    {
        message = "Aproxime-se da Bulma para trocar.";
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || !CanTalkTo("Bulma"))
            return false;
        if (!CharacterRegistry.TryGet(id, out var fighter) || !Array.Exists(_collectedFighters, owned => owned == fighter.Id))
        {
            message = "Você ainda não coletou esse lutador.";
            return false;
        }
        if (IsAttacking || IsAutoHunting || _savingEquipment || _savingFighter)
        {
            message = "Aguarde o fim da ação atual.";
            return false;
        }
        if (PreviewStats(fighter).MaxHealth <= MaxHealth - CurrentHealth)
        {
            message = "Recupere vida antes de trocar.";
            return false;
        }

        ActiveCharacterId = fighter.Id;
        message = $"{fighter.Name} em campo";
        return true;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void RequestFighter(string id)
    {
        if (!TryValidateSender(out int sender, "troca de lutador"))
            return;
        string message = "Converse com a Bulma novamente.";
        if (_browsingCollection && TrySelectFighter(id, out message))
        {
            _savingFighter = true;
            bool saved = GetTree().CurrentScene is NetworkManager manager
                && TryCaptureAuthenticatedState(out var snapshot) && snapshot is not null
                && await manager.SavePlayerSnapshotAsync(snapshot);
            if (!IsInstanceValid(this) || !IsInsideTree())
                return;
            _savingFighter = false;
            if (!saved)
                message = "Troca em memória. Falha ao salvar.";
        }
        if (IsPeerConnected(sender))
            RpcId(sender, MethodName.ReceiveFighter, ActiveCharacterId, message);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveFighter(string id, string message)
    {
        if (NetworkManager.RunningAsServer || OwnerPeerId != Multiplayer.GetUniqueId())
            return;
        ActiveCharacterId = id;
        EmitSignal(SignalName.FighterSelectionReply, message);
    }

    public void TalkToBulma()
    {
        if (!NetworkManager.RunningAsServer && OwnerPeerId == Multiplayer.GetUniqueId() && CanTalkTo("Bulma"))
            RpcId(NetworkConstants.ServerPeerId, MethodName.RequestCollection);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestCollection()
    {
        if (!TryValidateSender(out int sender, "coleção") || !CanTalkTo("Bulma"))
            return;

        ulong now = Time.GetTicksMsec();
        if (now < _nextCollectionRequest)
            return;
        _nextCollectionRequest = now + 150;
        _browsingCollection = true;
        RpcId(sender, MethodName.ReceiveCollection, _collectedFighters);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveCollection(string[] collected)
    {
        if (!NetworkManager.RunningAsServer && OwnerPeerId == Multiplayer.GetUniqueId() && CanTalkTo("Bulma"))
            EmitSignal(SignalName.CollectionReceived, collected);
    }
}
