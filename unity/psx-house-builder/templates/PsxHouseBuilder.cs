// Plantilla de la skill psx-house-builder. Copiar a Assets/Editor/PsxHouseBuilder.cs, cambiar ScenePath, PrefabPath,
// Build(), FurnishGround(), FurnishUpper() y los puntos de Check()/Shots(); borrar de Assets/Editor al terminar.
// El ejemplo incluido construye la "Casa Grande" de 20 x 16 m (4 niveles).
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class PsxHouseBuilder
{
    const string Kit = "Assets/World/Models/House/Main House/Interior/FBX";
    const string ScenePath = "Assets/Scenes/Casa Grande.unity", PrefabPath = "Assets/World/Models/House/Main House/Casa_Grande.prefab";
    const string Trig = "Library/psx_house.trigger", Rep = "Library/psx_house.txt";
    static PsxHouseBuilder() { EditorApplication.delayCall += Go; }

    static Dictionary<string, GameObject> kit; static Transform root, struc, furn, lights; static float y; static Scene scene;
    static StringBuilder log; static int curtain;
    static readonly List<(Vector3 c, Vector3 f, string n)> doors = new List<(Vector3, Vector3, string)>();
    static readonly Dictionary<string, (Vector3 p, HashSet<char> ax, bool pan, bool cel)> nodes = new Dictionary<string, (Vector3, HashSet<char>, bool, bool)>();

    static void Go()
    {
        if (!File.Exists(Trig) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        bool overwrite = File.ReadAllText(Trig).Contains("overwrite");
        File.Delete(Trig); log = new StringBuilder();
        if (!overwrite && (File.Exists(ScenePath) || File.Exists(PrefabPath))) { File.WriteAllText(Rep, "ABORT: la escena o el prefab ya existen; cambia ScenePath/PrefabPath o escribe 'overwrite' en el trigger\nEND\n"); return; }
        var prev = SceneManager.GetActiveScene();
        try
        {
            kit = AssetDatabase.FindAssets("t:Model", new[] { Kit }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .ToDictionary(p => Path.GetFileNameWithoutExtension(p), AssetDatabase.LoadAssetAtPath<GameObject>);
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.2f, .19f, .2f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(.05f, .043f, .035f);
            RenderSettings.fogStartDistance = 4; RenderSettings.fogEndDistance = 22;
            root = new GameObject("Casa_Grande").transform; struc = furn = lights = null;
            Build();
            Physics.SyncTransforms(); Check();
            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, PrefabPath, InteractionMode.AutomatedAction);
            log.AppendLine("saved " + EditorSceneManager.SaveScene(scene, ScenePath));
        }
        catch (Exception e) { log.AppendLine("EXCEPTION " + e); }
        finally { if (prev.IsValid()) SceneManager.SetActiveScene(prev); if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true); }
        File.WriteAllText(Rep, log.ToString());
        try { Shots(); } catch (Exception e) { File.AppendAllText(Rep, "SHOT " + e); }
        File.AppendAllText(Rep, "END\n");
    }

    // ---------- helpers ----------
    static void Level(string n, float yy)
    {
        y = yy; var l = New(n, root); struc = New("Estructura", l); furn = New("Muebles", l); lights = New("Luces", l);
    }
    static Transform New(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }
    static GameObject P(string n, float x, float yy, float z, float yaw, Transform parent, bool col)
    {
        if (!kit.TryGetValue(n, out var a)) { log.AppendLine("MISSING " + n); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(a, scene); g.transform.SetParent(parent, false);
        g.transform.SetPositionAndRotation(new Vector3(x, yy, z), Quaternion.Euler(0, yaw, 0));
        if (col) foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        if (col && n.StartsWith("ceiling_house_light"))
        { // solid ceiling only: the hanging shade must not hit the player's head
            foreach (var c in g.GetComponentsInChildren<MeshCollider>()) UnityEngine.Object.DestroyImmediate(c);
            var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(-1, .02f, -1); bc.size = new Vector3(2, .04f, 2);
        }
        return g;
    }
    static void Node(float x, float z, char ax, string piece)
    {
        string k = FormattableString.Invariant($"{x:0.0}|{y:0.0}|{z:0.0}");
        if (!nodes.TryGetValue(k, out var v)) v = (new Vector3(x, y - .01f, z), new HashSet<char>(), false, false);
        v.ax.Add(ax); v.pan |= piece.Contains("panelled"); v.cel |= piece.Contains("cellar"); nodes[k] = v;
    }
    // wall along X (start x0) at z; face = +1 looks to +z, -1 looks to -z
    static void WX(string piece, float x0, float z, int face, string door = null, bool open = true)
    {
        float len = piece.EndsWith("_1m") ? 1 : 2, px = face > 0 ? x0 + len : x0; float yaw = face > 0 ? 0 : 180;
        P(piece, px, y, z, yaw, struc, true); float nz = Mathf.Round(z); Node(x0, nz, 'x', piece); Node(x0 + len, nz, 'x', piece);
        Extra(piece, px, z, yaw, new Vector3(x0 + 1, y, z), new Vector3(0, 0, face), door, open);
    }
    static void WZ(string piece, float z0, float x, int face, string door = null, bool open = true)
    {
        float len = piece.EndsWith("_1m") ? 1 : 2, pz = face > 0 ? z0 : z0 + len; float yaw = face > 0 ? 90 : -90;
        P(piece, x, y, pz, yaw, struc, true); float nx = Mathf.Round(x); Node(nx, z0, 'z', piece); Node(nx, z0 + len, 'z', piece);
        Extra(piece, x, pz, yaw, new Vector3(x, y, z0 + 1), new Vector3(face, 0, 0), door, open);
    }
    static void Extra(string piece, float px, float pz, float yaw, Vector3 c, Vector3 f, string door, bool open)
    {
        if (piece.EndsWith("_window"))
        {
            string[] k = { "curtains_rose_open", "curtains_rose_closed", "curtains_rose_open", "curtains_rose_torn" };
            P(k[curtain++ % 4], c.x + f.x * .06f, y, c.z + f.z * .06f, yaw, furn, false);
        }
        if (piece.EndsWith("_opening") || piece.EndsWith("_arch")) doors.Add((c, f, piece));
        if (!piece.EndsWith("_door")) return;
        var o = Quaternion.Euler(0, yaw, 0) * new Vector3(-.56f, 0, 0);
        var g = P(door ?? "door_house", px + o.x, y, pz + o.z, yaw, struc, true);
        if (open) { g.transform.GetChild(0).Rotate(Vector3.up, 88, Space.World); doors.Add((c, f, piece)); }
    }
    static void DblX(string south, string north, float x0, float z) { WX(south, x0, z - .07f, -1); WX(north, x0, z + .07f, 1); }
    static void DblZ(string west, string east, float z0, float x) { WZ(west, z0, x - .07f, -1); WZ(east, z0, x + .07f, 1); }
    static void RowX(float x0, float z, int face, params string[] ps) { foreach (var p in ps) { WX(p, x0, z, face); x0 += p.EndsWith("_1m") ? 1 : 2; } }
    static void RowZ(float z0, float x, int face, params string[] ps) { foreach (var p in ps) { WZ(p, z0, x, face); z0 += p.EndsWith("_1m") ? 1 : 2; } }
    // horizontal pieces over a rectangle; skip = void
    static void Fill(string baseName, float yy, float x0, float x1, float z0, float z1, Func<float, float, string> alt = null)
    {
        for (float x = x0; x < x1; x += 2) for (float z = z0; z < z1; z += 2)
            { var a = alt?.Invoke(x, z); bool w = a != null && a.EndsWith("@"); P(w ? a.TrimEnd('@') : a ?? baseName + "_2m", w ? x + 1 : x + 2, yy, z + 2, 0, struc, true); }
    }
    static void Lamp(float x, float z, float h, float inten = 4f, float range = 9)
    {
        var l = New("Luz", lights).gameObject.AddComponent<Light>(); l.type = LightType.Point; l.transform.position = new Vector3(x, y + h, z);
        l.color = new Color(1, .78f, .52f); l.intensity = inten; l.range = range; l.shadows = LightShadows.None;
    }
    static readonly HashSet<string> soft = new HashSet<string> { "rug_rect", "rug_hearth", "rug_oval_braided" };
    static GameObject F(string n, float x, float z, float yaw, float h = 0) => P(n, x, y + h, z, yaw, furn, h == 0 && !soft.Contains(n));
    // back against wall. side = direction the item faces: N(+z) S(-z) E(+x) W(-x); w = wall coordinate, a = position along it
    static void A(string n, char side, float w, float a, float h = 0, float gap = .08f)
    {
        var b = kit[n].GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((p, q) => { p.Encapsulate(q); return p; });
        float d = -b.min.z + gap;
        switch (side) { case 'N': F(n, a, w + d, 0, h); break; case 'S': F(n, a, w - d, 180, h); break; case 'E': F(n, w + d, a, 90, h); break; default: F(n, w - d, a, -90, h); break; }
    }

    // ---------- house ----------
    static void Build()
    {
        doors.Clear(); nodes.Clear(); curtain = 0;
        const string L = "wall_lounge_", H = "wall_panelled_", S = "wall_scullery_", B = "wall_bedroom_", C = "wall_cellar_";
        const string PL = "partition_lounge_panelled_", PS = "partition_scullery_panelled_", PB = "partition_bedroom_panelled_";

        Level("0_Planta_Baja", 0);
        Fill("floor_lounge", 0, 0, 8, 0, 16);
        Fill("floor_oak", 0, 8, 12, 0, 10, (x, z) => x == 8 && z == 4 ? "floor_oak_2m_worn" : null);
        Fill("floor_oak", 0, 12, 20, 0, 8, (x, z) => x == 18 && z == 0 ? "floor_oak_2m_worn" : null);
        Fill("floor_quarry", 0, 12, 20, 8, 16);
        Fill("floor_flagstone", 0, 8, 12, 10, 16, (x, z) => x == 8 && z >= 12 ? "floor_flagstone_1m" : null); // 1m = x9..10
        Fill("floor_flagstone", 0, 0, 12, 16, 18); // terrace above the cellar
        var lampsG = new HashSet<(float, float)> { (2, 2), (4, 4), (2, 8), (4, 12), (8, 2), (8, 8), (14, 2), (16, 4), (14, 8), (18, 10), (12, 12), (18, 14), (10, 12) };
        Fill("ceiling_house", 2.6f, 0, 20, 0, 16, (x, z) => x == 10 && (z == 4 || z == 6) ? "ceiling_house_1m@" : lampsG.Contains((x, z)) ? (x == 14 && z == 2 ? "ceiling_house_light_2m_dead" : "ceiling_house_light_2m") : (x == 0 && z == 12) || (x == 18 && z == 12) ? "ceiling_house_2m_stained" : null);
        foreach (var q in lampsG) if (q != (14f, 2f)) Lamp(q.Item1 + 1, q.Item2 + 1, 1.7f);
        // perimeter
        RowX(0, 0, 1, L + "2m", L + "window", L + "window", L + "2m", H + "1m"); WX(H + "door", 9, 0, 1, "door_front", false);
        RowX(11, 0, 1, H + "1m", H + "2m", H + "window", H + "window", H + "2m");
        RowX(0, 16, -1, L + "2m", L + "window", L + "window", L + "2m", S + "2m"); WX(S + "door", 10, 16, -1, "door_front", false);
        RowX(12, 16, -1, S + "2m", S + "window", S + "2m", S + "window");
        RowZ(0, 0, 1, L + "window", L + "1m", L + "fireplace", L + "1m", L + "window", L + "2m", L + "window", L + "window", L + "2m_stained");
        RowZ(0, 20, -1, H + "2m", H + "window", H + "window", H + "2m", S + "2m", S + "window", S + "2m", S + "2m");
        // interior
        WZ(PL + "2m", 0, 8, -1); WZ(PL + "door", 2, 8, -1); WZ(PL + "2m", 4, 8, -1); WZ(PL + "2m", 6, 8, -1); WZ(PL + "door", 8, 8, -1);
        foreach (var z in new[] { 10, 12, 14 }) DblZ(L + "2m", S + "2m", z, 8);
        WZ(H + "door", 0, 12, 1); RowZ(2, 12, 1, H + "2m", H + "2m", H + "2m"); WZ(PS + "door", 8, 12, 1);
        WZ(S + "2m", 10, 12, 1); WZ(S + "door", 12, 12, 1); WZ(S + "2m", 14, 12, 1);
        RowX(0, 8, 1, L + "2m", L + "2m", L + "opening", L + "2m"); RowX(0, 12, 1, L + "2m", L + "2m", L + "opening", L + "2m");
        WX(PS + "2m", 12, 8, 1); WX(PS + "door", 14, 8, 1); WX(PS + "2m", 16, 8, 1); WX(PS + "2m", 18, 8, 1);
        WX(PS + "2m", 8, 10, 1); WX(PS + "door", 10, 10, 1);
        WX(S + "door", 16, 12, 1); WX(S + "2m", 18, 12, 1); RowZ(12, 16, 1, S + "2m", S + "2m");
        // main stairs x11..12, z4 -> z8
        foreach (var n in new[] { "stairs_oak", "stairs_banister", "stairs_cupboard" }) P(n, 12.01f, 0, 4.01f, 90, struc, true);
        // cellar stairwell x8..9, z16 -> z12
        P("landing_edge_2m", 9, 0, 14, -90, struc, true); P("landing_edge_2m", 9, 0, 16, -90, struc, true);
        P("landing_edge_2m", 8.1f, 0, 12, 90, struc, true); P("landing_edge_2m", 8.1f, 0, 14, 90, struc, true); P("landing_edge_1m", 8, 0, 15.95f, 180, struc, true);
        P("banister_landing_2m", 9, 0, 14, -90, struc, true); P("banister_landing_2m", 9, 0, 16, -90, struc, true); P("banister_newel", 9, 0, 12, 0, struc, true);
        FurnishGround();

        Level("1_Planta_Alta", 2.8f);
        Fill("floor_bedroom", y, 0, 8, 0, 16); Fill("floor_bedroom", y, 12, 20, 0, 8); Fill("floor_quarry", y, 12, 20, 8, 12); Fill("floor_bedroom", y, 12, 20, 12, 16);
        Fill("floor_oak", y, 8, 12, 0, 16, (x, z) => x == 10 && (z == 4 || z == 6) ? "floor_oak_1m@" : x == 8 && z == 10 ? "floor_oak_2m_worn" : null);
        var lampsU = new HashSet<(float, float)> { (4, 4), (2, 8), (4, 12), (8, 2), (8, 8), (16, 2), (14, 10), (16, 14) };
        Fill("ceiling_house", 5.4f, 0, 20, 0, 16, (x, z) => x == 8 && z == 12 ? "ceiling_house_2m_hatch" : lampsU.Contains((x, z)) ? "ceiling_house_light_2m" : (x == 18 && z == 10) || (x == 0 && z == 0) ? "ceiling_house_2m_stained" : null);
        foreach (var q in lampsU) Lamp(q.Item1 + 1, q.Item2 + 1, 1.7f); Lamp(10, 14.6f, 1.7f, 1.2f, 5);
        RowX(0, 0, 1, B + "2m", B + "window", B + "window", B + "2m", H + "1m", H + "window", H + "1m", B + "2m", B + "window", B + "window", B + "2m");
        RowX(0, 16, -1, B + "2m", B + "window", B + "window", B + "2m_torn", H + "1m", H + "window", H + "1m", B + "2m", B + "window", B + "window", B + "2m");
        RowZ(0, 0, 1, B + "2m", B + "window", B + "window", B + "2m", B + "window", B + "2m", B + "2m", B + "window");
        RowZ(0, 20, -1, B + "2m_torn", B + "window", B + "window", B + "2m", S + "window", S + "2m", B + "window", B + "2m");
        foreach (var z in new[] { 0, 2, 4, 6, 8, 10, 12, 14 }) WZ(PB + (z == 2 || z == 8 || z == 14 ? "door" : "2m"), z, 8, -1);
        foreach (var z in new[] { 0, 2, 4, 6, 12, 14 }) WZ(PB + (z == 0 || z == 12 ? "door" : "2m"), z, 12, 1);
        WZ(PS + "2m", 8, 12, 1); WZ(PS + "door", 10, 12, 1);
        RowX(0, 8, 1, B + "2m", B + "2m", B + "2m", B + "2m"); RowX(0, 12, 1, B + "2m", B + "2m", B + "2m", B + "2m");
        foreach (var x in new[] { 12, 14, 16, 18 }) { DblX(B + "2m", S + "2m", x, 8); DblX(S + "2m", B + "2m", x, 12); }
        // stairwell x11..12, z4..8
        P("landing_edge_2m", 11, y, 4, 90, struc, true); P("landing_edge_2m", 11, y, 6, 90, struc, true);
        P("landing_edge_2m", 11.95f, y, 6, -90, struc, true); P("landing_edge_2m", 11.95f, y, 8, -90, struc, true); P("landing_edge_1m", 12, y, 4, 0, struc, true);
        P("banister_landing_2m", 11, y, 6, -90, struc, true); P("banister_landing_2m", 11, y, 8, -90, struc, true); P("banister_landing_1m", 12, y, 4, 0, struc, true);
        P("banister_newel", 11, y, 4, 0, struc, true); P("banister_newel", 11, y, 8, 0, struc, true);
        P("ladder_attic", 9.15f, y, 13.4f, 0, struc, true);
        FurnishUpper();

        Level("2_Atico", 5.6f);
        Fill("floor_oak", y, 2, 18, 10, 14, (x, z) => x == 8 && z == 12 ? "floor_oak_2m_hatch" : (x + z) % 5 == 0 ? "floor_oak_2m_worn" : null);
        for (int x = 2; x < 18; x += 2) { P("attic_slope_2m", x + 2, y, 14, 0, struc, true); P("attic_slope_2m", x, y, 10, 180, struc, true); P("attic_ridge_2m", x + 2, 8.2f, 12, 0, struc, true); }
        P("attic_gable_window", 18, y, 13.99f, -90, struc, true); P("attic_gable_2m", 18.01f, y, 10.01f, 90, struc, true);
        P("attic_gable_window", 2, y, 10.01f, 90, struc, true); P("attic_gable_2m", 1.99f, y, 13.99f, -90, struc, true);
        F("trunk_travel", 14, 11.4f, 5); F("oil_lamp_lit", 14, 11.4f, 0, .54f); Lamp(14, 11.6f, 1, 1.4f, 6);
        F("trunk_travel", 15.6f, 12.7f, 170); F("chair_sheeted", 12.3f, 11.5f, 25); F("dress_form", 6.2f, 12.4f, 100); F("chair_sheeted", 4.2f, 12.5f, 95);
        F("tea_chest", 5, 11.2f, 15); F("tea_chest", 5.7f, 11.1f, -8); F("candle_chamberstick_lit", 5, 11.2f, 0, .5f); Lamp(5.2f, 11.6f, 1, 1.1f, 5);
        F("birdcage_stand", 11.2f, 12.6f, 200); F("rocking_chair", 16.8f, 11.7f, -80); F("blanket_box", 7.4f, 11.2f, 0); F("books_leather_pile", 13.2f, 12.5f, 40);

        Level("-1_Sotano", -2.8f);
        Fill("floor_flagstone", y, 4, 12, 8, 18); Fill("floor_flagstone", y, 0, 4, 8, 14); Fill("floor_flagstone", y, 12, 16, 8, 12);
        Fill("ceiling_joists", -.2f, 4, 12, 8, 18, (x, z) => x == 8 && (z == 12 || z == 14) ? "ceiling_joists_1m" : null);
        Fill("ceiling_joists", -.2f, 0, 4, 8, 14); Fill("ceiling_joists", -.2f, 12, 16, 8, 12);
        string c2 = C + "2m";
        RowX(0, 8, 1, c2, c2, c2, c2, c2, c2, c2, c2); RowX(4, 18, -1, c2, c2, c2, c2); RowX(0, 14, -1, c2, c2); RowX(12, 12, -1, c2, c2);
        WZ(c2, 8, 4, 1); WZ(C + "arch", 10, 4, 1); RowZ(12, 4, 1, c2, c2, c2);
        WZ(C + "door", 8, 12, 1, "door_cellar"); RowZ(10, 12, -1, c2, c2, c2, c2);
        RowZ(8, 0, 1, c2, c2, c2); RowZ(8, 16, -1, c2, c2);
        P("stairs_cellar", 8, y, 16, -90, struc, true);
        A("larder_shelves", 'N', 8, 6); A("larder_shelves", 'N', 8, 8.5f); A("meat_safe", 'N', 8, 10.4f); A("mangle", 'W', 12, 13);
        F("tea_chest", 4.6f, 17.3f, 10); F("tea_chest", 5.3f, 17.4f, -12); F("trunk_travel", 11, 17.4f, 180); F("oil_lamp_lit", 11, 17.4f, 0, .54f); Lamp(10.6f, 16.8f, 1.2f, 1.5f, 6);
        F("chair_windsor", 6.6f, 13, 140); F("mouse_trap", 5, 14.6f, 30); F("tea_chest", 6.6f, 11.6f, 20); F("candle_chamberstick_lit", 6.6f, 11.6f, 0, .5f); Lamp(6.6f, 11.6f, 1.2f, 1.5f, 6);
        F("chair_sheeted", 1.2f, 11, 90); F("dress_form", .8f, 13.3f, 135); F("trunk_travel", 2, 8.5f, 0); F("doll_porcelain", 2, 8.5f, 0, .54f); F("candle_chamberstick_lit", 2.3f, 11.6f, 0); Lamp(2.3f, 11.4f, .6f, 1.1f, 5);
        F("coal_scuttle", 13.6f, 11.3f, 200); F("coal_scuttle", 14.3f, 11.4f, 160); A("larder_shelves", 'W', 16, 10); F("tea_chest", 15.4f, 8.6f, 5); Lamp(14, 10, 1.8f, .9f, 4);

        // corner posts at every corner / T junction
        foreach (var kv in nodes.Values) if (kv.ax.Count > 1)
        {
            var lv = root.GetChild(kv.p.y > 2 ? 1 : kv.p.y < -1 ? 3 : 0).Find("Estructura");
            P(kv.cel ? "corner_post_cellar" : kv.pan ? "corner_post_panelled" : "corner_post_house", kv.p.x, kv.p.y, kv.p.z, 0, lv, true);
        }
    }

    static void FurnishGround()
    {
        // lounge
        F("fireplace_mantel", .05f, 4, 90); F("fish_mounted", .05f, 4, 90, 1.75f); F("clock_mantel", .18f, 4, 90, 1.11f); F("candle_chamberstick_lit", .17f, 3.5f, 60, 1.11f); F("photograph_standing", .16f, 4.48f, 100, 1.11f);
        F("fire_irons", .4f, 4.56f, 90, .03f); F("coal_scuttle", .36f, 3.1f, 60); F("rug_hearth", .98f, 4, 90); F("rug_rect", 2.4f, 4, 90); F("coffee_table", 2.35f, 4, 90); F("puzzle_half_done", 2.35f, 4, 90, .45f);
        F("sofa_chesterfield", 3.8f, 4, -90); F("armchair_wingback", 2.1f, 2, -15); F("recliner_chair", 2.1f, 6.1f, 195); F("side_table_round", 3, 1.6f, 0); F("table_lamp_fringed_lit", 3, 1.6f, 0, .65f); F("floor_lamp_lit", 3.3f, 5.7f, 0);
        A("bookcase", 'S', 8, 1); A("bookcase", 'S', 8, 3); A("tv_cabinet_crt", 'N', 0, 7); A("grandfather_clock", 'W', 8, 6.6f); A("sideboard", 'W', 8, 5.2f); A("wireless_set", 'W', 8, 5.2f, .87f, .15f);
        F("birdcage_stand", 4, .55f, 10); A("photographs_wall", 'W', 8, 1.1f, 1.6f, .052f); F("magazine_rack", 3.9f, 2.5f, 80);
        // library
        A("bookcase", 'N', 8, 1.4f); A("bookcase", 'N', 8, 2.8f); A("bookcase", 'S', 12, 1); A("bookcase", 'S', 12, 3); A("bookcase", 'S', 12, 7); A("writing_bureau", 'E', 0, 9.4f); F("dining_chair", 1.1f, 9.4f, -90);
        A("display_cabinet", 'W', 8, 11, 0, .15f); F("rug_oval_braided", 3.1f, 10, 0); F("armchair_care", 2.7f, 10.2f, 80); F("side_table_round", 2.7f, 10.95f, 0); F("oil_lamp_lit", 2.7f, 10.95f, 0, .65f); F("books_leather_pile", 1.8f, 10.9f, 30);
        A("picture_moor", 'N', 8, 7, 1.6f, .052f);
        // music room
        A("piano_upright", 'W', 8, 14, 0, .15f); F("dining_chair", 6.5f, 14, 90); A("sofa_floral_2seat", 'E', 0, 15); F("rug_rect", 3.6f, 14, 90); A("card_table", 'N', 12, 1.2f); F("gramophone", 1.2f, 12.5f, 0, .76f);
        A("nest_of_tables", 'N', 12, 2.8f); F("vase_dried_roses", 2.8f, 12.3f, 0, .56f); F("floor_lamp_lit", 7.5f, 15.5f, 0); F("chair_sheeted", 5.4f, 15, 205); F("wool_basket", 1.4f, 15.3f, 20); A("sampler_embroidered", 'N', 12, 7, 1.6f, .052f);
        // hall
        F("rug_rect", 10, 2.6f, 90); F("coat_stand", 8.45f, .5f, 30); F("stick_stand", 8.35f, 1.3f, 0); A("telephone_bench", 'E', 8, 5); F("telephone_candlestick", 8.32f, 4.7f, 90, .67f); A("grandfather_clock", 'E', 8, 7);
        A("photographs_wall", 'E', 8, 5, 1.6f, .052f); A("wall_sconce_lit", 'E', 8, 6.2f, 1.7f, .052f); A("wall_sconce_lit", 'E', 8, 1.5f, 1.7f, .052f); A("barometer", 'S', 10, 9, 1.55f, .052f); F("letters_bundle", 9.6f, .4f, 25);
        // dining
        F("dining_table", 16, 4, 0); foreach (var x in new[] { 15.4f, 16.6f }) { F("dining_chair", x, 3.25f, 0); F("dining_chair", x, 4.75f, 180); F("place_laid", x, 3.73f, 0, .77f); F("place_laid", x, 4.27f, 180, .77f); }
        F("dining_chair", 14.6f, 4, 90); F("dining_chair", 17.5f, 4.2f, -110); F("candle_chamberstick_lit", 16, 4, 0, .77f); F("oil_lamp_lit", 16.35f, 4, 0, .77f);
        A("sideboard", 'E', 12, 5); F("vase_dried_roses", 12.35f, 5.5f, 90, .87f); F("oil_lamp", 12.35f, 4.5f, 0, .87f); A("picture_moor", 'E', 12, 5, 1.7f, .052f);
        A("display_cabinet", 'S', 8, 18); A("tea_trolley_oak", 'W', 20, 7); F("tea_service", 19.65f, 7, -90, .83f); A("photographs_wall", 'S', 8, 13, 1.6f, .052f); A("clock_mantel", 'E', 12, 5, .87f, .1f);
        // kitchen
        A("range_cast_iron", 'N', 8, 18); F("coal_scuttle", 19.1f, 8.45f, 20); F("kitchen_table_drawer", 16.7f, 10.4f, 0); F("chair_windsor", 16.4f, 9.75f, 0); F("chair_windsor", 17.85f, 10.4f, -90); F("high_chair", 15.55f, 10.4f, 90);
        F("bread_crock", 16.4f, 10.4f, 20, .77f); F("candle_chamberstick_lit", 17.1f, 10.4f, 0, .77f); A("pots_copper", 'W', 20, 9, 1.8f, .052f); A("sink_butler", 'S', 16, 13); A("welsh_dresser", 'W', 16, 13.6f); A("meat_safe", 'S', 12, 19); F("mouse_trap", 12.5f, 11.5f, 60);
        // larder
        A("larder_shelves", 'W', 20, 13); A("larder_shelves", 'W', 20, 14.4f); A("larder_shelves", 'S', 16, 17); F("tea_chest", 16.45f, 14.4f, 5); F("mouse_trap", 18.6f, 15.2f, 40);
        // scullery
        A("mangle", 'W', 12, 14.9f); A("towel_horse", 'E', 8, 10.9f, 0, .3f);
    }

    static void FurnishUpper()
    {
        // master bedroom
        A("bed_double", 'S', 8, 3); A("bedside_cabinet", 'S', 8, 1.8f); A("bedside_cabinet", 'S', 8, 4.2f); F("table_lamp_fringed_lit", 1.8f, 7.7f, 0, .62f); F("medicine_tray", 4.2f, 7.7f, 0, .62f); F("blanket_box", 3, 5.45f, 180); F("rug_rect", 3, 4.2f, 0);
        A("wardrobe", 'W', 8, 6); A("dressing_table", 'E', 0, 1); F("dining_chair", 1.05f, 1, -90); A("chest_of_drawers", 'E', 0, 7); F("cheval_mirror", 7.2f, .8f, -45); F("armchair_wingback", 5.6f, 1.6f, -30); A("sampler_embroidered", 'S', 8, 6, 1.6f, .052f);
        // sewing room
        A("sewing_machine_treadle", 'N', 8, 2.2f); F("dining_chair", 2.2f, 9.05f, 180); F("wool_basket", 3.4f, 8.5f, 0); A("linen_cupboard", 'S', 12, 2.6f); A("wardrobe", 'S', 12, 4.4f); F("dress_form", .8f, 11.2f, 130); F("dress_form", 1.6f, 11.4f, 170); A("bookcase", 'N', 8, 5); A("trunk_travel", 'S', 12, 6.6f); F("rug_oval_braided", 4, 10, 0);
        // nursery
        A("bed_double_blue", 'N', 12, 6.3f); A("chest_of_drawers", 'N', 12, 1.4f); F("music_box", 1.3f, 12.35f, 0, 1); F("oil_lamp_lit", 1.65f, 12.35f, 0, 1); A("bookcase", 'N', 12, 4); F("rug_oval_braided", 2.9f, 14, 10); F("cradle_rocking", 1.7f, 14.1f, 30); F("rocking_chair", 3.4f, 14.3f, -110);
        F("alphabet_blocks", 2.6f, 13.3f, 20); F("train_wooden", 4.4f, 14.8f, 50); F("doll_porcelain", .35f, 13.2f, 90); A("height_marks", 'N', 12, 2.6f, .13f, .052f);
        // landing
        F("rug_rect", 9.7f, 1.8f, 90); A("blanket_box", 'E', 8, 5); A("bookcase", 'E', 8, 7); A("photographs_wall", 'E', 8, 5, 1.6f, .052f); A("linen_cupboard", 'E', 8, 11); F("side_table_round", 11.5f, 15.3f, 0); F("table_lamp_fringed_lit", 11.5f, 15.3f, 0, .65f); F("rug_oval_braided", 10.2f, 10.4f, 90); F("dining_chair", 8.4f, .5f, 45);
        A("wall_sconce_lit", 'E', 8, 6.2f, 1.7f, .052f); A("picture_moor", 'W', 12, 9, 1.6f, .052f);
        // rose bedroom
        A("bed_double_rose", 'S', 8, 16, 0, .15f); A("bedside_cabinet", 'S', 8, 14.8f, 0, .15f); A("bedside_cabinet", 'S', 8, 17.2f, 0, .15f); F("oil_lamp_lit", 14.8f, 7.6f, 0, .62f); F("blanket_box", 16, 5.4f, 180); F("rug_oval_braided", 16, 4.2f, 0); A("wardrobe", 'E', 12, 6); A("chest_of_drawers", 'W', 20, 7); A("dressing_table", 'E', 12, 3); F("cheval_mirror", 19.1f, .9f, -45); F("armchair_care", 18.2f, 3.2f, -120);
        // bathroom
        F("bath_clawfoot", 18, 11.35f, 180); F("rug_hearth", 18, 10.5f, 0); A("toilet_wooden_seat", 'N', 8, 14, 0, .15f); A("washstand_marble", 'N', 8, 16, 0, .15f); A("medicine_cabinet", 'N', 8, 16, 1.42f, .122f); A("linen_cupboard", 'S', 12, 14.6f, 0, .15f); F("towel_horse", 17.4f, 8.6f, 0);
        // blue bedroom
        A("bed_double_blue", 'N', 12, 17.4f, 0, .15f); A("bedside_cabinet", 'N', 12, 16.2f, 0, .15f); F("candle_chamberstick_lit", 16.2f, 12.4f, 0, .62f); A("wardrobe", 'N', 12, 14, 0, .15f); A("chest_of_drawers", 'W', 20, 15); F("rocking_chair", 13.2f, 15, 130); F("rug_rect", 15, 14.5f, 0);
    }

    // ---------- checks ----------
    static RaycastHit? Hit(Vector3 o, Vector3 d, float max, string only = null)
    {
        RaycastHit? b = null;
        foreach (var h in Physics.RaycastAll(o, d, max)) if (h.collider.gameObject.scene == scene && (only == null || h.collider.transform.GetComponentsInParent<Transform>().Any(t => t.name == only)) && (b == null || h.distance < b.Value.distance)) b = h;
        return b;
    }
    static void Check()
    {
        int gaps = 0;
        foreach (var (yy, x0, x1, z0, z1, top) in new[] { (0f, 0, 20, 0, 16, 2.6f), (2.8f, 0, 20, 0, 16, 2.6f), (-2.8f, 4, 12, 8, 18, 2.6f), (-2.8f, 0, 4, 8, 14, 2.6f), (-2.8f, 12, 16, 8, 12, 2.6f), (5.6f, 2, 18, 10, 14, 2.75f) })
            for (float x = x0 + .25f; x < x1; x += .5f) for (float z = z0 + .25f; z < z1; z += .5f)
                {
                    var o = new Vector3(x, yy + .05f, z); bool vMain = x > 11 && z > 4 && z < 8, vCel = x > 8 && x < 9 && z > 12 && z < 16;
                    var dn = Hit(o + Vector3.up * .03f, Vector3.down, .25f, "Estructura"); var up = Hit(o + Vector3.up * .1f, Vector3.up, top + .4f, "Estructura");
                    if (dn == null && !(vMain && yy == 2.8f) && !(vCel && yy == 0)) { gaps++; log.AppendLine($"NO FLOOR {yy} {x} {z}"); }
                    if (up == null && !(vMain && yy == 0) && !(vCel && yy < 0)) { gaps++; log.AppendLine($"NO CEIL {yy} {x} {z}"); }
                }
        log.AppendLine("floor/ceiling gaps " + gaps);
        int leaks = 0;
        foreach (var o in new[] { new Vector3(5,1.2f,5), new Vector3(5,1.2f,10), new Vector3(4,1.2f,13), new Vector3(10,1.2f,2), new Vector3(14,1.2f,6), new Vector3(14,1.2f,11), new Vector3(18,1.2f,14), new Vector3(10,1.2f,14),
            new Vector3(5,4,4), new Vector3(6,4,10), new Vector3(3,4,15), new Vector3(10,4,3), new Vector3(14,4,4), new Vector3(16,4,10), new Vector3(15,4,14), new Vector3(8,-1.6f,10), new Vector3(3,-1.6f,10), new Vector3(14,-1.6f,10), new Vector3(10,6.4f,12) })
            for (int a = 0; a < 360; a += 3) if (Hit(o, Quaternion.Euler(0, a, 0) * Vector3.forward, 40, "Estructura") == null) { leaks++; if (leaks < 15) log.AppendLine($"LEAK {o} {a}"); }
        log.AppendLine("wall leaks " + leaks);
        int blocked = 0;
        foreach (var (c, f, n) in doors)
            foreach (var h in Physics.CapsuleCastAll(c - f * .9f + Vector3.up * .45f, c - f * .9f + Vector3.up * 1.6f, .25f, f, 1.8f).Concat(new RaycastHit[0]))
                if (h.collider.gameObject.scene == scene) { blocked++; log.AppendLine($"DOOR BLOCKED {n} at {c} by {h.collider.name} d{h.distance:0.00}"); }
        log.AppendLine($"doorways {doors.Count} blocked {blocked}");
        foreach (var (nm, x, za, zb, yb) in new[] { ("main", 11.5f, 3.5f, 8.7f, 0f), ("cellar", 8.5f, 16.7f, 11.3f, -2.8f) })
        {
            var s = new StringBuilder(nm + " stairs:"); float cur = yb;
            for (float t = 0; t <= 1.001f; t += .05f)
            {
                float z = Mathf.Lerp(za, zb, t); var h = Hit(new Vector3(x, cur + .6f, z), Vector3.down, 1.2f); if (h == null) { s.Append($" z{z:0.0}:VOID"); continue; }
                cur = h.Value.point.y; var u = Hit(new Vector3(x, cur + .1f, z), Vector3.up, 6); s.Append($" z{z:0.0}:{cur:0.00}/{(u == null ? "open" : (u.Value.distance + .1f).ToString("0.0"))}");
            }
            log.AppendLine(s.ToString());
        }
        // furniture overlap (bounds, shrunk)
        int ov = 0;
        foreach (Transform lv in root)
        {
            var it = lv.Find("Muebles").Cast<Transform>().Where(t => !soft.Contains(t.name) && !t.name.StartsWith("curtains")).Select(t => { var b = t.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((p, q) => { p.Encapsulate(q); return p; }); b.Expand(new Vector3(-.12f, -.06f, -.12f)); return (t.name, b, t.position); }).ToList();
            for (int i = 0; i < it.Count; i++) for (int j = i + 1; j < it.Count; j++) if (it[i].b.Intersects(it[j].b)) { ov++; log.AppendLine($"OVERLAP {lv.name} {it[i].name}{it[i].position} x {it[j].name}{it[j].position}"); }
        }
        log.AppendLine($"overlaps {ov}; pieces {root.GetComponentsInChildren<Transform>().Count(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))}");
    }

    // ---------- pictures ----------
    static void Shots()
    {
        var sc = EditorSceneManager.OpenPreviewScene(ScenePath); bool asy = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false; bool fog = RenderSettings.fog; 
        try
        {
            var cg = new GameObject("c"); SceneManager.MoveGameObjectToScene(cg, sc); var cam = cg.AddComponent<Camera>(); cam.scene = sc; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.1f, .12f, .18f);
            void Sheet(string file, int cols, int w, int h, List<(Vector3 p, Vector3 r, float ortho)> v)
            {
                int rows = (v.Count + cols - 1) / cols; var rt = new RenderTexture(w, h, 24); var o = new Texture2D(cols * w, rows * h, TextureFormat.RGB24, false);
                for (int i = 0; i < v.Count; i++)
                {
                    cg.transform.SetPositionAndRotation(v[i].p, Quaternion.Euler(v[i].r)); cam.orthographic = v[i].ortho > 0; cam.orthographicSize = v[i].ortho; cam.fieldOfView = 70; cam.nearClipPlane = .02f; cam.farClipPlane = v[i].ortho > 0 ? 3.5f : 60; cam.targetTexture = rt;
                    for (int k = 0; k < 4; k++) RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest { destination = rt });
                    RenderTexture.active = rt; o.ReadPixels(new Rect(0, 0, w, h), i % cols * w, (rows - 1 - i / cols) * h); RenderTexture.active = null;
                }
                o.Apply(); File.WriteAllBytes("Library/" + file, o.EncodeToPNG());
            }
            var hr = sc.GetRootGameObjects().First(g => g.name == "Casa_Grande").transform; var sun = new GameObject("s"); SceneManager.MoveGameObjectToScene(sun, sc);
            var sl = sun.AddComponent<Light>(); sl.type = LightType.Directional; sl.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(70, 25, 0);
            var hidden = hr.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("ceiling_")).ToList(); hidden.ForEach(t => t.gameObject.SetActive(false));
            for (int k = 0; k < 4; k++) { if (k == 2) continue; for (int m = 0; m < 4; m++) hr.GetChild(m).gameObject.SetActive(m == k); float ly = k == 3 ? -2.8f : k * 2.8f; Sheet($"psx_house_plan{k}.png", 1, 1100, 900, new List<(Vector3, Vector3, float)> { (new Vector3(10, ly + 15.5f, 8.5f), new Vector3(90, 0, 0), 0) }); }
            for (int m = 0; m < 4; m++) hr.GetChild(m).gameObject.SetActive(true); hidden.ForEach(t => t.gameObject.SetActive(true)); UnityEngine.Object.DestroyImmediate(sun);
            Sheet("psx_house_eye.png", 3, 560, 400, new List<(Vector3, Vector3, float)> { (new Vector3(10, 1.6f, .5f), new Vector3(5, 0, 0), 0), (new Vector3(7.3f, 1.6f, 7.3f), new Vector3(10, 235, 0), 0), (new Vector3(12.5f, 1.6f, 7.4f), new Vector3(10, 130, 0), 0),
                (new Vector3(12.5f, 1.6f, 11.6f), new Vector3(10, 110, 0), 0), (new Vector3(9.8f, 1.6f, 10.5f), new Vector3(20, -15, 0), 0), (new Vector3(9.3f, 4.4f, 1), new Vector3(10, 15, 0), 0),
                (new Vector3(7.3f, 4.4f, 1.8f), new Vector3(10, -40, 0), 0), (new Vector3(4, 7.2f, 12), new Vector3(8, 90, 0), 0), (new Vector3(11, -1.2f, 9), new Vector3(8, -40, 0), 0) });
        }
        finally { ShaderUtil.allowAsyncCompilation = asy; EditorSceneManager.ClosePreviewScene(sc); }
    }
}
