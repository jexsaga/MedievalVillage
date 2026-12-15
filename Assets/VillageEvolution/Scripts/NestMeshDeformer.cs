using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(MeshFilter))]
public class NestMeshDeformer : MonoBehaviour
{
    public float radius = 0.35f;
    public float spikeSharpness = 3f;
    public float noiseFrequency = 6f;
    public float maxDisplacement = 0.5f;

    private Mesh deformingMesh;
    private Vector3[] originalVertices, originalNormals, displacedVertices;
    private string currentDeformer = "Push";
    private MeshCollider meshCollider;

    void Start()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        Mesh mesh = mf.sharedMesh;

        Mesh newMesh = Instantiate(mesh);
        newMesh.name = mesh.name.EndsWith("Deformed") ? mesh.name : mesh.name + "_Deformed";
        mf.sharedMesh = newMesh;
        deformingMesh = newMesh;
        deformingMesh.MarkDynamic();

        originalVertices = deformingMesh.vertices;
        originalNormals = deformingMesh.normals;
        displacedVertices = (Vector3[])originalVertices.Clone();

        meshCollider = GetComponent<MeshCollider>();
        if (meshCollider != null) meshCollider.sharedMesh = deformingMesh;
    }

    public void ApplyVertices()
    {
        deformingMesh.vertices = displacedVertices;
        deformingMesh.RecalculateNormals();
        deformingMesh.RecalculateBounds();

        if (meshCollider != null)
        {
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = deformingMesh;
        }
    }

    public void AddDeformingForce(Vector3 point, float force)
    {
        if (deformingMesh == null) return;

        Vector3 localPoint = transform.InverseTransformPoint(point);

        for (int i = 0; i < displacedVertices.Length; i++)
        {
            AddForceToVertex(i, localPoint, force);
        }

        ApplyVertices();
    }

    public void SetDeformer(string deformer)
    {
        currentDeformer = deformer;
    }

    public void AddForceToVertex(int i, Vector3 point, float force)
    {
        switch (currentDeformer)
        {
            case "Push":
                PushVertex(i, point, force);
                break;
            case "RidgeSpike":
                RidgeSpikeVertex(i, point, force);
                break;
            case "OrganicNoise":
                OrganicNoiseVertex(i, point, force);
                break;
            default:
                break;
        }
    }

    public void PushVertex(int i, Vector3 point, float force)
    {
        Vector3 pointToVertex = originalVertices[i] - point;
        float attenuatedForce = force / (1f + pointToVertex.sqrMagnitude);
        displacedVertices[i] += pointToVertex.normalized * attenuatedForce * Time.deltaTime;
        Clamp(i);
    }

    public void RidgeSpikeVertex(int i, Vector3 point, float force)
    {
        float d = Vector3.Distance(displacedVertices[i], point);
        if (d >= radius) return;

        float falloff = Mathf.Pow(1f - d / radius, spikeSharpness);
        displacedVertices[i] += originalNormals[i].normalized * force * falloff * Time.deltaTime;
        Clamp(i);
    }

    public void OrganicNoiseVertex(int i, Vector3 point, float force)
    {
        float d = Vector3.Distance(displacedVertices[i], point);
        if (d >= radius * 1.5f) return;

        float falloff = Mathf.Exp(-(d * d) / (radius * radius));
        float n = Noise3D(originalVertices[i] * noiseFrequency) * 2f - 1f;
        displacedVertices[i] += originalNormals[i].normalized * n * force * falloff * Time.deltaTime;
        Clamp(i);
    }

    static float Noise3D(Vector3 p)
    {
        float xy = Mathf.PerlinNoise(p.x + 31.7f, p.y + 11.3f);
        float yz = Mathf.PerlinNoise(p.y + 57.1f, p.z + 3.9f);
        float zx = Mathf.PerlinNoise(p.z + 7.7f, p.x + 91.5f);
        return (xy + yz + zx) / 3f;
    }

    void Clamp(int i)
    {
        if (maxDisplacement <= 0f) return;
        Vector3 offset = displacedVertices[i] - originalVertices[i];
        if (offset.sqrMagnitude > maxDisplacement * maxDisplacement)
            displacedVertices[i] = originalVertices[i] + offset.normalized * maxDisplacement;
    }

#if UNITY_EDITOR
    const string PendingKey = "NestMeshDeformer.Pending";

    [ContextMenu("Save Deformed Mesh Asset")]
    public void SaveDeformedMeshAsset()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) { Debug.LogWarning("No mesh to save.", this); return; }

        System.IO.Directory.CreateDirectory("Assets/VillageEvolution/Models");
        string baseName = gameObject.name + "_Deformed";
        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/VillageEvolution/Models/" + baseName + ".asset");

        Mesh toSave = Instantiate(mf.sharedMesh);
        toSave.name = System.IO.Path.GetFileNameWithoutExtension(path);
        AssetDatabase.CreateAsset(toSave, path);
        AssetDatabase.SaveAssets();

        mf.sharedMesh = toSave;
        MeshCollider mc = GetComponent<MeshCollider>();
        if (mc != null) mc.sharedMesh = toSave;

        if (Application.isPlaying)
        {
            string pending = SessionState.GetString(PendingKey, "");
            SessionState.SetString(PendingKey, pending + HierarchyPath(transform) + "|" + path + "\n");
        }
        else
        {
            EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        Debug.Log("Saved " + path);
    }

    static string HierarchyPath(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }

    [InitializeOnLoadMethod]
    static void HookPlayModeExit()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            string pending = SessionState.GetString(PendingKey, "");
            if (string.IsNullOrEmpty(pending)) return;
            SessionState.EraseString(PendingKey);

            foreach (string line in pending.Split('\n'))
            {
                string[] parts = line.Split('|');
                if (parts.Length != 2) continue;
                GameObject go = GameObject.Find(parts[0]);
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(parts[1]);
                if (go == null || mesh == null) continue;

                MeshFilter mf = go.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = mesh;
                MeshCollider mc = go.GetComponent<MeshCollider>();
                if (mc != null) mc.sharedMesh = mesh;
                EditorUtility.SetDirty(go);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
            }
        };
    }
#endif
}
