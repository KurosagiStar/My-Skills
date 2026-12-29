#if UNITY_EDITOR
using System.Collections.Generic; using UnityEngine;
// Corre despues del Animator y antes de constraints y contactos: brazo derecho por IK y dedos cerrados.
[DefaultExecutionOrder(-20000)] public class Poser : MonoBehaviour {
  public Director d; public float w, goal; public Vector3 hand=new Vector3(.27f,1.12f,.36f); public Quaternion tilt=Quaternion.identity; public Vector3? world; Transform ua,la,h; Quaternion hr; List<(Transform t,Quaternion l)> f=new List<(Transform,Quaternion)>();
  static readonly Quaternion Q=Quaternion.AngleAxis(-90,Vector3.forward)*Quaternion.AngleAxis(-90,Vector3.up);
  Quaternion[] rest; const int F0=(int)HumanBodyBones.RightIndexProximal,F1=(int)HumanBodyBones.RightLittleDistal;
  void Awake(){ var a=d.A.GetComponent<Animator>(); hr=Quaternion.Inverse(d.A.rotation)*a.GetBoneTransform(HumanBodyBones.RightHand).rotation; rest=new Quaternion[F1-F0+1]; for(int b=F0;b<=F1;b++){ var t=a.GetBoneTransform((HumanBodyBones)b); if(t) rest[b-F0]=t.localRotation; } }
  public void Init(){ var a=d.A.GetComponent<Animator>(); ua=a.GetBoneTransform(HumanBodyBones.RightUpperArm); la=a.GetBoneTransform(HumanBodyBones.RightLowerArm); h=a.GetBoneTransform(HumanBodyBones.RightHand); for(int b=F0;b<=F1;b++){ var t=a.GetBoneTransform((HumanBodyBones)b); if(t) f.Add((t,rest[b-F0])); } }
  public Transform Hand=>h;
  void LateUpdate(){ w=Mathf.MoveTowards(w,goal,Time.deltaTime*2.2f); if(w<=0||!h) return; float k=Mathf.SmoothStep(0,1,w); var R=d.A.rotation*tilt*Q; var T=Vector3.Lerp(h.position,world??d.A.TransformPoint(hand),k); var hq=Quaternion.Slerp(h.rotation,R*hr,k);
    float a=Vector3.Distance(ua.position,la.position),b=Vector3.Distance(la.position,h.position); var to=T-ua.position; float L=Mathf.Clamp(to.magnitude,.05f,a+b-.002f); var dir=to.normalized; var pole=(d.A.right*.6f-d.A.up-d.A.forward*.2f).normalized; var n=Vector3.ProjectOnPlane(pole,dir).normalized; float c=Mathf.Clamp((a*a+L*L-b*b)/(2*a*L),-1,1); var el=ua.position+dir*(a*c)+n*(a*Mathf.Sqrt(1-c*c));
    ua.rotation=Quaternion.FromToRotation(la.position-ua.position,el-ua.position)*ua.rotation; la.rotation=Quaternion.FromToRotation(h.position-la.position,ua.position+dir*L-la.position)*la.rotation; h.rotation=hq;
    var D=hq*Quaternion.Inverse(hr); foreach(var x in f){ x.t.localRotation=Quaternion.Slerp(x.t.localRotation,x.l,k); } foreach(var x in f) x.t.rotation=Quaternion.AngleAxis(62*k,D*Vector3.back)*x.t.rotation; }
}
#endif
