#if UNITY_EDITOR
using System; using System.Collections; using System.Collections.Generic; using System.Diagnostics; using System.IO; using UnityEngine; using UnityEngine.UI; using VRC.SDK3.ClientSim; using VRC.SDKBase; using VRC.Udon;
[DefaultExecutionOrder(30000)] // EJEMPLO REAL (Truth or Dare). Reutilizable tal cual: grabacion, camaras, laser, robots, ClientSim. Propio de cada producto: Show() y todo lo que nombra TruthOrDareManager o sus variables.
public class Director : MonoBehaviour {
  public Camera cam; public GameObject[] pawns; public Material laserMat;
  const int FPS=30; int W=1920,H=1080; string outDir; RenderTexture rt; Texture2D tex; Process ff; bool rec; int frame; StreamWriter log;
  UdonBehaviour u; TruthOrDareManager g; VRCPlayerApi[] pl=new VRCPlayerApi[4]; Vector3[] goal=new Vector3[4]; Vector3[] pos=new Vector3[4]; float[] walk=new float[4]; float[] sp=new float[4]; bool[] off=new bool[4]; const float WALK=1.5f;
  int seenTurn=-99,seenState=-99; float virtEnd; LineRenderer laser; Transform dot; Vector3 aim,aimGoal; bool laserOn; Transform hover;
  Transform localT; bool pose; bool posed; Vector3 cp,cl; float fov=60; Vector3 cp2,cl2; float camSpeed=2; bool fast;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Pre(){ var s=ClientSimSettings.Instance; s.customLocalPlayerName="Alex"; s.hideMenuOnLaunch=true; s.showDesktopReticle=false; s.showTooltips=false; s.setTargetFrameRate=false; s.localPlayerIsMaster=true; s.enableClientSim=true; s.spawnPlayer=true; }
  T V<T>(string n)=>(T)u.GetProgramVariable(n);
  void Awake(){ var a=Environment.GetCommandLineArgs(); outDir=a[Array.IndexOf(a,"-out")+1]; fast=Array.IndexOf(a,"-fast")>=0; if(fast){W=640;H=360;} Directory.CreateDirectory(outDir); Time.captureFramerate=FPS; Application.runInBackground=true; }
  IEnumerator Start(){ log=new StreamWriter(outDir+"/events.txt"){AutoFlush=true};
    g=FindObjectOfType<TruthOrDareManager>(true); u=g.GetComponent<UdonBehaviour>();
    laser=new GameObject("Laser").AddComponent<LineRenderer>(); laser.sharedMaterial=laserMat; laser.startWidth=.004f; laser.endWidth=.008f; laser.enabled=false;
    dot=GameObject.CreatePrimitive(PrimitiveType.Sphere).transform; dot.localScale=Vector3.one*.035f; dot.GetComponent<Renderer>().sharedMaterial=laserMat; Destroy(dot.GetComponent<Collider>()); dot.gameObject.SetActive(false);
    float t0=Time.realtimeSinceStartup; while(Networking.LocalPlayer==null||!Networking.LocalPlayer.IsValid()||Time.time<1.5f){ if(Time.realtimeSinceStartup-t0>60){Fail("no local player");yield break;} yield return null; }
    pl[0]=Networking.LocalPlayer; for(int i=1;i<4;i++) ClientSimMain.SpawnRemotePlayer(pawns[i].name.Substring(5)); yield return null; yield return null;
    var all=new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()]; VRCPlayerApi.GetPlayers(all); foreach(var p in all) for(int i=0;i<4;i++) if(p.displayName.EndsWith(pawns[i].name.Substring(5))||p.displayName.Contains(pawns[i].name.Substring(5))) pl[i]=p;
    foreach(var p in all) log.WriteLine("# player "+p.playerId+" "+p.displayName);
    foreach(var p in pl){ if(p==null){Fail("missing player");yield break;} foreach(var r in p.gameObject.GetComponentsInChildren<Renderer>(true)) r.enabled=false; foreach(var c in p.gameObject.GetComponentsInChildren<CharacterController>(true)) c.enabled=false; }
    foreach(var mb in pl[0].gameObject.GetComponentsInChildren<MonoBehaviour>(true)) if(mb.GetType().Name=="ClientSimPlayerController"){ mb.enabled=false; localT=mb.transform; }
    foreach(var c in FindObjectsOfType<Camera>()) if(c!=cam) c.enabled=false;
    foreach(var c in FindObjectsOfType<Canvas>(true)) if(!c.transform.IsChildOf(g.transform)) c.enabled=false;
    pos[0]=goal[0]=new Vector3(1.9f,0,-4.6f); pos[1]=goal[1]=new Vector3(-4.2f,0,.9f); pos[2]=goal[2]=new Vector3(4.6f,0,1.4f); pos[3]=goal[3]=new Vector3(-3.4f,0,4.4f);
    yield return Wait(.8f); StartCoroutine(Guard(Show()));
  }
  IEnumerator Guard(IEnumerator e){ while(true){ object c; try{ if(!e.MoveNext())break; c=e.Current; }catch(Exception x){ Fail(x.ToString()); yield break; } yield return c; } StopRec(); log.WriteLine("DONE"); UnityEditor.EditorApplication.Exit(0); }
  void Fail(string m){ log.WriteLine("FAIL "+m); StopRec(); UnityEditor.EditorApplication.Exit(3); }
  WaitForSeconds Wait(float s)=>new WaitForSeconds(s);
  int Id(int i)=>pl[i].playerId;
  void Ev(string s){ log.WriteLine((frame/(float)FPS).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" "+s); }
  void Order(int first,params int[] rest){ var cur=new List<int>(V<int[]>("participants")); int before=cur.Count; var n=new List<int>{Id(first)}; foreach(var r in rest) if(cur.Contains(Id(r))) n.Add(Id(r)); foreach(var c in cur) if(!n.Contains(c)) n.Add(c); u.SetProgramVariable("participants",n.ToArray()); u.SetProgramVariable("turnIndex",0); u.SendCustomEvent("_onDeserialization"); }
  // Remote players cannot click in ClientSim: their choice is written to the synced state the owner would publish.
  void RemoteChoice(int who,bool dare,int prompt){ u.SetProgramVariable("choice",dare?2:1); u.SetProgramVariable("state",2); u.SetProgramVariable("promptIndex",prompt); u.SetProgramVariable("lastPlayer",Id(who)); u.SetProgramVariable("lastAction",dare?2:1); u.SetProgramVariable("timerRunning",true); virtEnd=Time.time+60; seenState=2; u.SetProgramVariable("turnEndTime",Networking.GetServerTimeInSeconds()+60.0); u.SendCustomEvent("_onDeserialization"); Ev("click"); }
  void Next(int who,params int[] rest){ var n=new List<int>{Id(who)}; foreach(var r in rest) n.Add(Id(r)); /* rotate so logic advances onto who */ var cur=n.ToArray(); var arr=new int[cur.Length]; arr[0]=cur[cur.Length-1]; Array.Copy(cur,0,arr,1,cur.Length-1); u.SetProgramVariable("participants",arr); u.SetProgramVariable("turnIndex",0); }
  void EndTurn(){ virtEnd=Time.time-.01f; }
  IEnumerator Click(GameObject b){ hover=b.transform; aimGoal=Center(b); yield return Wait(.75f); var btn=b.GetComponentInChildren<Button>(true); if(btn==null)btn=b.GetComponentInParent<Button>(); var s=btn.transform.localScale; btn.transform.localScale=s*.94f; Ev("click"); yield return Wait(.1f); btn.transform.localScale=s; btn.onClick.Invoke(); yield return Wait(.3f); }
  Vector3 Center(GameObject b){ var c=new Vector3[4]; ((RectTransform)b.transform).GetWorldCorners(c); return (c[0]+c[2])*.5f; }
  void Cut(Vector3 p,Vector3 l,float f){ cp=cp2=p; cl=cl2=l; fov=f; } void Move(Vector3 p,Vector3 l,float s){ cp2=p; cl2=l; camSpeed=s; }
  IEnumerator Show(){
    var P=new Vector3(0,1.5f,0);
    Cut(new Vector3(-2.1f,2.5f,-5.7f),new Vector3(.1f,1.2f,0),50); StartRec(); Ev("scene join"); Move(new Vector3(-1.3f,2.2f,-4.9f),new Vector3(.1f,1.25f,0),.7f);
    yield return Wait(.8f); goal[0]=new Vector3(1.05f,0,-2.3f); yield return Wait(2.6f); Shot("01_waiting");
    goal[1]=new Vector3(-2.2f,0,.1f); float t=Time.time; while(V<int[]>("participants").Length<2&&Time.time-t<6) yield return null; Order(1,0);
    goal[2]=new Vector3(2.3f,0,1.1f); yield return Wait(.6f); goal[3]=new Vector3(-1.4f,0,2.0f); yield return Wait(2.8f); Order(1,2,3,0); yield return Wait(.3f); Shot("02_players");
    Ev("scene turn"); Cut(new Vector3(1.15f,1.62f,-2.6f),new Vector3(0,1.48f,0),50); Move(new Vector3(1.05f,1.6f,-2.35f),new Vector3(0,1.48f,0),.6f); pawns[0].SetActive(false); yield return Wait(1.4f);
    RemoteChoice(1,false,PT); yield return Wait(.2f); Shot("03_truth"); yield return Wait(3f);
    Next(0,2,3,1); EndTurn(); yield return Wait(.6f); Ev("scene mine"); laserOn=true; aim=aimGoal=new Vector3(1.0f,.95f,-.3f); yield return Wait(1f); Shot("04_your_turn");
    u.SetProgramVariable("dareDeck",Deck()); u.SetProgramVariable("dareDeckPosition",0);
    yield return Click(g.dareButton); Shot("05_dare"); yield return Wait(2.9f);
    Next2(2); yield return Click(g.doneButton); yield return Wait(1f);
    Ev("scene language"); var lang=g.languageButtonText.gameObject; var lb=g.languageButtonText.GetComponentInParent<Button>().gameObject; yield return Click(lb); yield return Wait(.6f); RemoteChoice(2,false,PT2); yield return Wait(.2f); Shot("06_spanish"); yield return Wait(1.9f); yield return Click(lb); yield return Wait(1.9f);
    laserOn=false; pawns[0].SetActive(true); Ev("scene leave"); Cut(new Vector3(-1.5f,2.2f,-4.9f),new Vector3(.3f,1.2f,0),52); Move(new Vector3(-1.9f,2.4f,-5.1f),new Vector3(.4f,1.2f,0),.5f); yield return Wait(.5f); goal[2]=new Vector3(4.0f,0,4.4f); yield return Wait(3f); Shot("07_leave");
    StopRec();
    foreach(var p in pawns)p.SetActive(false); goal[0]=pos[0]=new Vector3(-.8f,0,-2.7f); yield return Wait(2f);
    // Panel suelto para la portada: sin jugadores, suelo, aro ni niebla (se une con alpha.py)
    goal[2]=pos[2]=new Vector3(2.3f,0,1.1f); yield return Wait(1.5f); var env=GameObject.Find("Env"); Next(0,2,3,1); EndTurn(); yield return Wait(.6f); u.SetProgramVariable("panelFacesPlayer",false); var pr=g.panel.rotation; g.panel.rotation=Quaternion.Euler(0,-7,0); env.SetActive(false); g.ring.enabled=false; RenderSettings.fog=false;
    Cut(new Vector3(0,1.35f,-4.3f),new Vector3(0,1.3f,0),40); yield return null; yield return null; Still2("cover_panel",4096);
    env.SetActive(true); g.ring.enabled=true; RenderSettings.fog=true; g.panel.rotation=pr; u.SetProgramVariable("panelFacesPlayer",true); yield return Wait(.3f);
    // Zone options, re-running the script's own Start with other settings
    Cut(new Vector3(-4.6f,3.6f,-5.0f),new Vector3(0,.6f,.3f),58); yield return null; Still("08_zone_circle",3840,2160,false);
    u.SetProgramVariable("zoneShape",1); u.SetProgramVariable("squareWidth",8f); u.SetProgramVariable("squareLength",5f); u.SetProgramVariable("panelMode",1); u.SetProgramVariable("fixedPosition",new Vector3(0,1.65f,2.5f)); u.SendCustomEvent("_start"); yield return Wait(.6f); Still("09_zone_square",3840,2160,false);
  }
  int PT=>0; int PT2=>1; int[] Deck(){ var d=new int[g.daresEnglish.Length]; for(int i=0;i<d.Length;i++) d[i]=(i+DareFirst)%d.Length; return d; } const int DareFirst=0;
  void Next2(int who){ int[] a={Id(0),Id(who),Id(3),Id(1)}; u.SetProgramVariable("participants",a); u.SetProgramVariable("turnIndex",0); u.SendCustomEvent("_onDeserialization"); }
  void Update(){ if(u==null||pl[3]==null) return; for(int i=0;i<4;i++){ if(posed&&i>0){ (pl[i].gameObject.transform).position=pos[i]; continue; } var d=goal[i]-pos[i]; bool m=d.magnitude>.01f; pos[i]=Vector3.MoveTowards(pos[i],goal[i],Time.deltaTime*WALK); walk[i]=m?walk[i]+Time.deltaTime*11:0; (i==0&&localT!=null?localT:pl[i].gameObject.transform).position=pos[i];
      var tr=pawns[i].transform; tr.position=pos[i]; sp[i]=Mathf.MoveTowards(sp[i],m?1:0,Time.deltaTime*5); var an=tr.GetComponentInChildren<Animator>(); if(an!=null){ an.SetFloat("Speed",sp[i]); if(!off[i]){off[i]=true; an.Play(0,0,i*.27f);} } var look=m?d:-pos[i]; if(pose)look=cp-pos[i]; look.y=0; tr.rotation=Quaternion.Slerp(tr.rotation,Quaternion.LookRotation(look),Time.deltaTime*8); } }
  void LateUpdate(){ if(u==null||pl[3]==null) return;
    int tn=V<int>("turnNumber"),st=V<int>("state"); if(tn!=seenTurn||st!=seenState){ if(tn!=seenTurn&&st==1&&rec){ var pa=V<int[]>("participants"); int ti=V<int>("turnIndex"); Ev(ti>=0&&pa[ti]==Id(0)?"myturn":"turn"); } seenTurn=tn; seenState=st; virtEnd=Time.time+(st==1?30:60); }
    u.SetProgramVariable("turnEndTime",Networking.GetServerTimeInSeconds()+(double)(virtEnd-Time.time));
    float k=1-Mathf.Exp(-camSpeed*Time.deltaTime); cp=Vector3.Lerp(cp,cp2,k); cl=Vector3.Lerp(cl,cl2,k); cam.transform.position=cp; cam.transform.LookAt(cl); cam.fieldOfView=fov;
    Pose();
    foreach(var p in pawns){ var tag=p.transform.Find("Tag"); tag.rotation=Quaternion.LookRotation(tag.position-cp); }
    laser.enabled=laserOn; dot.gameObject.SetActive(laserOn); if(laserOn){ aim=Vector3.Lerp(aim,aimGoal,1-Mathf.Exp(-8*Time.deltaTime)); var tip=aim-cam.transform.forward*.02f; laser.SetPosition(0,cam.transform.TransformPoint(new Vector3(.32f,-.36f,.5f))); laser.SetPosition(1,tip); dot.position=tip; }
    if(rec){ Render(rt,tex); var b=tex.GetRawTextureData(); ff.StandardInput.BaseStream.Write(b,0,b.Length); frame++; } }
  void Render(RenderTexture r,Texture2D t){ Canvas.ForceUpdateCanvases(); cam.targetTexture=r; cam.Render(); RenderTexture.active=r; t.ReadPixels(new Rect(0,0,r.width,r.height),0,0); RenderTexture.active=null; }
  RenderTexture RT(int w,int h)=>new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=8};
  void StartRec(){ rt=RT(W,H); tex=new Texture2D(W,H,TextureFormat.RGBA32,false); ff=Process.Start(new ProcessStartInfo("ffmpeg","-v error -y -f rawvideo -pix_fmt rgba -s "+W+"x"+H+" -r "+FPS+" -i - -vf vflip -c:v libx264 -preset veryfast -crf 14 -pix_fmt yuv420p \""+outDir+"/raw.mp4\""){UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true}); rec=true; }
  void StopRec(){ if(!rec)return; rec=false; ff.StandardInput.Close(); ff.WaitForExit(); Ev("end"); }
  void Still2(string n,int w){ var o=cam.backgroundColor; cam.backgroundColor=Color.black; Still0(n+"_k",w); cam.backgroundColor=Color.white; Still0(n+"_w",w); cam.backgroundColor=o; }
  void Pose(){ if(!posed)return; pawns[1].transform.position=new Vector3(-.86f,-.12f,-1.3f); pawns[2].transform.position=new Vector3(.86f,-.12f,-1.3f); pawns[1].transform.rotation=Quaternion.Euler(0,166,0); pawns[2].transform.rotation=Quaternion.Euler(0,194,0); }
  void Still0(string n,int w){ Pose(); if(fast)w=1024; var r=RT(w,w); var t=new Texture2D(w,w,TextureFormat.RGB24,false); Render(r,t); File.WriteAllBytes(outDir+"/"+n+".png",t.EncodeToPNG()); cam.targetTexture=null; r.Release(); Destroy(t); }
  void Shot(string n){ Still(n,fast?960:3840,fast?540:2160,false); }
  void Still(string n,int w,int h,bool alpha){ if(fast&&w>1024){h=h*1024/w;w=1024;} var r=RT(w,h); var t=new Texture2D(w,h,TextureFormat.RGBA32,false); var bg=cam.backgroundColor; if(alpha)cam.backgroundColor=new Color(0,0,0,0); else cam.backgroundColor=new Color(bg.r,bg.g,bg.b,1); Render(r,t); cam.backgroundColor=bg; if(!alpha){ var px=t.GetPixels32(); for(int i=0;i<px.Length;i++)px[i].a=255; t.SetPixels32(px);} File.WriteAllBytes(outDir+"/"+n+".png",t.EncodeToPNG()); cam.targetTexture=null; r.Release(); Destroy(t); }
}
#endif
