// TEMPORAL: copiar a Assets/, ejecutar Tools > Fire Setup > Build and Test y borrar (usa UnityEditor, rompe la subida).
using System.Collections; using System.IO; using UnityEditor; using UnityEngine; using VRC.SDK3.Dynamics.PhysBone.Components; using VRC.Dynamics;
public class FireSetup : MonoBehaviour
{
    // ---- CONFIG ----
    const string Name = "Torch Fire";                 // nombre de los assets y del objeto
    const string Out = "Assets/MiAsset/Fire/";        // carpeta de salida, acaba en /
    const string Data = "C:/ruta/scratchpad/torch";   // salida de bake.py, sin extension
    const string Shots = "C:/ruta/scratchpad/shots/"; // capturas de la prueba
    const float Width = .17f;                         // ancho del volumen; la base de la llama mide ~1/3
    const float EmberRate = 5;                        // chispas por segundo, 0 = ninguna
    const string TargetPrefab = "";                   // prefab donde instalarla; vacio = solo crear el prefab
    const string TargetPath = "Torch/Flame";          // ruta del padre dentro de TargetPrefab
    // ----------------

    [MenuItem("Tools/Fire Setup/Build and Test")]
    static void Run()
    {
        Directory.CreateDirectory(Out); Directory.CreateDirectory(Shots); AssetDatabase.Refresh();
        var go = new GameObject(Name);
        Volume(go, FireMat()); if (EmberRate > 0) Embers(go, EmberRate);
        PrefabUtility.SaveAsPrefabAsset(go, Out + Name + ".prefab"); DestroyImmediate(go);
        if (TargetPrefab != "") Install();
        SessionState.SetBool("FireSetupTest", true);
        EditorApplication.EnterPlaymode();
    }
    static void Install()
    {
        var root = PrefabUtility.LoadPrefabContents(TargetPrefab);
        try
        {
            var parent = root.transform.Find(TargetPath);
            if (!parent) throw new System.Exception("No existe " + TargetPath + " en " + TargetPrefab);
            if (parent.Find(Name)) return;
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Out + Name + ".prefab"), parent);
            PrefabUtility.SaveAsPrefabAsset(root, TargetPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    // Repetir la ejecucion conserva los ajustes del material.
    static Material FireMat()
    {
        string tp = Out + Name + " Volume.asset", mp = Out + Name + ".mat";
        var t = AssetDatabase.LoadAssetAtPath<Texture3D>(tp);
        if (!t)
        {
            t = new Texture3D(384, 768, 48, TextureFormat.BC4, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixelData(File.ReadAllBytes(Data + ".bc4"), 0); t.Apply(false, true);
            AssetDatabase.CreateAsset(t, tp);
        }
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m) return m;
        m = new Material(Shader.Find("VRCFX/Fire Volume"));
        m.SetTexture("_Volume", t); m.SetFloat("_Density", JsonUtility.FromJson<Meta>(File.ReadAllText(Data + ".json")).density);
        AssetDatabase.CreateAsset(m, mp); AssetDatabase.SaveAssets();
        return m;
    }
    [System.Serializable] class Meta { public float density; }
    static Material SparkMat()
    {
        var p = Out + Name + " Spark.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m) return m;
        m = new Material(Shader.Find("Mobile/Particles/Additive")) { mainTexture = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd") };
        AssetDatabase.CreateAsset(m, p); return m;
    }
    static AnimationCurve Loose(float tip) => new AnimationCurve(new Keyframe(0, 1), new Keyframe(.5f, tip), new Keyframe(1, tip));
    static void Volume(GameObject go, Material mat)
    {
        float seg = Width * .65f;
        var bones = new Transform[3]; var parent = go.transform;
        for (int i = 0; i < 3; i++)
        {
            bones[i] = new GameObject("Flame Bone " + i).transform; bones[i].SetParent(parent, false);
            bones[i].localPosition = i == 0 ? Vector3.zero : Vector3.up * seg; parent = bones[i];
        }
        var path = Out + Name + " Bones.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
        mesh.Clear();
        mesh.vertices = new[] { Vector3.zero, Vector3.up * seg, Vector3.up * seg * 2 };
        mesh.triangles = new[] { 0, 1, 2 };
        mesh.boneWeights = new[] { new BoneWeight { boneIndex0 = 0, weight0 = 1 }, new BoneWeight { boneIndex0 = 1, weight0 = 1 }, new BoneWeight { boneIndex0 = 2, weight0 = 1 } };
        mesh.bindposes = System.Array.ConvertAll(bones, b => b.worldToLocalMatrix);
        var bounds = new Bounds(Vector3.zero, Vector3.one * Width * 5); mesh.bounds = bounds;
        EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssets();
        var r = go.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = mesh; r.bones = bones; r.rootBone = bones[0]; r.sharedMaterial = mat;
        r.localBounds = bounds; r.quality = SkinQuality.Bone1;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        var pb = go.AddComponent<VRCPhysBone>();
        pb.version = VRCPhysBoneBase.Version.Version_1_1; pb.rootTransform = bones[0];
        pb.pull = .4f; pb.pullCurve = Loose(.25f); pb.spring = .3f; pb.stiffness = 0; pb.gravity = -1; pb.gravityFalloff = 0; pb.immobile = 0; pb.radius = 0;
        pb.allowCollision = pb.allowGrabbing = pb.allowPosing = VRCPhysBoneBase.AdvancedBool.False;
    }
    [RuntimeInitializeOnLoadMethod]
    static void Boot()
    {
        if (!SessionState.GetBool("FireSetupTest", false)) return;
        SessionState.SetBool("FireSetupTest", false);
        new GameObject("Fire Setup Test").AddComponent<FireSetup>();
    }
    // Quieta, agitada, parada, caminando, parada, en horizontal, y vista desde arriba.
    IEnumerator Start()
    {
        Time.captureFramerate = 60; var at = new Vector3(500, 0, 500); var log = new System.Text.StringBuilder();
        var hand = new GameObject("Hand").transform;
        var fire = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Out + Name + ".prefab"), hand, false).transform;
        fire.localPosition = Vector3.up * .12f; // se balancea desde la mano
        var tip = System.Array.Find(fire.GetComponentsInChildren<Transform>(), x => x.name == "Flame Bone 2");
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.06f, .07f, .09f); cam.fieldOfView = 34; cam.nearClipPlane = .01f; cam.farClipPlane = 20 * Width + 5;
        cam.targetTexture = new RenderTexture(360, 480, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var tex = new Texture2D(360, 480, TextureFormat.RGB24, false);
        float bent = 0, end = 0;
        for (int f = 0; f < 390; f++)
        {
            float s = f / 60f, x = 0, walk = 0, tilt = 0;
            if (s > 1 && s < 2.5f) { x = Mathf.Sin((s - 1) * Mathf.PI * 2 / 1.5f * 2) * .22f; tilt = -x * 120; }
            if (s > 3) walk = Mathf.Min(s - 3, 1) * 2.5f;
            if (s > 4.6f) tilt = -90 * Mathf.SmoothStep(0, 1, (s - 4.6f) / .3f);
            var o = at + Vector3.right * walk;
            hand.SetPositionAndRotation(o + Vector3.right * x, Quaternion.Euler(0, 0, tilt));
            var rot = Quaternion.Euler(s > 5.5f ? 75 : 0, 0, 0);
            cam.transform.SetPositionAndRotation(o + Vector3.up * .15f - rot * Vector3.forward * Width * 7.4f, rot);
            yield return null; // no WaitForEndOfFrame: no llega si la pestana Game esta oculta
            float angle = Vector3.Angle(tip.position - fire.position, Vector3.up); log.AppendLine($"{f} {angle:F1}");
            if (s > 1 && s < 2.5f) bent = Mathf.Max(bent, angle); end = angle;
            if (f % 2 == 1) continue;
            cam.Render(); RenderTexture.active = cam.targetTexture; tex.ReadPixels(new Rect(0, 0, 360, 480), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes($"{Shots}{f / 2:000}.png", tex.EncodeToPNG());
        }
        // Copias instaladas en los avatares, despues de VRCFury / NDMF.
        foreach (var pb in FindObjectsOfType<VRCPhysBone>(true)) if (pb.name == Name && pb.transform.root != pb.transform)
        {
            var r = pb.GetComponent<SkinnedMeshRenderer>(); var path = ""; for (var x = pb.transform; x; x = x.parent) path = "/" + x.name + path;
            log.AppendLine($"AVATAR {path} active={pb.gameObject.activeInHierarchy} shader={r.sharedMaterial.shader.name} bones={System.Array.TrueForAll(r.bones, b => b)}");
        }
        log.Insert(0, $"{(bent > 15 && end < 5 ? "OK" : "FALLO")} doblado al agitar={bent:F0} grados, vuelve a vertical={end:F1} grados\n");
        File.WriteAllText(Shots + "result.txt", log.ToString());
        Time.captureFramerate = 0; EditorApplication.ExitPlaymode();
    }
    static ParticleSystem PS(GameObject go, Material mat, float life, float rate, int max, ParticleSystemSimulationSpace space)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.startLifetime = life; m.startSpeed = 0; m.maxParticles = max; m.simulationSpace = space;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy; m.playOnAwake = true; m.loop = true; m.duration = 5;
        var e = ps.emission; e.rateOverTime = rate;
        var s = ps.shape; s.enabled = false;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 5;
        return ps;
    }

    static GameObject Child(GameObject p, string n) { var g = new GameObject(n); g.transform.SetParent(p.transform, false); return g; }

    static void Fade(ParticleSystem ps, params (float a, float t)[] keys)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1, .5f, .3f), 0), new GradientColorKey(Color.white, keys[1].t), new GradientColorKey(Color.white, keys[2].t), new GradientColorKey(new Color(1, .5f, .3f), 1) }, System.Array.ConvertAll(keys, k => new GradientAlphaKey(k.a, k.t)));
        var c = ps.colorOverLifetime; c.enabled = true; c.color = g;
    }

    static void Embers(GameObject p, float rate)
    {
        var ps = PS(Child(p, "Embers"), SparkMat(), 1, rate, 40, ParticleSystemSimulationSpace.World);
        var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.3f); m.startSize = new ParticleSystem.MinMaxCurve(.004f, .009f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .35f, .06f), new Color(1, .6f, .2f));
        var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1.5f; r.velocityScale = .01f;
        var s = ps.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = Width * .15f;
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
        v.x = v.z = new ParticleSystem.MinMaxCurve(-.04f, .04f); v.y = new ParticleSystem.MinMaxCurve(.25f, .55f);
        var n = ps.noise; n.enabled = true; n.strength = .05f; n.frequency = 2.5f;
        Fade(ps, (0, 0), (1, .1f), (1, .6f), (0, 1));
    }
}
