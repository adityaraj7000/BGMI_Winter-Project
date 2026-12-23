using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NetworkSetup
{
    private const string ScenePath = "Assets/Scenes/FootballAssignment.unity";

    [MenuItem("BGMI/Set Up Networking")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath);

        GameObject player1 = GameObject.Find("Player1");
        GameObject player2 = GameObject.Find("Player2");
        GameObject ball = GameObject.Find("Ball");

        foreach (var go in new[] { player1, player2, ball })
        {
            Get<NetworkObject>(go).DontDestroyWithOwner = true;
            Get<NetworkTransform>(go);
            Get<NetworkRigidbody>(go);
        }
        Get<FootballPlayerSync>(player1);
        Get<FootballPlayerSync>(player2);

        GameObject managerObject = FindOrCreate("NetworkManager");
        NetworkManager manager = Get<NetworkManager>(managerObject);
        UnityTransport transport = Get<UnityTransport>(managerObject);
        if (manager.NetworkConfig == null) manager.NetworkConfig = new NetworkConfig();
        manager.NetworkConfig.NetworkTransport = transport;
        transport.SetConnectionData("127.0.0.1", 7777);
        Get<NetworkHud>(managerObject);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(transport);

        GameObject matchObject = FindOrCreate("MatchManager");
        Get<NetworkObject>(matchObject);
        MatchManager match = Get<MatchManager>(matchObject);
        match.player1 = player1.GetComponent<NetworkObject>();
        match.player2 = player2.GetComponent<NetworkObject>();
        match.ball = ball.GetComponent<NetworkObject>();
        EditorUtility.SetDirty(match);

        var triggers = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
            .Where(c => c.name == "GoalTrigger");
        foreach (BoxCollider trigger in triggers)
        {
            // Goals sit at x = -12 (Player1's end) and x = +12 (Player2's end).
            GoalTrigger goal = Get<GoalTrigger>(trigger.gameObject);
            goal.scorer = trigger.bounds.center.x < 0 ? PlayerSide.Player2 : PlayerSide.Player1;
            goal.match = match;
            goal.ball = ball.GetComponent<Rigidbody>();
            EditorUtility.SetDirty(goal);
        }

        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
        {
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Prepend(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }
        PlayerSettings.runInBackground = true;

        // Save and reopen so NetworkObjects get stable IDs, then save again.
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (var n in Object.FindObjectsByType<NetworkObject>(FindObjectsSortMode.None))
            EditorUtility.SetDirty(n);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Networking setup complete.");
    }

    private static T Get<T>(GameObject go) where T : Component =>
        go.TryGetComponent(out T existing) ? existing : go.AddComponent<T>();

    private static GameObject FindOrCreate(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go : new GameObject(name);
    }
}
