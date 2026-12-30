using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public struct LobbyEntry : INetworkSerializable, IEquatable<LobbyEntry>
{
    public ulong ClientId;
    public int Team;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref ClientId);
        serializer.SerializeValue(ref Team);
    }

    public bool Equals(LobbyEntry other) => ClientId == other.ClientId && Team == other.Team;
}

public class LobbyManager : NetworkBehaviour
{
    public const int MaxPlayers = 6, MaxPerTeam = 3, GoalsToWin = 3;
    public static LobbyManager Instance;

    public NetworkObject playerPrefab;
    public NetworkObject ball;
    public float spawnHeight = 1f;

    public NetworkList<LobbyEntry> Roster;
    public readonly NetworkVariable<bool> Playing = new NetworkVariable<bool>();
    public readonly NetworkVariable<int> ScoreA = new NetworkVariable<int>();
    public readonly NetworkVariable<int> ScoreB = new NetworkVariable<int>();
    public readonly NetworkVariable<int> Winner = new NetworkVariable<int>(-1);

    private class PlayerInfo
    {
        public ulong ClientId;
        public NetworkObject Player;
        public int Team = -1;
    }

    // Server-side registry, keyed by ClientId.
    private readonly Dictionary<ulong, PlayerInfo> registry = new Dictionary<ulong, PlayerInfo>();
    private readonly List<NetworkObject> bots = new List<NetworkObject>();
    private Vector3 ballStart;

    private void Awake()
    {
        Instance = this;
        Roster = new NetworkList<LobbyEntry>();
        ballStart = ball.transform.position;
    }

    private void Start() => NetworkManager.Singleton.ConnectionApprovalCallback = Approve;

    private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        response.Approved = NetworkManager.Singleton.ConnectedClientsIds.Count < MaxPlayers;
        response.CreatePlayerObject = false; // we spawn players ourselves
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        registry.Clear();
        bots.Clear();
        Roster.Clear();
        Playing.Value = false;
        ScoreA.Value = ScoreB.Value = 0;
        Winner.Value = -1;

        NetworkManager.OnClientConnectedCallback += AddPlayer;
        NetworkManager.OnClientDisconnectCallback += RemovePlayer;
        foreach (ulong id in NetworkManager.ConnectedClientsIds) AddPlayer(id);
    }

    public override void OnNetworkDespawn()
    {
        StopAllCoroutines();
        if (!IsServer) return;
        NetworkManager.OnClientConnectedCallback -= AddPlayer;
        NetworkManager.OnClientDisconnectCallback -= RemovePlayer;
    }

    private void AddPlayer(ulong clientId)
    {
        if (registry.ContainsKey(clientId)) return;

        Vector3 position = new Vector3(-5f + 2f * registry.Count, spawnHeight, -4f);
        NetworkObject player = Instantiate(playerPrefab, position, Quaternion.identity);
        player.SpawnAsPlayerObject(clientId);

        registry[clientId] = new PlayerInfo { ClientId = clientId, Player = player };
        Roster.Add(new LobbyEntry { ClientId = clientId, Team = -1 });
    }

    private void RemovePlayer(ulong clientId)
    {
        if (NetworkManager.ShutdownInProgress || !registry.TryGetValue(clientId, out PlayerInfo info)) return;

        if (info.Player != null)
        {
            Vector3 position = info.Player.transform.position;
            Quaternion rotation = info.Player.transform.rotation;
            info.Player.Despawn();
            if (Playing.Value && info.Team >= 0) SpawnBot(position, rotation, info.Team);
        }

        registry.Remove(clientId);
        for (int i = Roster.Count - 1; i >= 0; i--)
            if (Roster[i].ClientId == clientId) Roster.RemoveAt(i);
    }

    private void SpawnBot(Vector3 position, Quaternion rotation, int team)
    {
        NetworkObject bot = Instantiate(playerPrefab, position, rotation);
        bot.Spawn();
        bot.GetComponent<TeamPlayer>().Team.Value = team;
        bot.GetComponent<Rigidbody>().isKinematic = true; // stationary
        bots.Add(bot);
    }

    [Rpc(SendTo.Server)]
    public void SelectTeamRpc(int team, RpcParams rpc = default)
    {
        if (Playing.Value || team < 0 || team > 1) return;
        if (!registry.TryGetValue(rpc.Receive.SenderClientId, out PlayerInfo info) || info.Team == team) return;
        if (Count(team) >= MaxPerTeam) return;

        info.Team = team;
        info.Player.GetComponent<TeamPlayer>().Team.Value = team;
        for (int i = 0; i < Roster.Count; i++)
            if (Roster[i].ClientId == info.ClientId) Roster[i] = new LobbyEntry { ClientId = info.ClientId, Team = team };
        PlaceTeams();
    }

    [Rpc(SendTo.Server)]
    public void StartMatchRpc(RpcParams rpc = default)
    {
        if (rpc.Receive.SenderClientId != NetworkManager.ServerClientId) return;
        if (Playing.Value || Count(0) == 0 || Count(1) == 0) return;

        ScoreA.Value = ScoreB.Value = 0;
        Winner.Value = -1;
        PlaceTeams();
        ResetBall();
        Playing.Value = true;
    }

    public void ScoreGoal(int team)
    {
        if (!IsServer || !Playing.Value || Winner.Value >= 0) return;

        NetworkVariable<int> score = team == 0 ? ScoreA : ScoreB;
        score.Value++;
        ResetBall();

        if (score.Value >= GoalsToWin)
        {
            Winner.Value = team;
            StartCoroutine(ReturnToLobby());
        }
        else PlaceTeams();
    }

    private IEnumerator ReturnToLobby()
    {
        ball.GetComponent<Rigidbody>().isKinematic = true;
        yield return new WaitForSeconds(4f);

        foreach (NetworkObject bot in bots) bot.Despawn();
        bots.Clear();
        ball.GetComponent<Rigidbody>().isKinematic = false;
        ScoreA.Value = ScoreB.Value = 0;
        Winner.Value = -1;
        Playing.Value = false;
        ResetBall();
        PlaceTeams();
    }

    private int Count(int team)
    {
        int count = 0;
        foreach (PlayerInfo info in registry.Values)
            if (info.Team == team) count++;
        return count;
    }

    // Team A starts on the left, Team B on the right. Bots stay where they are.
    private void PlaceTeams()
    {
        int[] slot = new int[2];
        foreach (PlayerInfo info in registry.Values)
        {
            if (info.Team < 0 || info.Player == null) continue;

            bool left = info.Team == 0;
            Vector3 position = new Vector3(left ? -5f : 5f, spawnHeight, -3f + 3f * slot[info.Team]++);
            info.Player.GetComponent<PlayerMovement>().SetMovementInput(Vector3.zero);
            Teleport(info.Player, position, Quaternion.LookRotation(left ? Vector3.right : Vector3.left));
        }
    }

    private void ResetBall() => Teleport(ball, ballStart, Quaternion.identity);

    private static void Teleport(NetworkObject target, Vector3 position, Quaternion rotation)
    {
        Rigidbody body = target.GetComponent<Rigidbody>();
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        body.position = position;
        body.rotation = rotation;
        target.GetComponent<NetworkTransform>().Teleport(position, rotation, target.transform.localScale);
    }
}
