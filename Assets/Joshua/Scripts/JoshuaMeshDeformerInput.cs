using UnityEngine;

public class JoshuaMeshDeformerInput : MonoBehaviour
{
    [SerializeField] private float force = 10f;
    [SerializeField] private float forceOffset = 0.1f;
    private Camera cam;

    private string[] deformers;
    [SerializeField] private string currentDeformer;

    private void Start()
    {
        GameObject camObj = null;
        try { camObj = GameObject.FindGameObjectWithTag("SecondCamera"); } catch (UnityException) { }
        cam = camObj != null ? camObj.GetComponent<Camera>() : Camera.main;

        deformers = new[] { "Push", "RidgeSpike", "OrganicNoise" };
        if (string.IsNullOrEmpty(currentDeformer) || System.Array.IndexOf(deformers, currentDeformer) < 0)
            currentDeformer = deformers[1];
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) currentDeformer = deformers[0];
        if (Input.GetKeyDown(KeyCode.Alpha2)) currentDeformer = deformers[1];
        if (Input.GetKeyDown(KeyCode.Alpha3)) currentDeformer = deformers[2];

        if (Input.GetMouseButton(0))
        {
            HandleInput();
        }
    }

    void HandleInput()
    {
        if (cam == null) return;

        Ray inputRay = cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(inputRay, out RaycastHit hit))
        {
            JoshuaMeshDeformer deformer = hit.collider.GetComponent<JoshuaMeshDeformer>();
            if (deformer)
            {
                deformer.SetDeformer(currentDeformer);
                Vector3 point = hit.point + hit.normal * forceOffset;
                deformer.AddDeformingForce(point, force);
            }
        }
    }
}
