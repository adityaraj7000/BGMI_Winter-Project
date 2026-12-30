using System.Linq;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Assignment2Setup
{
    private const string Source = "Assets/Scenes/FootballAssignment.unity";
    private const string Target = "Assets/Scenes/FootballAssignment2.unity";
    private const string PrefabPath = "Assets/Prefabs/TeamPlayer.prefab";

    [MenuItem("BGMI/Set Up Assignment 2")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Target) != null)
        {
            Debug.LogError("FootballAssignment2 already exists. Delete it first to run setup again.");
            return;
        }
        if (!AssetDatabase.CopyAsset(Source, Target)) { Debug.LogError("Could not copy the scene."); return; }
        var scene = EditorSceneManager.OpenScene(Target);

        GameObject player1 = GameObject.Find("Player1");
        GameObject player2 = GameObject.Find("Player2");
        GameObject ball = GameObject.Find("Ball");
        float height = player1.transform.position.y;

        // Turn Player1 into the player prefab.
        Object.DestroyImmediate(player1.GetComponent<FootballPlayerSync>());
        player1.AddComponent<TeamPlayer>();
        player1.GetComponent<NetworkObject>().DontDestroyWithOwner = true;
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        PrefabUtility.SaveAsPrefabAsset(player1, PrefabPath);
        AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
        Object.DestroyImmediate(player1);
        Object.DestroyImmediate(player2);
        Object.DestroyImmediate(GameObject.Find("MatchManager"));

        NetworkManager manager = Object.FindFirstObjectByType<NetworkManager>();
        Object.DestroyImmediate(manager.GetComponent<NetworkHud>());
        manager.NetworkConfig.ConnectionApproval = true;
        manager.NetworkConfig.PlayerPrefab = null;
        EditorUtility.SetDirty(manager);

        var lobbyObject = new GameObject("LobbyManager");
        lobbyObject.AddComponent<NetworkObject>();
        LobbyManager lobby = lobbyObject.AddComponent<LobbyManager>();
        lobbyObject.AddComponent<LobbyUI>();
        lobby.playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<NetworkObject>();
        lobby.ball = ball.GetComponent<NetworkObject>();
        lobby.spawnHeight = height;

        foreach (GoalTrigger old in Object.FindObjectsByType<GoalTrigger>(FindObjectsSortMode.None))
        {
            TeamGoal goal = old.gameObject.AddComponent<TeamGoal>();
            // Left goal is Team A's, so Team B scores there.
            goal.scoringTeam = old.GetComponent<Collider>().bounds.center.x < 0 ? 1 : 0;
            goal.ball = ball.GetComponent<Rigidbody>();
            Object.DestroyImmediate(old);
        }

        EditorBuildSettings.scenes = EditorBuildSettings.scenes
            .Where(s => s.path != Target)
            .Prepend(new EditorBuildSettingsScene(Target, true)).ToArray();

        // Save, reopen and save again so NetworkObjects get stable IDs.
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        scene = EditorSceneManager.OpenScene(Target);
        foreach (var n in Object.FindObjectsByType<NetworkObject>(FindObjectsSortMode.None))
            EditorUtility.SetDirty(n);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Assignment 2 setup complete.");
    }
}
