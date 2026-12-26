using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class Setup {
  static Material M(string n, Color c, float gloss=0.3f, float metal=0f, Color? em=null){
    AssetDatabase.DeleteAsset("Assets/Showcase/"+n+".mat"); var m=new Material(Shader.Find("Standard")); m.color=c; m.SetFloat("_Glossiness",gloss); m.SetFloat("_Metallic",metal);
    if(em.HasValue){m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",em.Value); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;}
    AssetDatabase.CreateAsset(m,"Assets/Showcase/"+n+".mat"); return m; }
  static GameObject Prim(PrimitiveType t,Transform p,Vector3 pos,Vector3 s,Material m,Vector3 rot=default){
    var g=GameObject.CreatePrimitive(t); Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(p,false);
    g.transform.localPosition=pos; g.transform.localScale=s; g.transform.localEulerAngles=rot; g.GetComponent<Renderer>().sharedMaterial=m; if(t==PrimitiveType.Sphere) g.GetComponent<MeshFilter>().sharedMesh=Ball(); return g; }
  static Mesh ball; static Mesh Ball(){ if(ball!=null) return ball; int U=128,R=64; var v=new Vector3[(U+1)*(R+1)]; var tr=new System.Collections.Generic.List<int>(); for(int y=0;y<=R;y++)for(int x=0;x<=U;x++){ float a=Mathf.PI*2*x/U,b=Mathf.PI*y/R; v[y*(U+1)+x]=new Vector3(Mathf.Cos(a)*Mathf.Sin(b),Mathf.Cos(b),Mathf.Sin(a)*Mathf.Sin(b))*.5f; if(x<U&&y<R){ int i=y*(U+1)+x; tr.AddRange(new[]{i,i+1,i+U+1,i+1,i+U+2,i+U+1}); } }
    ball=new Mesh{vertices=v}; ball.triangles=tr.ToArray(); var n=new Vector3[v.Length]; for(int i=0;i<n.Length;i++) n[i]=v[i].normalized; ball.normals=n; AssetDatabase.DeleteAsset("Assets/Showcase/ball.asset"); AssetDatabase.CreateAsset(ball,"Assets/Showcase/ball.asset"); return ball; }
  static RuntimeAnimatorController ctl; static Sprite plate;
  static AnimationClip Clip(string f){ foreach(var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Robot/Walk/"+f)) if(o is AnimationClip c&&!c.name.StartsWith("__")) return c; throw new System.Exception("no clip "+f); }
  static void Prep(){
    var walkRM=Clip("HumanM@Walk01_Forward [RM].fbx"); var walk=Clip("HumanM@Walk01_Forward.fbx"); var idle=Clip("HumanM@Idle01.fbx"); Debug.Log("PROGRAM walk "+walkRM.averageSpeed+" len "+walk.length+" human "+walk.isHumanMotion+" loop "+walk.isLooping+" idle "+idle.length+" loop "+idle.isLooping);
    AssetDatabase.DeleteAsset("Assets/Showcase/robot.controller"); var c=UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath("Assets/Showcase/robot.controller"); c.AddParameter("Speed",AnimatorControllerParameterType.Float);
    UnityEditor.Animations.BlendTree bt; c.CreateBlendTreeInController("Move",out bt); bt.blendParameter="Speed"; bt.useAutomaticThresholds=false; c.AddParameter(new AnimatorControllerParameter{name="Sway",type=AnimatorControllerParameterType.Float,defaultFloat=.35f}); var st=bt.CreateBlendTreeChild(0); st.blendParameter="Sway"; st.useAutomaticThresholds=false; st.AddChild(AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Robot/Anim/proxy_stand_still.anim"),0); st.AddChild(idle,1); bt.AddChild(walk,1); var ch=bt.children; ch[0].threshold=0; ch[1].threshold=1; ch[1].timeScale=.77f; bt.children=ch; ctl=c;
    int w=256,h=64; var tx=new Texture2D(w,h,TextureFormat.RGBA32,false); for(int y=0;y<h;y++)for(int x=0;x<w;x++){ float r=30,dx=Mathf.Max(0,Mathf.Abs(x-127.5f)-(127.5f-r)),dy=Mathf.Max(0,Mathf.Abs(y-31.5f)-(31.5f-r)); tx.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(r-Mathf.Sqrt(dx*dx+dy*dy)+.5f))); }
    System.IO.File.WriteAllBytes("Assets/Showcase/plate.png",tx.EncodeToPNG()); AssetDatabase.ImportAsset("Assets/Showcase/plate.png"); var ti=(TextureImporter)AssetImporter.GetAtPath("Assets/Showcase/plate.png"); ti.textureType=TextureImporterType.Sprite; ti.spritePixelsPerUnit=320; ti.SaveAndReimport(); plate=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Showcase/plate.png");
    int n=1024; var g=new Texture2D(n,n,TextureFormat.RGB24,true); for(int y=0;y<n;y++)for(int x=0;x<n;x++){ int e=Mathf.Min(Mathf.Min(x,n-1-x),Mathf.Min(y,n-1-y)); int q=Mathf.Min(x%256,y%256); float v=e<5?.40f:(q<2?.60f:.68f); g.SetPixel(x,y,new Color(v,v,v*1.02f)); }
    System.IO.File.WriteAllBytes("Assets/Showcase/grid.png",g.EncodeToPNG()); AssetDatabase.ImportAsset("Assets/Showcase/grid.png"); var gi=(TextureImporter)AssetImporter.GetAtPath("Assets/Showcase/grid.png"); gi.anisoLevel=16; gi.filterMode=FilterMode.Trilinear; gi.SaveAndReimport(); }
  static GameObject Pawn(string n){
    var r=new GameObject("Pawn_"+n).transform; var g=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.vrchat.worlds/Integrations/ClientSim/Runtime/Resources/ClientSim/Avatars/VRC_Utility_FullBody/Avatar_Utility.fbx")); g.name="Robot"; g.transform.SetParent(r,false);
    var an=g.GetComponent<Animator>(); an.runtimeAnimatorController=ctl; an.applyRootMotion=false; an.cullingMode=AnimatorCullingMode.AlwaysAnimate; foreach(var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen=true;
    var t=new GameObject("Tag").AddComponent<TMPro.TextMeshPro>(); t.transform.SetParent(r,false); t.transform.localPosition=new Vector3(0,2.06f,0); t.transform.localScale=Vector3.one*.68f; t.text=n; t.fontSize=1.2f; t.alignment=TMPro.TextAlignmentOptions.Center; t.rectTransform.sizeDelta=new Vector2(2,.4f);
    var b=new GameObject("Plate").AddComponent<SpriteRenderer>(); b.sprite=plate; b.color=new Color(.09f,.10f,.12f,.85f); b.transform.SetParent(t.transform,false); b.transform.localPosition=new Vector3(0,0,.01f); b.sortingOrder=-1; return r.gameObject; }
  public static void Build(){
    PlayerSettings.colorSpace=ColorSpace.Linear;
    var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    var env=new GameObject("Env").transform;
    Prep(); var sky=new Color(.66f,.71f,.77f);
    var floor=M("floor",Color.white,.08f); floor.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Showcase/grid.png"); floor.mainTextureScale=new Vector2(400,400);
    Prim(PrimitiveType.Plane,env,Vector3.zero,new Vector3(80,1,80),floor);
    var sun=new GameObject("Sun").AddComponent<Light>(); sun.type=LightType.Directional; sun.transform.eulerAngles=new Vector3(52,28,0); sun.color=new Color(1,.97f,.92f); sun.intensity=.95f; sun.shadows=LightShadows.Soft; sun.shadowStrength=.6f;
    RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogDensity=.028f; RenderSettings.fogColor=sky; RenderSettings.skybox=null;
    RenderSettings.ambientMode=AmbientMode.Trilight; RenderSettings.ambientSkyColor=new Color(.62f,.67f,.74f); RenderSettings.ambientEquatorColor=new Color(.52f,.55f,.6f); RenderSettings.ambientGroundColor=new Color(.36f,.36f,.38f);
    QualitySettings.shadowDistance=30; QualitySettings.shadows=ShadowQuality.All; QualitySettings.shadowResolution=ShadowResolution.VeryHigh; QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable; QualitySettings.skinWeights=SkinWeights.FourBones;
    QualitySettings.pixelLightCount=8;
    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/!System True or Dare/Truth or Dare.prefab");
    var game=(GameObject)PrefabUtility.InstantiatePrefab(prefab); game.name="Truth or Dare";
    foreach(var c in game.GetComponentsInChildren<UnityEngine.UI.Button>(true)) Debug.Log("BTN "+c.name+" "+c.onClick.GetPersistentEventCount()+" "+(c.onClick.GetPersistentEventCount()>0?c.onClick.GetPersistentMethodName(0):""));
    var w=new GameObject("VRCWorld"); var d=w.AddComponent<VRC.SDK3.Components.VRCSceneDescriptor>(); w.transform.position=new Vector3(0,0,-5); d.spawns=new[]{w.transform};
    var cam=new GameObject("ShowCam").AddComponent<Camera>(); cam.enabled=false; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=sky; cam.farClipPlane=500; cam.nearClipPlane=.05f; cam.allowHDR=false;
    var dir=new GameObject("Director").AddComponent<Director>(); dir.cam=cam;
    dir.pawns=new[]{Pawn("Alex"),Pawn("Mia"),Pawn("Leo"),Pawn("Luna")};
    var lm=new Material(Shader.Find("Unlit/Color")); lm.color=new Color(.1f,.45f,1); AssetDatabase.CreateAsset(lm,"Assets/Showcase/laser.mat"); dir.laserMat=lm;
    EditorSceneManager.SaveScene(s,"Assets/Showcase/Show.unity"); AssetDatabase.SaveAssets(); Debug.Log("SETUP_OK");
  }
  public static void Compile(){ AssetDatabase.Refresh(); UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(); AssetDatabase.SaveAssets(); var pa=AssetDatabase.LoadAssetAtPath<UdonSharp.UdonSharpProgramAsset>("Assets/!System True or Dare/TruthOrDareManager.asset"); Debug.Log("PROGRAM "+(pa.SerializedProgramAsset!=null)+" "+(pa.SerializedProgramAsset!=null&&pa.SerializedProgramAsset.RetrieveProgram()!=null)); }
  public static void Play(){ Build(); Compile(); EditorSceneManager.OpenScene("Assets/Showcase/Show.unity"); EditorApplication.EnterPlaymode(); }
}
