using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class DragonRigBuilderV2
{
    const string Folder="Assets/DragonIKGeneratedV2";
    static Material scales, membrane, horn, eyes;
    static Mesh cone;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

    [MenuItem("Tools/Dragon IK V2/Create standalone dragon prefab")]
    public static void CreateDragon()
    {
        SetupAssets();
        var root=new GameObject("Dragon V2 - Procedural IK").transform;
        var body=Joint("Body",root,V(0,0.88f,0));
        Shape("Torso",body,PrimitiveType.Sphere,V(0,0,0),V(1.05f,0.8f,2.25f),scales);
        Shape("Chest",body,PrimitiveType.Sphere,V(0,0.05f,0.72f),V(1.12f,0.95f,1.25f),scales);
        Shape("Belly",body,PrimitiveType.Sphere,V(0,-0.23f,0.12f),V(0.85f,0.5f,1.62f),horn);
        var neck=Joint("Neck",body,V(0,0.22f,0.9f));
        var head=Joint("Head",neck,V(0,0.58f,0.66f));
        Segment(neck,head.localPosition,0.25f,scales);
        Shape("Skull",head,PrimitiveType.Sphere,V(0,0,0.12f),V(0.65f,0.55f,0.83f),scales);
        Shape("Snout",head,PrimitiveType.Sphere,V(0,-0.09f,0.48f),V(0.52f,0.36f,0.7f),scales);
        Shape("Jaw",head,PrimitiveType.Sphere,V(0,-0.23f,0.43f),V(0.48f,0.16f,0.65f),horn);
        for(int s=-1;s<=1;s+=2)
        {
            Shape("Eye",head,PrimitiveType.Sphere,V(s*0.27f,0.09f,0.25f),V(0.15f,0.15f,0.15f),eyes);
            Spike("Horn",head,V(s*0.24f,0.17f,-0.08f),V(s*0.17f,0.5f,-0.3f),0.105f,horn);
            Spike("Nostril ridge",head,V(s*0.16f,0.025f,0.67f),V(s*0.03f,0.12f,0.04f),0.055f,horn);
        }
        var tail=Joint("Tail_1",body,V(0,-0.02f,-0.96f));
        var tailBones=new List<Transform>();
        for(int i=0;i<5;++i)
        {
            tailBones.Add(tail);
            float r=Mathf.Lerp(0.25f,0.055f,i/4f);
            Vector3 d=V(0,-0.06f+0.03f*i,-0.56f+0.045f*i);
            Segment(tail,d,r,scales);
            Spike("Tail crest",tail,V(0,r*0.65f,-0.12f),V(0,0.21f*(1-i*0.13f),-0.09f),r*0.46f,horn);
            tail=Joint("Tail_"+(i+2),tail,d);
        }
        for(int i=0;i<5;++i) Spike("Dorsal crest",body,V(0,0.37f,0.7f-i*0.32f),V(0,0.24f,-0.1f),0.09f,horn);
        var gait=root.gameObject.AddComponent<DragonProceduralMotionV2>();
        gait.body=body; gait.head=head; gait.tailBones=tailBones.ToArray();
        gait.frontLeftFoot=MakeLeg(root,body,-1,true);
        gait.frontRightFoot=MakeLeg(root,body,1,true);
        gait.backLeftFoot=MakeLeg(root,body,-1,false);
        gait.backRightFoot=MakeLeg(root,body,1,false);
        AddWings(body,1f);
        string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/DragonV2.prefab");
        GameObject prefab=PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject,path,InteractionMode.UserAction);
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Create dragon");
        var goal=new GameObject("Dragon V2 Goal").transform;
        goal.position=root.position+root.forward*4f;
        Undo.RegisterCreatedObjectUndo(goal.gameObject,"Create dragon goal");
        gait.goal=goal;
        PrefabUtility.RecordPrefabInstancePropertyModifications(gait);
        Selection.activeGameObject=root.gameObject;
        AssetDatabase.SaveAssets();
        if(prefab) EditorGUIUtility.PingObject(prefab);
    }

    [MenuItem("Tools/Dragon IK V2/Add dragon wings to selected quadruped")]
    public static void ExtendQuadruped()
    {
        var selected=Selection.activeGameObject;
        if(!selected || EditorUtility.IsPersistent(selected)) { Debug.LogWarning("Select a quadruped scene instance, not the Project asset."); return; }
        Transform spine=null;
        foreach(Transform t in selected.GetComponentsInChildren<Transform>(true)) if(t.name=="Spine2") {spine=t;break;}
        if(!spine) { Debug.LogWarning("No Spine2 found. Select the root of Quadruped - (Procedural)."); return; }
        if(spine.Find("Dragon V2 Wings")) {Debug.LogWarning("This quadruped already has dragon wings."); return;}
        SetupAssets();
        var mount=Joint("Dragon V2 Wings",spine,V(0,-0.05f,-0.55f));
        Undo.RegisterCreatedObjectUndo(mount.gameObject,"Add dragon wings");
        AddWings(mount,0.83f);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject=mount.gameObject;
    }

    static void SetupAssets()
    {
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets","DragonIKGeneratedV2");
        scales=Mat("Scales",new Color(0.14f,0.36f,0.29f));
        membrane=Mat("Membrane",new Color(0.58f,0.25f,0.16f));
        horn=Mat("Horn",new Color(0.77f,0.65f,0.42f));
        eyes=Mat("Eyes",new Color(1f,0.56f,0.05f));
        cone=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/Cone.asset");
        if(!cone)
        {
            var vs=new List<Vector3>{V(0,1,0),Vector3.zero}; var ts=new List<int>();
            const int n=12;
            for(int i=0;i<n;++i) {float a=i*2*Mathf.PI/n;vs.Add(V(Mathf.Cos(a),0,Mathf.Sin(a)));}
            for(int i=0;i<n;++i){int a=2+i,b=2+(i+1)%n;ts.AddRange(new[]{0,b,a,1,a,b});}
            cone=new Mesh{name="Cone"};cone.SetVertices(vs);cone.SetTriangles(ts,0);cone.RecalculateNormals();cone.RecalculateBounds();
            AssetDatabase.CreateAsset(cone,Folder+"/Cone.asset");
        }
    }
    static Material Mat(string name,Color color)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
        var pipeline=GraphicsSettings.currentRenderPipeline;
        string shaderName=pipeline && pipeline.GetType().Name.Contains("Universal")?"Universal Render Pipeline/Lit":pipeline && pipeline.GetType().Name.Contains("HDRender")?"HDRP/Lit":"Standard";
        var shader=Shader.Find(shaderName)??Shader.Find("Standard")??Shader.Find("Unlit/Color");
        m=new Material(shader){name=name};
        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
        if(m.HasProperty("_Color"))m.SetColor("_Color",color);
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static Transform Joint(string name,Transform parent,Vector3 local)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=local;return t;
    }
    static GameObject Shape(string name,Transform parent,PrimitiveType type,Vector3 local,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=local;go.transform.localScale=scale;
        var c=go.GetComponent<Collider>();if(c)Object.DestroyImmediate(c);
        go.GetComponent<MeshRenderer>().sharedMaterial=material;return go;
    }
    static void Segment(Transform parent,Vector3 to,float radius,Material material)
    {
        var go=Shape("Bone mesh",parent,PrimitiveType.Capsule,to*0.5f,V(radius*2,to.magnitude*0.5f+radius,radius*2),material);
        go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,to);
    }
    static void Spike(string name,Transform parent,Vector3 local,Vector3 direction,float radius,Material material)
    {
        var t=Joint(name,parent,local);t.localRotation=Quaternion.FromToRotation(Vector3.up,direction);t.localScale=V(radius,direction.magnitude,radius);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=cone;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
    static Transform Handle(string name,Transform parent,Vector3 local,Color color)
    {
        return Joint(name,parent,local);
    }
    static DragonFootStepperV2 MakeLeg(Transform root,Transform body,int s,bool front)
    {
        string id=(front?"Front":"Back")+(s>0?"_R":"_L");
        Vector3 hipPos=V(s*0.42f,-0.13f,front?0.76f:-0.72f);
        Vector3 kneeOffset=V(s*0.18f,-0.35f,front?0.26f:-0.30f);
        Vector3 footOffset=V(s*0.08f,-0.30f,front?-0.12f:0.14f);
        var hip=Joint("Hip_"+id,body,hipPos);var knee=Joint("Knee_"+id,hip,kneeOffset);var foot=Joint("Foot_"+id,knee,footOffset);
        Segment(hip,kneeOffset,front?0.14f:0.19f,scales);Segment(knee,footOffset,0.105f,scales);
        Shape("Paw",foot,PrimitiveType.Sphere,V(0,0,0.13f),V(0.31f,0.18f,0.46f),scales);
        for(int j=-1;j<=1;++j) Spike("Claw",foot,V(j*0.082f,-0.025f,0.28f),V(0,-0.025f,0.13f),0.034f,horn);
        var target=Handle("Target_"+id,root,root.InverseTransformPoint(foot.position),Color.green);
        var pole=Handle("Pole_"+id,body,body.InverseTransformPoint(knee.position)+V(s*0.4f,0,front?0.65f:-0.65f),Color.magenta);
        var ik=foot.gameObject.AddComponent<DragonFabrikV2>();ik.chainLength=2;ik.target=target;ik.pole=pole;
        var home=Handle("Home_"+id,root,target.localPosition,Color.cyan);
        var step=target.gameObject.AddComponent<DragonFootStepperV2>();step.homeTransform=home;step.hip=hip;step.solver=ik;
        return step;
    }
    static void AddWings(Transform body,float k)
    {
        var motion=body.gameObject.AddComponent<DragonWingMotionV2>();motion.wings=new DragonWingMotionV2.Wing[2];
        for(int j=0;j<2;++j)
        {
            int s=j==0?-1:1;string id=s<0?"L":"R";
            Vector3 shoulderPos=V(s*0.45f,0.35f,0.62f)*k;
            Vector3 elbowPos=V(s*1.35f,0.7f,0.10f)*k;
            Vector3 wristPos=V(s*2.35f,0.78f,0.90f)*k;
            var shoulder=Joint("Wing_Shoulder_"+id,body,shoulderPos);
            var elbow=Joint("Wing_Elbow_"+id,shoulder,elbowPos-shoulderPos);
            var wrist=Joint("Wing_Wrist_"+id,elbow,wristPos-elbowPos);
            Segment(shoulder,elbow.localPosition,0.12f*k,scales);Segment(elbow,wrist.localPosition,0.085f*k,scales);
            Shape("Wrist joint",wrist,PrimitiveType.Sphere,Vector3.zero,Vector3.one*0.18f*k,scales);
            var target=Handle("Wing_Target_"+id,body,wristPos,Color.green);
            var pole=Handle("Wing_Pole_"+id,body,elbowPos+V(0,0.3f,-0.85f)*k,Color.magenta);
            var ik=wrist.gameObject.AddComponent<DragonFabrikV2>();ik.chainLength=2;ik.target=target;ik.pole=pole;
            var fingers=new Transform[4];var tips=new Transform[4];
            Vector3[] tipPositions={V(s*3.65f,0.6f,0.38f),V(s*3.2f,0.45f,-0.6f),V(s*2.28f,0.3f,-1.28f),V(s*1.23f,0.18f,-1.15f)};
            for(int i=0;i<4;++i)
            {
                Vector3 offset=tipPositions[i]*k-wristPos;
                fingers[i]=Joint("Wing_Finger_"+id+"_"+(i+1),wrist,Vector3.zero);
                Segment(fingers[i],offset,0.035f*k,scales);
                tips[i]=Joint("Tip",fingers[i],offset);
                Spike("Wing claw",tips[i],Vector3.zero,offset.normalized*0.11f*k,0.025f*k,horn);
            }
            var anchor=Joint("Wing_Trailing_Anchor_"+id,body,V(s*0.42f,0.2f,-1.02f)*k);
            SkinWing(body,id,shoulder,elbow,wrist,tips,anchor);
            motion.wings[j]=new DragonWingMotionV2.Wing{shoulder=shoulder,target=target,pole=pole,fingers=fingers,side=s,targetRest=target.localPosition,poleRest=pole.localPosition,targetRestRotation=target.localRotation,fingerRest=new[]{Quaternion.identity,Quaternion.identity,Quaternion.identity,Quaternion.identity}};
        }
    }
    static BoneWeight Weight(int i)=>new BoneWeight{boneIndex0=i,weight0=1};
    static void SkinWing(Transform body,string id,Transform shoulder,Transform elbow,Transform wrist,Transform[] tips,Transform anchor)
    {
        Transform[] bones={shoulder,elbow,wrist,tips[0],tips[1],tips[2],tips[3],anchor};
        var t=Joint("Wing_Membrane_"+id,body,Vector3.zero);
        var vertices=new List<Vector3>();var weights=new List<BoneWeight>();var tri=new List<int>();
        for(int i=0;i<bones.Length;++i){vertices.Add(t.InverseTransformPoint(bones[i].position));weights.Add(Weight(i));}
        tri.AddRange(new[]{0,1,7,1,2,7});
        for(int a=3;a<=6;++a)
        {
            int b=a+1;int mid=vertices.Count;
            vertices.Add((vertices[a]+vertices[b])*0.4f+vertices[2]*0.2f);
            weights.Add(new BoneWeight{boneIndex0=a,weight0=0.4f,boneIndex1=b,weight1=0.4f,boneIndex2=2,weight2=0.2f});
            tri.AddRange(new[]{2,a,mid,2,mid,b});
        }
        int count=vertices.Count;int[] front=tri.ToArray();
        vertices.AddRange(vertices.ToArray());weights.AddRange(weights.ToArray());
        for(int i=0;i<front.Length;i+=3)tri.AddRange(new[]{front[i]+count,front[i+2]+count,front[i+1]+count});
        var mesh=new Mesh{name="Wing membrane "+id};mesh.SetVertices(vertices);mesh.SetTriangles(tri,0);mesh.boneWeights=weights.ToArray();
        Matrix4x4[] bindposes=new Matrix4x4[bones.Length];for(int i=0;i<bones.Length;++i)bindposes[i]=bones[i].worldToLocalMatrix*t.localToWorldMatrix;
        mesh.bindposes=bindposes;mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/WingMembrane_"+id+".asset"));
        var renderer=t.gameObject.AddComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.sharedMaterial=membrane;renderer.bones=bones;renderer.rootBone=body;
        renderer.localBounds=new Bounds(Vector3.zero,Vector3.one*12);renderer.updateWhenOffscreen=true;
    }
}
