using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerMovement), typeof(PlayerKick))]
public class FootballPlayerSync : NetworkBehaviour
{
    private PlayerMovement movement;
    private PlayerKick kick;
    private Vector3 lastSent;

    // Host drives Player1, the remote client drives Player2.
    // (The host technically owns Player2 until a client joins, so IsOwner alone isn't enough.)
    private bool IsLocallyControlled =>
        IsSpawned && IsOwner && (movement.Side == PlayerSide.Player1) == IsServer;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        kick = GetComponent<PlayerKick>();
        SetLocalInput(false);
    }

    public override void OnNetworkSpawn()
    {
        kick.KickRequested += RequestKick;
        Refresh();
    }

    public override void OnNetworkDespawn()
    {
        kick.KickRequested -= RequestKick;
        SetLocalInput(false);
    }

    public override void OnGainedOwnership() => Refresh();
    public override void OnLostOwnership() => Refresh();

    private void Refresh()
    {
        SetLocalInput(IsLocallyControlled);
        lastSent = Vector3.zero;
        if (IsServer) movement.SetMovementInput(Vector3.zero);
    }

    private void SetLocalInput(bool value)
    {
        movement.EnableLocalInput = value;
        kick.EnableLocalInput = value;
    }

    private void LateUpdate()
    {
        // On the host, PlayerMovement applies its input directly.
        if (IsServer || !IsLocallyControlled) return;

        Vector3 input = movement.MovementInput;
        if (input == lastSent) return;

        lastSent = input;
        MoveServerRpc(input);
    }

    private void RequestKick()
    {
        if (IsLocallyControlled) KickServerRpc();
    }

    [ServerRpc]
    private void MoveServerRpc(Vector3 direction) => movement.SetMovementInput(direction);

    [ServerRpc]
    private void KickServerRpc() => kick.TryKick();
}
