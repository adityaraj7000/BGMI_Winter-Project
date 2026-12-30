using Unity.Netcode;
using UnityEngine;

public class LobbyUI : MonoBehaviour
{
    private void OnGUI()
    {
        NetworkManager network = NetworkManager.Singleton;
        LobbyManager lobby = LobbyManager.Instance;
        if (network == null || lobby == null) return;

        if (network.IsListening && lobby.IsSpawned) DrawScoreline(lobby);

        GUILayout.BeginArea(new Rect(10, 10, 240, 360), GUI.skin.box);

        if (!network.IsListening)
        {
            if (GUILayout.Button("Host")) network.StartHost();
            if (GUILayout.Button("Client")) network.StartClient();
        }
        else if (lobby.IsSpawned)
        {
            GUILayout.Label(lobby.Playing.Value ? "Match in progress" : "Lobby");

            DrawTeam(lobby, 0, "Team A");
            DrawTeam(lobby, 1, "Team B");
            DrawTeam(lobby, -1, "No team yet");

            if (!lobby.Playing.Value)
            {
                if (GUILayout.Button("Join Team A")) lobby.SelectTeamRpc(0);
                if (GUILayout.Button("Join Team B")) lobby.SelectTeamRpc(1);
                if (network.IsHost && GUILayout.Button("Start Match")) lobby.StartMatchRpc();
            }
        }

        GUILayout.EndArea();
    }

    private static void DrawScoreline(LobbyManager lobby)
    {
        var style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        var area = new Rect(Screen.width / 2f - 160, 10, 320, 44);
        GUI.Box(area, $"TEAM A   {lobby.ScoreA.Value} - {lobby.ScoreB.Value}   TEAM B", style);

        if (lobby.Winner.Value >= 0)
        {
            area.y += 50;
            GUI.Box(area, $"Team {(lobby.Winner.Value == 0 ? "A" : "B")} wins!", style);
        }
    }

    private static void DrawTeam(LobbyManager lobby, int team, string title)
    {
        GUILayout.Label(title);
        foreach (LobbyEntry entry in lobby.Roster)
        {
            if (entry.Team != team) continue;
            string you = entry.ClientId == NetworkManager.Singleton.LocalClientId ? " (you)" : "";
            GUILayout.Label($"   Player {entry.ClientId}{you}");
        }
    }
}