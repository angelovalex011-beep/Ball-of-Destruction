using UnityEngine;
using UnityEditor;

public class SaveFracturedPrefab
{
    [MenuItem("GameObject/Save Fractured Object as Prefab", false, 0)]
    static void SaveAsPrefab()
    {
        GameObject obj = Selection.activeGameObject;
        if (obj == null)
        {
            Debug.LogWarning("Select your fractured parent object in the Hierarchy first.");
            return;
        }

        string folder = "Assets/FracturedPrefabs";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "FracturedPrefabs");

        string uniqueName = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{obj.name}.prefab");
        string baseName = System.IO.Path.GetFileNameWithoutExtension(uniqueName);
        string meshPath = $"{folder}/{baseName}_Meshes.asset";

        MeshFilter[] filters = obj.GetComponentsInChildren<MeshFilter>(true);
        bool assetCreated = false;

        for (int i = 0; i < filters.Length; i++)
        {
            if (filters[i].sharedMesh == null) continue;

            Mesh meshCopy = Object.Instantiate(filters[i].sharedMesh);
            meshCopy.name = $"{baseName}_Shard_{i}";

            if (!assetCreated)
            {
                AssetDatabase.CreateAsset(meshCopy, meshPath);
                assetCreated = true;
            }
            else
            {
                AssetDatabase.AddObjectToAsset(meshCopy, meshPath);
            }

            filters[i].sharedMesh = meshCopy;

            MeshCollider col = filters[i].GetComponent<MeshCollider>();
            if (col != null)
            {
                col.sharedMesh = null;
                col.sharedMesh = meshCopy;
            }
        }

        AssetDatabase.SaveAssets();
        PrefabUtility.SaveAsPrefabAsset(obj, uniqueName);
        Debug.Log($"Saved working fractured prefab to: {uniqueName}");
    }
}
