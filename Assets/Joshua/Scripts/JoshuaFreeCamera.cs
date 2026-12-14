using UnityEngine;

public class JoshuaFreeCamera : MonoBehaviour
{
    public float moveSpeed = 40f;
    public float fastMultiplier = 3f;
    public float lookSensitivity = 3f;
    public float zoomSpeed = 25f;
    public float elevateSpeed = 30f;

    private float yaw;
    private float pitch;
    private bool looking;
    private Transform followTarget;
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private VillageEvolutionManager manager;

    void Start()
    {
        homePosition = transform.position;
        homeRotation = transform.rotation;
        manager = FindFirstObjectByType<VillageEvolutionManager>();
        SyncAngles();
    }

    void SyncAngles()
    {
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
    }

    Transform TopVillager()
    {
        VillageVillagerAgent best = null;
        float bestScore = float.MinValue;
        for (int i = 0; i < VillageVillagerAgent.All.Count; i++)
        {
            VillageVillagerAgent v = VillageVillagerAgent.All[i];
            float score = manager != null ? manager.Fitness(v) : v.age;
            if (score > bestScore)
            {
                bestScore = score;
                best = v;
            }
        }
        return best != null ? best.transform : null;
    }

    bool ManualInput()
    {
        return Input.GetMouseButton(1) || Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0f
            || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.E) || Mathf.Abs(Input.GetAxis("Mouse ScrollWheel")) > 0f;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (Input.GetKeyDown(KeyCode.F))
        {
            VillageDragonAgent d = VillageDragonAgent.Nearest(transform.position);
            followTarget = d != null ? d.transform : null;
        }
        if (Input.GetKeyDown(KeyCode.T)) followTarget = TopVillager();
        if (Input.GetKeyDown(KeyCode.H))
        {
            followTarget = null;
            transform.SetPositionAndRotation(homePosition, homeRotation);
            SyncAngles();
        }

        if (followTarget != null)
        {
            if (ManualInput())
            {
                followTarget = null;
                SyncAngles();
            }
            else
            {
                Vector3 desired = followTarget.position + new Vector3(0f, 16f, -22f);
                transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-6f * dt));
                Quaternion look = Quaternion.LookRotation(followTarget.position + Vector3.up * 2f - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-5f * dt));
                return;
            }
        }

        if (Input.GetMouseButtonDown(1)) looking = !VillageEvolutionManager.overHud;
        if (!Input.GetMouseButton(1)) looking = false;
        if (looking)
        {
            yaw += Input.GetAxis("Mouse X") * lookSensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSensitivity, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? fastMultiplier : 1f);
        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();
        Vector3 right = transform.right;
        right.y = 0f;
        right.Normalize();

        Vector3 move = forward * Input.GetAxisRaw("Vertical") + right * Input.GetAxisRaw("Horizontal");
        transform.position += move * speed * dt;

        float lift = 0f;
        if (Input.GetKey(KeyCode.E)) lift += 1f;
        if (Input.GetKey(KeyCode.Q)) lift -= 1f;
        transform.position += Vector3.up * lift * elevateSpeed * dt;

        float scroll = VillageEvolutionManager.overHud ? 0f : Input.GetAxis("Mouse ScrollWheel");
        transform.position += transform.forward * scroll * zoomSpeed * 20f;

        Vector3 p = transform.position;
        p.y = Mathf.Max(p.y, 2f);
        transform.position = p;
    }
}
