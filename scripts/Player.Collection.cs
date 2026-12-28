using Godot;

public partial class Player
{
    [Signal] public delegate void CollectionReceivedEventHandler(string[] collected);

    private string[] _collectedFighters = [CharacterRegistry.DefaultCharacterId];
    private ulong _nextCollectionRequest;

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
        RpcId(sender, MethodName.ReceiveCollection, _collectedFighters);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveCollection(string[] collected)
    {
        if (!NetworkManager.RunningAsServer && OwnerPeerId == Multiplayer.GetUniqueId() && CanTalkTo("Bulma"))
            EmitSignal(SignalName.CollectionReceived, collected);
    }
}
