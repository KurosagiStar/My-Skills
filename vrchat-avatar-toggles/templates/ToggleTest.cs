#if UNITY_EDITOR
// Script de un solo uso: entra en Play Mode, cambia el parámetro con Gesture Manager,
// escribe Temp/toggle_test_result.txt, sale y se borra.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

[InitializeOnLoad]
static class ToggleTest
{
    // ===== CONFIG =====
    const string Param = "theme";
    static readonly string[] Paths = { "Themes/Option 1" };     // rutas desde la raíz del avatar
    static readonly float[] Values = { 0, 1, 0 };               // valores a probar, en orden
    const double Timeout = 240;   // incluye el build de VRCFury al entrar en Play
    // ==================

    const string Self = "Assets/ToggleTest.cs", Log = "Temp/toggle_test_result.txt", Key = "ToggleTest.t0";
    static readonly StringBuilder sb = new StringBuilder();
    static double next; static int step = -1;
    static object module, param; static Transform av;

    static ToggleTest()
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

    static string State() => string.Join(" ", Paths.Select(p =>
    {
        var t = av.Find(p); if (!t) return "?";
        var a = t.GetComponent<AudioSource>();
        return (t.gameObject.activeInHierarchy ? "1" : "0") + (a && a.isPlaying ? "*" : "");
    }));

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
                var ps = (IDictionary)module.GetType().GetField("Params").GetValue(module);
                if (!ps.Contains(Param)) throw new Exception("Gesture Manager no tiene el parámetro " + Param);
                param = ps[Param];
                av = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>().First(d => d.transform.Find(Paths[0])).transform;
                sb.AppendLine("avatar=" + av.name + " inicial: " + State());
                step = 0; next = now + 1; return;
            }
            if (step / 2 >= Values.Length) { sb.AppendLine("FIN"); Finish(); return; }
            if (step % 2 == 0)
                param.GetType().GetMethods().First(m => m.Name == "Set" && m.GetParameters()[1].ParameterType == typeof(float))
                    .Invoke(param, new object[] { module, Values[step / 2], null });
            else sb.AppendLine(Param + "=" + Values[step / 2] + ": " + State());
            step++; next = now + 1;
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
