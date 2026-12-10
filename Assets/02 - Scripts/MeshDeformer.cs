using UnityEngine;
using UnityEngine.AI;


#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(MeshFilter))]
public class MeshDeformer : MonoBehaviour
{
    private Mesh deformingMesh;
    private string meshName;
    private Vector3[] originalVertices, displacedVertices;
    private string currentDeformer;
    private Vector3 OGpointNomrmal;

    protected CustomTerrain customTerrain;
    protected Terrain terrain;

    void Start()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        Mesh mesh = mf.sharedMesh;

        customTerrain = FindFirstObjectByType<CustomTerrain>();

        if (customTerrain != null)
        {
            terrain = customTerrain.GetComponent<Terrain>();
        }

        if (!mesh.name.EndsWith("Deformed"))
        {
            // Duplicate so we don’t overwrite the project asset
            Mesh newMesh = Instantiate(mesh);
#if UNITY_EDITOR
            int id = AssetDatabase.GetAllAssetPaths().Length;
#else
            int id = GetInstanceID();      // AssetDatabase exists only in the editor; any unique number names the copy
#endif
            newMesh.name = id + "_" + mesh.name + "_Deformed";
            meshName = newMesh.name;
            mf.sharedMesh = newMesh;
            deformingMesh = newMesh;
        }
        else
        {
            Mesh newMesh = Instantiate(mesh);
            newMesh.name = mesh.name;
            meshName = newMesh.name;
            mf.sharedMesh = newMesh;
            deformingMesh = newMesh;
        }


        originalVertices = deformingMesh.vertices;
        displacedVertices = (Vector3[])originalVertices.Clone();
    }


    public void ApplyVertices()
    {
        deformingMesh.vertices = displacedVertices;
        deformingMesh.RecalculateNormals();

#if UNITY_EDITOR
        // Save as asset if we are in editor
        string path = "Assets/DeformedMeshes/" + meshName + ".asset";
        System.IO.Directory.CreateDirectory("Assets/DeformedMeshes");

        AssetDatabase.CreateAsset(Object.Instantiate(deformingMesh), path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
#endif
    }


    public void AddDeformingForce(Vector3 point, float force, Vector3 normal)
    {
        // convert hit point into local space
        Vector3 localPoint = transform.InverseTransformPoint(point);
        if (currentDeformer == "Shrink")
        {
            Shrink(0, localPoint, force);
        }
        else if (currentDeformer == "Grow")
        {
            Grow(0, localPoint, force);
        }
        else
        {
            for (int i = 0; i < displacedVertices.Length; i++)
            {
                AddForceToVertex(i, localPoint, force, normal);
            }
    }

    ApplyVertices();
    }

    public void SetDeformer(string deformer)
    {
        currentDeformer = deformer;
    }


    // -------------------------- DEFORMER FUNCTIONS -------------------------------------------------------

    public void AddForceToVertex(int i, Vector3 point, float force, Vector3 normal)
    {
        switch (currentDeformer)
        {
            // case : your custom functions
            //case "Push":
            //    PushVertex(i, point, force);
            //    break;

            //case "Pull":
            //    PushVertex(i, point, force);
            //    break;

            //case "RoomShrink":
            //    RoomShrink(i, point, force);
            //    break;

            case "RoomGrow":
                print("roomGrow");
                RoomGrow(i, point, force, normal);
                break;

            default:
                Debug.Log("Adding 0 force - test");
                break;
        }

    }

    public void PushVertex(int i, Vector3 point, float force)
    {
        // FILL HERE
        Vector3 pointToVertex = originalVertices[i] - point;
        float attenuatedForce = force / (1f + pointToVertex.sqrMagnitude);
        displacedVertices[i] -= pointToVertex.normalized * attenuatedForce * Time.deltaTime;
        // does not work lol cause -, but dont need in our project atm
    }

    public void PullVertex(int i, Vector3 point, float force)
    {
        Vector3 pointToVertex = originalVertices[i] - point;
        float attenuatedForce = force / (1f + pointToVertex.sqrMagnitude);
        displacedVertices[i] += pointToVertex.normalized * attenuatedForce * Time.deltaTime;
    }


    public void Shrink(int i, Vector3 point, float force)
    {
        //transform.localScale *= (1f - force);
        if (force > 0)
        {
            Debug.Log("Force: " + force);
            Debug.Log("Scale: " + transform.localScale);
            Debug.Log("Force: " + force);
            Debug.Log("Scale: " + transform.localScale / force);
            transform.localScale /= force;
        }
    }

    public void Grow(int i, Vector3 point, float force)
    {
        if (force > 0)
        {
            Debug.Log("Force: " + force);
            Debug.Log("Scale: " + transform.localScale);
            Debug.Log("Force: " + force);
            Debug.Log("Scale: " + transform.localScale * force);
            transform.localScale *= force;
        }
    }

    public void RoomShrink(int i, Vector3 point, float height)
    {
        displacedVertices[i].y += height;
    }

    public void RoomGrow(int i, Vector3 point, float force, Vector3 normal)
    {
        Vector3 vertexWorld = transform.TransformPoint(displacedVertices[i]);
        Vector3 clickWorld = transform.TransformPoint(point);

        float radius = 20f;

        float distanceX = Mathf.Abs(vertexWorld.x - clickWorld.x);
        float distanceZ = Mathf.Abs(vertexWorld.z - clickWorld.z);

        if (distanceX < radius && distanceZ < radius)
        {
            float terrainHeight = terrain.SampleHeight(vertexWorld)
                                + terrain.transform.position.y;

            float offset = Mathf.Max(0f, vertexWorld.y - terrainHeight);
            vertexWorld.y += force * offset * Time.deltaTime;

            displacedVertices[i] = transform.InverseTransformPoint(vertexWorld);
        }

        //float radius = 1f;

        //Vector3 direction = originalVertices[i] - point;
        //float distance = direction.magnitude;

        //if (distance < radius)
        //{
        //    Vector3 pointNormal = deformingMesh.normals[i];
        //    print("pointNorm: " + pointNormal + "norm: " + normal);

        //    if (pointNormal == normal)
        //    {
        //        print("og point norm: " + normal);
        //        print("this point normal: " + pointNormal);
        //        displacedVertices[i] += normal * force * Time.deltaTime;
        //    }
        //}
    }

}
