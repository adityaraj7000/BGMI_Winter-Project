using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class MatchManager : NetworkBehaviour
{
    [SerializeField] private int goalsToWin = 3;
    [SerializeField] private float resultSeconds = 4f;
    public NetworkObject player1;
    public NetworkObject player2;
    public NetworkObject ball;

    private readonly NetworkVariable<int> score1 = new NetworkVariable<int>();
    private readonly NetworkVariable<int> score2 = new NetworkVariable<int>();
    private readonly NetworkVariable<int> winner = new NetworkVariable<int>(); // 0 none, 1 or 2

    private Vector3 start1, start2, startBall;
    private Quaternion rot1, rot2;

    private void Awake()
    {
        start1 = player1.transform.position;
        start2 = player2.transform.position;
        startBall = ball.transform.position;
        rot1 = player1.transform.rotation;
        rot2 = player2.transform.rotation;
    }

    public override void OnNetworkSpawn()
    {
        score1.OnValueChanged += OnScoreChanged;
        score2.OnValueChanged += OnScoreChanged;
        winner.OnValueChanged += OnWinnerChanged;
        NetworkHud.Score = $"{score1.Value} - {score2.Value}";

        if (IsServer) NetworkManager.OnClientConnectedCallback += OnClientConnected;
    }

    public override void OnNetworkDespawn()
    {
        score1.OnValueChanged -= OnScoreChanged;
        score2.OnValueChanged -= OnScoreChanged;
        winner.OnValueChanged -= OnWinnerChanged;
        if (IsServer) NetworkManager.OnClientConnectedCallback -= OnClientConnected;
    }

    private void OnClientConnected(ulong clientId)
    {
        if (clientId == NetworkManager.LocalClientId) return;

        if (player2.OwnerClientId == NetworkManager.ServerClientId)
            player2.ChangeOwnership(clientId);
        else
            NetworkManager.DisconnectClient(clientId); // match is full
    }

    // Called by GoalTrigger. Only the server decides goals.
    public void ScoreGoal(PlayerSide scorer)
    {
        if (!IsServer || winner.Value != 0 || NetworkManager.ConnectedClientsIds.Count < 2) return;

        NetworkVariable<int> score = scorer == PlayerSide.Player1 ? score1 : score2;
        score.Value++;
        ResetPositions();

        if (score.Value >= goalsToWin)
        {
            winner.Value = scorer == PlayerSide.Player1 ? 1 : 2;
            StartCoroutine(EndMatch());
        }
    }

    private void ResetPositions()
    {
        Teleport(player1, start1, rot1);
        Teleport(player2, start2, rot2);
        Teleport(ball, startBall, Quaternion.identity);
    }

    private static void Teleport(NetworkObject target, Vector3 position, Quaternion rotation)
    {
        Rigidbody body = target.GetComponent<Rigidbody>();
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = position;
        body.rotation = rotation;
        target.GetComponent<NetworkTransform>().Teleport(position, rotation, target.transform.localScale);
    }

    private IEnumerator EndMatch()
    {
        // Freeze the ball, and give both screens time to show the result.
        ball.GetComponent<Rigidbody>().isKinematic = true;
        yield return new WaitForSeconds(resultSeconds);
        NetworkManager.Shutdown();
    }

    private void OnScoreChanged(int previous, int current) =>
        NetworkHud.Score = $"{score1.Value} - {score2.Value}";

    private void OnWinnerChanged(int previous, int current)
    {
        if (current == 0) return;
        bool iWon = (current == 1) == IsServer;
        NetworkHud.Result = iWon ? "Game Won!" : $"Game Lost. Player{current} wins.";
    }
}
