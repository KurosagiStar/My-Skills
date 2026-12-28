#if UNITY_EDITOR
// Script de un solo uso: entra en Play Mode, ejecuta una secuencia de (parámetro, valor, segundos)
// con Gesture Manager y registra cada cambio de estado (efectos temporizados, gestos, Action, props),
// escribe Temp/sequence_test_result.txt, sale y se borra.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

[InitializeOnLoad]
static class SequenceTest
{
    // ===== CONFIG =====
    // Gesture Manager fuerza AlwaysAnimate y oculta fallos: en VRChat, un avatar sin mallas visibles deja de animarse.
    const AnimatorCullingMode Culling = AnimatorCullingMode.CullUpdateTransforms;
    const string AvatarName = "";       // vacío = el primer avatar activo
    // Los parámetros se buscan por nombre exacto o, si no, por sufijo: VRCFury los renombra a VF###_Nombre.
    static readonly (string, float, float)[] Seq = { ("toggle", 1, 1.5f), ("GestureLeft", 5, .5f), ("GestureLeft", 0, 1f), ("toggle", 0, 1.5f) };
    // Un paso "@algo" llama a Act() en vez de cambiar un parámetro.
    static readonly string[] Watch = { "Effect" };          // rutas de objetos a vigilar (* = audio sonando)
    static readonly string[] WatchParams = { };             // parámetros a registrar
    static readonly string[] Muscles = { };                 // p. ej. "Left Index 1 Stretched"
    static readonly string[] IgnoreRenderers = { };         // nombres que no cuentan como malla visible
    static void Act(string name, float value) { }           // p. ej. mover un contact receptor o hacer una foto
    const double Timeout = 240;   // incluye el build de VRCFury al entrar en Play
    // ==================

    const string Self = "Assets/SequenceTest.cs", Log = "Temp/sequence_test_result.txt", Key = "SequenceTest.t0";
    static readonly StringBuilder sb = new StringBuilder();
    static double next; static int step = -1;
    static object module; static Transform av;

    static SequenceTest()
    {
        // Con domain reload activado, el estático se reinicia al entrar en Play: se retoma con SessionState.
        if (SessionState.GetFloat(Key, -1) >= 0) EditorApplication.update += Tick;
        else EditorApplication.delayCall += Begin;
    }

    static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { File.WriteAllText(Log, "ERROR ya estaba en Play Mode"); AssetDatabase.DeleteAsset(Self); return; }
        SessionState.SetFloat(Key, (float)EditorApplication.timeSinceStartup);
        SessionState.SetBool(Key + "mute", EditorUtility.audioMasterMute);
        EditorUtility.audioMasterMute = true;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static bool started; static double t0; static string last; static HumanPoseHandler pose;
    static IDictionary Ps() => (IDictionary)module.GetType().GetField("Params").GetValue(module);
    static object P(string n)
    {
        var ps = Ps(); var keys = ps.Keys.Cast<string>().ToArray();
        var k = keys.FirstOrDefault(x => x == n) ?? keys.FirstOrDefault(x => x.EndsWith("_" + n));
        if (k == null) throw new Exception("Gesture Manager no tiene el parámetro " + n);
        return ps[k];
    }
    static void Set(string n, float v)
    {
        var p = P(n);
        p.GetType().GetMethods().First(m => m.Name == "Set" && m.GetParameters()[1].ParameterType == typeof(float)).Invoke(p, new object[] { module, v, null });
    }
    static object Get(string n)
    {
        var p = P(n);
        return p.GetType().GetMethods().First(m => m.Name == "FloatValue" && m.GetParameters().Length == 0).Invoke(p, null);
    }

    static string State()
    {
        int vis = av.GetComponentsInChildren<Renderer>().Count(r => (r is SkinnedMeshRenderer || r is MeshRenderer) && r.enabled && !IgnoreRenderers.Contains(r.name));
        var s = "mallas " + vis;
        var an = av.GetComponent<Animator>();
        if (an && an.isHuman)
        {
            s += " cadera " + (an.GetBoneTransform(HumanBodyBones.Hips).position.y - av.position.y).ToString("0.0");
            if (Muscles.Length > 0)
            {
                if (pose == null) pose = new HumanPoseHandler(an.avatar, av);
                var hp = new HumanPose(); pose.GetHumanPose(ref hp);
                foreach (var m in Muscles) s += " | " + m + " " + hp.muscles[Array.IndexOf(HumanTrait.MuscleName, m)].ToString("0.0");
            }
        }
        foreach (var w in Watch)
        {
            var t = av.Find(w); if (!t) { s += " | " + w + " ?"; continue; }
            var a = t.GetComponent<AudioSource>();
            s += " | " + t.name + " " + (t.gameObject.activeInHierarchy ? "1" : "0") + (a && a.isPlaying ? "*" : "");
        }
        foreach (var w in WatchParams) s += " | " + w + "=" + Get(w);
        return s;
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        try
        {
            if (now - SessionState.GetFloat(Key, 0) > Timeout) throw new Exception("timeout, paso " + step);
            if (!EditorApplication.isPlaying || now < next) return;
            if (step < 0)
            {
                var gm = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>().FirstOrDefault(m => m.GetType().FullName == "BlackStartX.GestureManager.GestureManager");
                if (!gm) throw new Exception("no hay Gesture Manager activo en la escena");
                Selection.activeGameObject = gm.gameObject;     // su inspector inicializa el módulo
                module = gm.GetType().GetField("Module").GetValue(gm);
                if (module == null) { next = now + 0.5; return; }
                av = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>().First(d => AvatarName == "" || d.name == AvatarName).transform;
                foreach (var n in Seq.Where(x => x.Item1[0] != '@').Select(x => x.Item1).Distinct()) P(n);
                av.GetComponent<Animator>().cullingMode = Culling;
                sb.AppendLine("avatar=" + av.name + " inicial: " + State());
                step = 0; next = now + 1; return;
            }
            if (step >= Seq.Length) { sb.AppendLine("FIN"); Finish(); return; }
            var q = Seq[step];
            if (!started) { if (q.Item1[0] == '@') Act(q.Item1, q.Item2); else Set(q.Item1, q.Item2); started = true; t0 = now; last = null; sb.AppendLine("== " + q.Item1 + "=" + q.Item2); return; }
            var st = State();
            if (st != last) { sb.AppendLine("  " + (now - t0).ToString("0.00") + " " + st); last = st; }
            if (now - t0 > q.Item3) { step++; started = false; }
        }
        catch (Exception e) { sb.AppendLine("ERROR " + e); Finish(); }
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        SessionState.EraseFloat(Key);
        EditorUtility.audioMasterMute = SessionState.GetBool(Key + "mute", false);
        File.WriteAllText(Log, sb.ToString());
        AssetDatabase.DeleteAsset(Self);
        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
    }
}
#endif
