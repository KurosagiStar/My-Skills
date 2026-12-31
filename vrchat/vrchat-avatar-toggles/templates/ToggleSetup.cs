#if UNITY_EDITOR
// Script de un solo uso: se ejecuta al compilar, escribe Temp/toggle_setup_result.txt y se borra.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

[InitializeOnLoad]
static class ToggleSetup
{
    // ===== CONFIG =====
    const bool DryRun = true;                       // true: solo valida
    const string AvatarName = "Avatar";             // nombre del GameObject raíz
    const string Holder = "Themes";                 // ruta del contenedor desde la raíz ("" = raíz)
    const string Param = "theme";                   // Int, 0 = apagado
    const string Group = "Themes";                  // nombre de la capa FX y del submenú
    const string MenuDir = "Assets/Avatar/3.0/";
    const string AnimDir = "Assets/Avatar/3.0/Animations/";
    const bool Saved = false, Synced = true, WriteDefaults = true;
    // {nombre del objeto y del menú, ruta del audio}. Sin audio (""), el objeto debe existir ya.
    static readonly string[][] Options = {
        new[]{ "Option 1", "" },
    };
    // ==================

    const string Self = "Assets/ToggleSetup.cs", Log = "Temp/toggle_setup_result.txt";
    static ToggleSetup() { EditorApplication.delayCall += Run; }

    static void Run()
    {
        string r;
        try { r = "OK " + Do(); } catch (Exception e) { r = "ERROR " + e; }
        File.WriteAllText(Log, r);
        AssetDatabase.DeleteAsset(Self);
    }

    static void Check(bool ok, string msg) { if (!ok) throw new Exception(msg); }

    static string Do()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Unity está en Play Mode");
        var avs = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>(true).Where(d => d.name == AvatarName).ToArray();
        Check(avs.Length == 1, "avatares encontrados: " + avs.Length);
        var av = avs[0]; var root = av.transform;
        var menu = av.expressionsMenu; var prms = av.expressionParameters;
        var fx = av.baseAnimationLayers.First(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX).animatorController as AnimatorController;
        Check(menu && prms && fx, "falta menú, parámetros o FX");
        var holder = Holder == "" ? root : root.Find(Holder);
        Check(holder, "no existe " + Holder);
        Check(fx.layers.All(l => l.name != Group) && fx.parameters.All(p => p.name != Param) && prms.FindParameter(Param) == null, "la capa o el parámetro ya existen");
        Check(menu.controls.Count < 8, "menú principal lleno");
        Check(Options.Length <= 8, "más de 8 opciones: divide el submenú");
        Check(AssetDatabase.IsValidFolder(MenuDir.TrimEnd('/')) && AssetDatabase.IsValidFolder(AnimDir.TrimEnd('/')), "carpetas no válidas");
        Check(!File.Exists(MenuDir + Group + ".asset"), "el submenú ya existe");
        Check(prms.CalcTotalCost() + (Synced ? 8 : 0) <= VRCExpressionParameters.MAX_PARAMETER_COST, "sin bits libres");
        foreach (var n in Options.Select(o => o[0]).Append("off")) Check(!File.Exists(Clip(n)), "ya existe " + Clip(n));
        foreach (var o in Options)
            if (o[1] == "") Check(holder.Find(o[0]), "no existe el objeto " + o[0]);
            else { Check(AssetImporter.GetAtPath(o[1]) is AudioImporter, "audio no válido " + o[1]); Check(!holder.Find(o[0]), "el objeto ya existe " + o[0]); }
        if (DryRun) return "dry run, bits usados=" + prms.CalcTotalCost();

        var scene = root.gameObject.scene; bool wasDirty = scene.isDirty;
        foreach (var o in Options)
        {
            if (o[1] == "") { var e = holder.Find(o[0]).gameObject; Undo.RecordObject(e, Group); e.SetActive(false); PrefabUtility.RecordPrefabInstancePropertyModifications(e); continue; }
            var imp = (AudioImporter)AssetImporter.GetAtPath(o[1]);
            if (!imp.loadInBackground) { imp.loadInBackground = true; imp.SaveAndReimport(); }
            var go = new GameObject(o[0]); Undo.RegisterCreatedObjectUndo(go, Group);
            go.transform.SetParent(holder, false);
            var a = go.AddComponent<AudioSource>();
            a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(o[1]);
            a.playOnAwake = true; a.loop = true; a.volume = 0.5f; a.spatialBlend = 1; a.dopplerLevel = 0; a.minDistance = 1; a.maxDistance = 15;
            var s = go.GetComponent<VRCSpatialAudioSource>(); if (!s) s = go.AddComponent<VRCSpatialAudioSource>();
            s.Gain = 0; s.Near = 0; s.Far = 15; s.VolumetricRadius = 0; s.EnableSpatialization = false; s.UseAudioSourceVolumeCurve = false;
            go.SetActive(false);
        }

        var paths = Options.Select(o => AnimationUtility.CalculateTransformPath(holder.Find(o[0]), root)).ToArray();
        fx.AddParameter(Param, AnimatorControllerParameterType.Int);
        var sm = new AnimatorStateMachine { name = Group, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(sm, fx);
        fx.AddLayer(new AnimatorControllerLayer { name = Group, defaultWeight = 1, stateMachine = sm });
        for (int v = 0; v <= Options.Length; v++)
        {
            var n = v == 0 ? "off" : Options[v - 1][0];
            var c = new AnimationClip { frameRate = 60 };
            for (int i = 0; i < paths.Length; i++)
            {
                var k = new AnimationCurve(new Keyframe(0, i == v - 1 ? 1 : 0));
                AnimationUtility.SetKeyLeftTangentMode(k, 0, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(k, 0, AnimationUtility.TangentMode.Constant);
                // FloatCurve, no DiscreteCurve (ver SKILL.md)
                AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(paths[i], typeof(GameObject), "m_IsActive"), k);
            }
            AssetDatabase.CreateAsset(c, Clip(n));
            var st = sm.AddState(Group + " " + n, new Vector3(320, 20 + 70 * v));
            st.motion = c; st.writeDefaultValues = WriteDefaults;
            if (v == 0) sm.defaultState = st;
            var t = sm.AddAnyStateTransition(st);
            t.hasExitTime = false; t.duration = 0; t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.Equals, v, Param);
        }
        EditorUtility.SetDirty(fx);

        prms.parameters = prms.parameters.Append(new VRCExpressionParameters.Parameter { name = Param, valueType = VRCExpressionParameters.ValueType.Int, defaultValue = 0, saved = Saved, networkSynced = Synced }).ToArray();
        EditorUtility.SetDirty(prms);
        var sub = ScriptableObject.CreateInstance<VRCExpressionsMenu>(); sub.Parameters = prms;
        for (int i = 0; i < Options.Length; i++)
            sub.controls.Add(new VRCExpressionsMenu.Control { name = Options[i][0], type = VRCExpressionsMenu.Control.ControlType.Toggle, value = i + 1, parameter = new VRCExpressionsMenu.Control.Parameter { name = Param } });
        AssetDatabase.CreateAsset(sub, MenuDir + Group + ".asset");
        menu.controls.Add(new VRCExpressionsMenu.Control { name = Group, type = VRCExpressionsMenu.Control.ControlType.SubMenu, subMenu = sub, value = 1, parameter = new VRCExpressionsMenu.Control.Parameter { name = "" } });
        EditorUtility.SetDirty(menu);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = !wasDirty && EditorSceneManager.SaveScene(scene);
        return "escena guardada=" + saved + " bits=" + prms.CalcTotalCost() + "\n" + string.Join("\n", paths);
    }

    static string Clip(string n) => AnimDir + Group + " " + n + ".anim";
}
#endif
