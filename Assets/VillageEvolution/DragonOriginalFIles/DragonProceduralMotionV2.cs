using UnityEngine;

[DefaultExecutionOrder(-50)]
public class DragonProceduralMotionV2 : MonoBehaviour
{
    public Transform goal, body, head;
    public Transform[] tailBones;
    public DragonFootStepperV2 frontLeftFoot, frontRightFoot, backLeftFoot, backRightFoot;
    public LayerMask groundMask=~0;
    public bool automaticWalking=true, externalMotion, airborne;
    public float moveSpeed=0.65f, turnSpeed=90f, moveAcceleration=3f, turnAcceleration=300f;
    public float stopDistance=0.65f, heightAcceleration=12f, headSpeed=5f, headLimit=60f, tailTurnMultiplier=12f;
    Vector3 velocity;
    float angularVelocity, tailBend, lastYaw;
    Vector3 lastPosition;
    Quaternion bodyRest, headRest;
    Quaternion[] tailRest;
    bool firstPair=true;
    public float rootGroundOffset=0f;
    DragonFootStepperV2[] feet;

    void Start()
    {
        if(!body) { enabled=false; return; }
        feet=new[]{frontLeftFoot,frontRightFoot,backLeftFoot,backRightFoot};
        foreach(var foot in feet) if(!foot || !foot.homeTransform) { Debug.LogWarning("Dragon gait: missing foot or home",this); enabled=false; return; }
        bodyRest=body.localRotation;
        if(head)headRest=head.localRotation;
        if(tailBones==null)tailBones=new Transform[0];
        tailRest=new Quaternion[tailBones.Length];
        for(int i=0;i<tailBones.Length;i++) if(tailBones[i])tailRest[i]=tailBones[i].localRotation;
        if(!externalMotion && Ground(out RaycastHit hit)) transform.position=new Vector3(transform.position.x,hit.point.y+rootGroundOffset,transform.position.z);
        lastPosition=transform.position; lastYaw=transform.eulerAngles.y;
        foreach(var foot in feet) { foot.groundRaycastMask=groundMask; foot.Initialize(); }
    }
    bool Ground(out RaycastHit hit) => Physics.Raycast(transform.position+Vector3.up*2f,Vector3.down,out hit,5f,groundMask,QueryTriggerInteraction.Ignore);
    void Update()
    {
        if(feet==null)return;
        if(!automaticWalking && !externalMotion) { velocity=Vector3.zero; angularVelocity=0; return; }
        float dt=Time.deltaTime;
        Vector3 desiredVelocity=Vector3.zero; float desiredTurn=0;
        if(externalMotion)
        {
            float inv=1f/Mathf.Max(dt,0.0001f);
            velocity=(transform.position-lastPosition)*inv;
            angularVelocity=Mathf.DeltaAngle(lastYaw,transform.eulerAngles.y)*inv;
            lastPosition=transform.position; lastYaw=transform.eulerAngles.y;
        }
        else if(goal)
        {
            Vector3 direction=Vector3.ProjectOnPlane(goal.position-transform.position,Vector3.up);
            float angle=Vector3.SignedAngle(transform.forward,direction,Vector3.up);
            if(direction.sqrMagnitude>0.0001f && direction.magnitude>stopDistance)
            {
                desiredTurn=Mathf.Clamp(angle*4f,-turnSpeed,turnSpeed);
                desiredVelocity=transform.forward*moveSpeed*Mathf.Clamp01((direction.magnitude-stopDistance)*3f)*Mathf.Clamp01(1f-Mathf.Abs(angle)/75f);
            }
        }
        if(!externalMotion)
        {
            velocity=Vector3.MoveTowards(velocity,desiredVelocity,moveAcceleration*dt);
            angularVelocity=Mathf.MoveTowards(angularVelocity,desiredTurn,turnAcceleration*dt);
            transform.Rotate(Vector3.up,angularVelocity*dt,Space.World);
            transform.position+=velocity*dt;
        }
        float blend=1f-Mathf.Exp(-heightAcceleration*dt);
        if(Ground(out RaycastHit hit))
        {
            if(!externalMotion) { Vector3 pos=transform.position; pos.y=Mathf.Lerp(pos.y,hit.point.y+rootGroundOffset,blend); transform.position=pos; }
            Quaternion slope=Quaternion.FromToRotation(Vector3.up,hit.normal);
            body.rotation=Quaternion.Slerp(body.rotation,slope*transform.rotation*bodyRest,blend);
        }
        if(externalMotion && airborne) foreach(var foot in feet) foot.Follow();
        else foreach(var foot in feet) { foot.groundRaycastMask=groundMask; foot.Tick(dt); }
        if(!(externalMotion && airborne) && !frontLeftFoot.Moving && !frontRightFoot.Moving && !backLeftFoot.Moving && !backRightFoot.Moving)
        {
            var a=firstPair?frontLeftFoot:frontRightFoot;
            var b=firstPair?backRightFoot:backLeftFoot;
            if(a.NeedsStep() || b.NeedsStep()) { a.BeginStep(); b.BeginStep(); firstPair=!firstPair; }
            else firstPair=!firstPair;
        }
        if(head && goal)
        {
            Vector3 local=head.parent.InverseTransformDirection(goal.position-head.position);
            if(local.sqrMagnitude>1e-8f)
            {
                Vector3 look=Vector3.RotateTowards(headRest*Vector3.forward,local.normalized,headLimit*Mathf.Deg2Rad,0f);
                head.localRotation=Quaternion.Slerp(head.localRotation,Quaternion.LookRotation(look,Vector3.up),1f-Mathf.Exp(-headSpeed*dt));
            }
        }
        tailBend=Mathf.Lerp(tailBend,Mathf.Clamp(-angularVelocity/Mathf.Max(1f,turnSpeed)*tailTurnMultiplier,-35f,35f),1f-Mathf.Exp(-5f*dt));
        for(int i=0;i<tailBones.Length;i++) if(tailBones[i]) tailBones[i].localRotation=Quaternion.Euler(0,tailBend,0)*tailRest[i];
    }
}
