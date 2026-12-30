using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AddStands
{
    [MenuItem("BGMI/Add Stands")]
    public static void Run()
    {
        GameObject environment = GameObject.Find("Environment");
        if (environment == null || Camera.main == null) { Debug.LogError("Need an Environment object and a Main Camera."); return; }

        GameObject old = GameObject.Find("Stands");
        if (old != null) Object.DestroyImmediate(old);

        Renderer[] renderers = environment.GetComponentsInChildren<Renderer>();
        Bounds field = renderers[0].bounds;
        foreach (Renderer r in renderers) field.Encapsulate(r.bounds);

        Transform root = new GameObject("Stands").transform;
        Material concrete = Make(new Color(0.55f, 0.57f, 0.62f));
        Material[] crowd = { Make(Color.red), Make(Color.blue), Make(Color.yellow), Make(Color.white) };

        // The side facing the camera, plus both ends. The near side stays open so the view is clear.
        float far = Camera.main.transform.position.z < field.center.z ? 1f : -1f;
        Vector3 c = new Vector3(field.center.x, 0f, field.center.z);
        Build(root, c + Vector3.forward * far * field.extents.z, Vector3.forward * far, Vector3.right, field.size.x, concrete, crowd);
        Build(root, c + Vector3.right * field.extents.x, Vector3.right, Vector3.forward, field.size.z, concrete, crowd);
        Build(root, c - Vector3.right * field.extents.x, Vector3.left, Vector3.forward, field.size.z, concrete, crowd);

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Debug.Log("Stands added. Press Ctrl+S to save.");
    }

    private static void Build(Transform root, Vector3 edge, Vector3 outward, Vector3 along, float length, Material concrete, Material[] crowd)
    {
        Quaternion rotation = Quaternion.LookRotation(outward);
        for (int tier = 0; tier < 3; tier++)
        {
            float height = 0.5f * (tier + 1);
            Vector3 centre = edge + outward * (0.8f + tier);
            Part(root, PrimitiveType.Cube, centre + Vector3.up * height / 2f, rotation, new Vector3(length, height, 1f), concrete);

            for (float x = -length / 2f + 0.5f; x < length / 2f; x += 0.8f)
                Part(root, PrimitiveType.Sphere, centre + along * x + Vector3.up * (height + 0.25f), rotation,
                    Vector3.one * 0.5f, crowd[Random.Range(0, crowd.Length)]);
        }
    }

    private static void Part(Transform root, PrimitiveType type, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(part.GetComponent<Collider>()); // decoration only
        part.transform.SetParent(root);
        part.transform.SetPositionAndRotation(position, rotation);
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Material Make(Color color) =>
        new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
}
