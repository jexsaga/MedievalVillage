using UnityEngine;

[DefaultExecutionOrder(100)]
public class DragonFabrikV2 : MonoBehaviour
{
    [Min(1)] public int chainLength = 2;
    public Transform target;
    public Transform pole;
    [Min(1)] public int iterations = 32;
    [Min(0.00001f)] public float delta = 0.001f;
    public bool alignEndRotation = true;
    public Transform[] bones;
    public Vector3[] bonesPositions;
    public float[] bonesLength;
    public float completeLength;
    public float error;

    Transform frame, cachedTarget;
    Vector3[] restDirections;
    Quaternion[] restRotations;
    Quaternion targetToEnd;
    const float Eps = 1e-10f;
    Vector3 Point(Vector3 p) => frame ? frame.InverseTransformPoint(p) : p;
    Vector3 World(Vector3 p) => frame ? frame.TransformPoint(p) : p;
    Quaternion Rotation(Quaternion q) => frame ? Quaternion.Inverse(frame.rotation) * q : q;
    Quaternion WorldRotation(Quaternion q) => frame ? frame.rotation * q : q;

    void Awake() { Init(); }
    void OnEnable() { if (bones == null || restDirections == null) Init(); }
    public bool Init()
    {
        restDirections = null;
        if (!target || chainLength < 1) return false;
        bones = new Transform[chainLength + 1];
        Transform current = transform;
        for (int i = chainLength; i >= 0; --i)
        {
            if (!current) { Debug.LogWarning("DragonFabrikV2: chain exceeds hierarchy", this); return false; }
            bones[i] = current; current = current.parent;
        }
        frame = current;
        cachedTarget = target;
        bonesPositions = new Vector3[bones.Length];
        bonesLength = new float[chainLength];
        restDirections = new Vector3[chainLength];
        restRotations = new Quaternion[bones.Length];
        completeLength = 0;
        for (int i = 0; i < bones.Length; ++i)
        {
            restRotations[i] = Rotation(bones[i].rotation);
            if (i == chainLength) continue;
            Vector3 d = Point(bones[i+1].position) - Point(bones[i].position);
            restDirections[i] = d.normalized;
            bonesLength[i] = d.magnitude;
            if (bonesLength[i] < 0.00001f) { restDirections = null; Debug.LogWarning("DragonFabrikV2: zero-length segment", this); return false; }
            completeLength += bonesLength[i];
        }
        targetToEnd = Quaternion.Inverse(target.rotation) * transform.rotation;
        return true;
    }

    static Vector3 Direction(Vector3 a, Vector3 fallback) => a.sqrMagnitude > Eps ? a.normalized : fallback.normalized;
    void LateUpdate() { Solve(); }
    public void Solve()
    {
        if (!target) return;
        if (restDirections == null || restDirections.Length != chainLength || cachedTarget != target)
            if (!Init()) return;
        int n = chainLength;
        for (int i = 0; i <= n; ++i) bonesPositions[i] = Point(bones[i].position);
        Vector3 root = bonesPositions[0], goal = Point(target.position);
        Vector3 axis = Direction(goal-root, restDirections[0]);
        Vector3 polePosition = pole ? Point(pole.position) : root;
        if ((goal-root).sqrMagnitude >= completeLength*completeLength)
        {
            for (int i=1; i<=n; ++i) bonesPositions[i] = bonesPositions[i-1] + axis*bonesLength[i-1];
        }
        else
        {
            if (n > 1)
            {
                Vector3 bend = pole ? Vector3.ProjectOnPlane(polePosition-root, axis) : Vector3.zero;
                if (bend.sqrMagnitude < Eps) bend = Vector3.ProjectOnPlane(Vector3.up,axis);
                if (bend.sqrMagnitude < Eps) bend = Vector3.ProjectOnPlane(Vector3.right,axis);
                bool straight = true;
                for(int i=1;i<n;++i)
                    if(Vector3.ProjectOnPlane(bonesPositions[i]-root,axis).sqrMagnitude > 1e-8f) straight=false;
                if(straight) for(int i=1;i<n;++i) bonesPositions[i] += bend.normalized * completeLength * 0.03f;
            }
            for(int k=0;k<iterations;++k)
            {
                bonesPositions[n] = goal;
                for(int i=n-1;i>=0;--i)
                    bonesPositions[i] = bonesPositions[i+1] + Direction(bonesPositions[i]-bonesPositions[i+1],-restDirections[i])*bonesLength[i];
                bonesPositions[0] = root;
                for(int i=1;i<=n;++i)
                    bonesPositions[i] = bonesPositions[i-1] + Direction(bonesPositions[i]-bonesPositions[i-1],restDirections[i-1])*bonesLength[i-1];
                if((bonesPositions[n]-goal).sqrMagnitude <= delta*delta) break;
            }
            if(pole)
            {
                for(int i=1;i<n;++i)
                {
                    Vector3 a=bonesPositions[i-1], normal=bonesPositions[i+1]-a;
                    if(normal.sqrMagnitude<Eps) continue;
                    normal.Normalize();
                    Vector3 v=Vector3.ProjectOnPlane(bonesPositions[i]-a,normal);
                    Vector3 p=Vector3.ProjectOnPlane(polePosition-a,normal);
                    if(v.sqrMagnitude<Eps || p.sqrMagnitude<Eps) continue;
                    float angle=Vector3.SignedAngle(v,p,normal);
                    bonesPositions[i]=a+Quaternion.AngleAxis(angle,normal)*(bonesPositions[i]-a);
                }
            }
        }
        for(int i=0;i<n;++i)
        {
            bones[i].rotation=WorldRotation(Quaternion.FromToRotation(restDirections[i],bonesPositions[i+1]-bonesPositions[i])*restRotations[i]);
            bones[i].position=World(bonesPositions[i]);
        }
        bones[n].position=World(bonesPositions[n]);
        if(alignEndRotation) bones[n].rotation=target.rotation*targetToEnd;
        error=Vector3.Distance(bones[n].position,target.position);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color=Color.cyan;
        Transform t=transform;
        for(int i=0;i<chainLength && t && t.parent;++i) { Gizmos.DrawLine(t.position,t.parent.position); t=t.parent; }
        if(target) { Gizmos.color=Color.green; Gizmos.DrawWireSphere(target.position,0.12f); }
        if(pole) { Gizmos.color=Color.magenta; Gizmos.DrawWireSphere(pole.position,0.1f); }
    }
}
