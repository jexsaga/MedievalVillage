using UnityEngine;

public class DragonFootStepperV2 : MonoBehaviour
{
    public Transform homeTransform, hip;
    public DragonFabrikV2 solver;
    public LayerMask groundRaycastMask = ~0;
    [Min(0.01f)] public float distanceThreshold = 0.15f;
    public float angleThreshold = 35f;
    [Min(0.01f)] public float moveDuration = 0.22f;
    [Range(0,1)] public float stepOvershootFraction = 0.45f;
    public float stepHeight = 0.11f, heightOffset = 0.09f;
    public bool Moving { get; private set; }
    Vector3 planted, start, end;
    Quaternion plantedRotation, startRotation, endRotation;
    float elapsed;
    bool initialized;

    public void Initialize()
    {
        if (initialized) return;
        planted = transform.position; plantedRotation = transform.rotation;
        if (TryGround(homeTransform.position,out Vector3 p,out Quaternion q)) { planted=p; plantedRotation=q; }
        initialized=true;
        Apply();
    }

    bool TryGround(Vector3 home,out Vector3 p,out Quaternion rotation)
    {
        p=home; rotation=homeTransform.rotation;
        if (!Physics.Raycast(home+Vector3.up*1.5f,Vector3.down,out RaycastHit hit,3f,groundRaycastMask,QueryTriggerInteraction.Ignore)) return false;
        Vector3 forward=Vector3.ProjectOnPlane(homeTransform.forward,hit.normal);
        if (forward.sqrMagnitude < 1e-8f) forward=Vector3.ProjectOnPlane(homeTransform.right,hit.normal);
        rotation=Quaternion.LookRotation(forward,hit.normal);
        p=hit.point+hit.normal*heightOffset;
        return true;
    }

    public bool NeedsStep()
    {
        if (!initialized || Moving || !homeTransform) return false;
        if (!TryGround(homeTransform.position,out Vector3 desired,out Quaternion desiredRot)) return false;
        return Vector3.Distance(planted,desired)>distanceThreshold || Quaternion.Angle(plantedRotation,desiredRot)>angleThreshold;
    }

    public bool BeginStep()
    {
        if (!NeedsStep()) return false;
        Vector3 offset=Vector3.ProjectOnPlane(homeTransform.position-planted,Vector3.up).normalized*distanceThreshold*stepOvershootFraction;
        if (!TryGround(homeTransform.position+offset,out end,out endRotation)) return false;
        if (solver && hip && solver.completeLength>0 && Vector3.Distance(hip.position,end)>solver.completeLength*0.98f)
            if (!TryGround(homeTransform.position,out end,out endRotation)) return false;
        start=planted; startRotation=plantedRotation; elapsed=0; Moving=true;
        return true;
    }

    public void Tick(float dt)
    {
        if (!initialized) Initialize();
        if (Moving)
        {
            elapsed+=dt;
            float u=Mathf.Clamp01(elapsed/Mathf.Max(0.01f,moveDuration));
            float t=u*u*(3f-2f*u);
            planted=Vector3.Lerp(start,end,t)+Vector3.up*(4f*stepHeight*t*(1f-t));
            plantedRotation=Quaternion.Slerp(startRotation,endRotation,t);
            if(u>=1f) { planted=end; plantedRotation=endRotation; Moving=false; }
        }
        Apply();
    }
    public void Follow()
    {
        if (!homeTransform) return;
        initialized=true; Moving=false;
        planted=homeTransform.position; plantedRotation=homeTransform.rotation;
        Apply();
    }
    void Apply() { transform.SetPositionAndRotation(planted,plantedRotation); }
    void OnDrawGizmosSelected()
    {
        if(!homeTransform)return;
        Gizmos.color=Moving?Color.green:Color.red; Gizmos.DrawWireSphere(transform.position,0.07f);
        Gizmos.DrawLine(transform.position,homeTransform.position);
        Gizmos.color=Color.cyan; Gizmos.DrawWireSphere(homeTransform.position,0.045f);
    }
}
