using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerMovement), typeof(PlayerKick))]
public class TeamPlayer : NetworkBehaviour
{
    public readonly NetworkVariable<int> Team = new NetworkVariable<int>(-1); // -1 none, 0 A, 1 B

    private PlayerMovement movement;
    private PlayerKick kick;
    private Vector3 lastSent;
    private bool controlling;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        kick = GetComponent<PlayerKick>();
        movement.EnableLocalInput = false;
        kick.EnableLocalInput = false;
        BuildLook();
    }

    // Visual parts only: their colliders are removed so physics is unchanged.
    private void BuildLook()
    {
        Color skin = new Color(0.95f, 0.76f, 0.6f);
        AddPart("Head", new Vector3(0f, 1.3f, 0f), Vector3.one * 0.75f, skin);
        AddPart("Hair", new Vector3(0f, 1.52f, -0.08f), new Vector3(0.78f, 0.45f, 0.78f), Color.black);
        AddPart("LeftEye", new Vector3(-0.15f, 1.35f, 0.35f), Vector3.one * 0.12f, Color.black);
        AddPart("RightEye", new Vector3(0.15f, 1.35f, 0.35f), Vector3.one * 0.12f, Color.black);
    }

    private void AddPart(string partName, Vector3 position, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        part.name = partName;
        DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().material.color = color;
    }

    public override void OnNetworkSpawn()
    {
        kick.SetBall(LobbyManager.Instance.ball.GetComponent<Rigidbody>());
        kick.KickRequested += RequestKick;
        Team.OnValueChanged += OnTeamChanged;
        Tint(Team.Value);
    }

    public override void OnNetworkDespawn()
    {
        kick.KickRequested -= RequestKick;
        Team.OnValueChanged -= OnTeamChanged;
    }

    private void Update()
    {
        // Bots are not player objects, so nobody (not even the host) controls them.
        bool can = IsSpawned && NetworkObject.IsPlayerObject && IsOwner && Team.Value >= 0 && LobbyManager.Instance.Playing.Value;
        if (can == controlling) return; // only on change, or the server would wipe remote input

        controlling = can;
        movement.EnableLocalInput = can;
        kick.EnableLocalInput = can;
        lastSent = Vector3.zero;
    }

    private void LateUpdate()
    {
        if (IsServer || !controlling) return;

        Vector3 input = movement.MovementInput;
        if (input == lastSent) return;
        lastSent = input;
        MoveServerRpc(input);
    }

    private void RequestKick()
    {
        if (controlling) KickServerRpc();
    }

    [ServerRpc]
    private void MoveServerRpc(Vector3 direction)
    {
        if (LobbyManager.Instance.Playing.Value) movement.SetMovementInput(direction);
    }

    [ServerRpc]
    private void KickServerRpc()
    {
        if (LobbyManager.Instance.Playing.Value) kick.TryKick();
    }

    private void OnTeamChanged(int previous, int current) => Tint(current);

    private void Tint(int team)
    {
        Renderer body = GetComponentInChildren<Renderer>();
        if (body != null) body.material.color = team == 0 ? Color.blue : team == 1 ? Color.red : Color.gray;
    }
}