using UnityEngine;

public class DragonWingMotionV2 : MonoBehaviour
{
    [System.Serializable]
    public class Wing
    {
        public Transform shoulder, target, pole;
        public Transform[] fingers;
        public float side;
        public Vector3 targetRest, poleRest;
        public Quaternion targetRestRotation;
        public Quaternion[] fingerRest;
    }
    public Wing[] wings;
    public bool animateWings = true;
    [Range(0, 60)] public float amplitude = 32;
    [Min(0)] public float frequency = 0.75f;
    [Range(0,1)] public float fold = 0;
    [Range(0,1)] public float fingerCurl = 0;
    float phaseAngle;

    void Update()
    {
        if (!animateWings || wings == null) return;
        phaseAngle += Time.deltaTime*frequency*2*Mathf.PI;
        float phase = phaseAngle;
        foreach(Wing w in wings)
        {
            if(w == null || !w.shoulder || !w.target || !w.pole) continue;
            Vector3 pivot=w.shoulder.localPosition;
            Quaternion flap=Quaternion.AngleAxis(w.side*amplitude*Mathf.Sin(phase)*(1-fold),Vector3.forward);
            Quaternion sweep=Quaternion.AngleAxis(w.side*55*fold,Vector3.up);
            Vector3 offset=w.targetRest-pivot;
            w.target.localPosition=pivot+sweep*flap*offset*Mathf.Lerp(1f,0.56f,fold);
            w.pole.localPosition=pivot+sweep*flap*(w.poleRest-pivot);
            w.target.localRotation=sweep*flap*w.targetRestRotation;
            if(w.fingers == null || w.fingerRest == null) continue;
            for(int i=0;i<w.fingers.Length && i<w.fingerRest.Length;++i)
                if(w.fingers[i]) w.fingers[i].localRotation=Quaternion.AngleAxis(-w.side*(i+1)*(9*fold+12*fingerCurl),Vector3.up)*w.fingerRest[i];
        }
    }
}
