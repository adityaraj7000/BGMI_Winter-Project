using Unity.Netcode;
using UnityEngine;

// Plain MonoBehaviour so the result stays on screen after the session shuts down.
public class NetworkHud : MonoBehaviour
{
    public static string Score = "0 - 0";
    public static string Result = "";

    private void Awake()
    {
        Score = "0 - 0";
        Result = "";
    }

    private void OnGUI()
    {
        NetworkManager network = NetworkManager.Singleton;
        if (network == null) return;

        GUILayout.BeginArea(new Rect(Screen.width / 2f - 110, 10, 220, 160), GUI.skin.box);
        GUILayout.Label($"Player1  {Score}  Player2");

        if (Result != "")
        {
            GUILayout.Label(Result);
        }
        else if (!network.IsListening)
        {
            if (GUILayout.Button("Host")) network.StartHost();
            if (GUILayout.Button("Client")) network.StartClient();
        }
        else
        {
            GUILayout.Label(network.IsHost ? "You are Player1 (Host)" : "You are Player2 (Client)");
        }

        GUILayout.EndArea();
    }
}
