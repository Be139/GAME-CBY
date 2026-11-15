// 2026-11-07 lighting check at the user's screenshots.
// 1. Point lights that sit a hand's width from a pillar or wall blow out into a glowing ball: push every lobby and 17F hall point light at least 0.9 m clear of the nearest surface.
// 2. The magenta sign light turned the near-white hall pillars pink: keep it as a hint only.
// 3. The realtime dusk sun still reached the south hall through the east part of its openings: the sun blocker now covers the whole south and east side.
// 4. The lounge floor lamp lit the ceiling into a white pool: half strength.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var sb = new System.Text.StringBuilder();
var cor = UnityEngine.GameObject.Find("Floor17/VisualPass_Corridor").transform; var lobby = UnityEngine.GameObject.Find("Lobby").transform;
System.Action<UnityEngine.Transform, string, float> SetI = (scope, name, i) => { foreach (var l in scope.GetComponentsInChildren<UnityEngine.Light>(true)) if (l.name == name) { l.intensity = i; sb.Append(name + "=" + i + " "); } };
SetI(cor, "Bake_HallNeon_S", 0.5f); SetI(cor, "Bake_ArrivalNeon_W", 0.5f); SetI(cor, "Bake_LoungeLamp", 0.7f);
SetI(lobby, "Bake_Reception_A", 3.2f); SetI(lobby, "Bake_Reception_B", 3.2f);
// keep point lights clear of surfaces
var temp = new System.Collections.Generic.List<UnityEngine.MeshCollider>();
var lights = new System.Collections.Generic.List<UnityEngine.Light>();
foreach (var l in lobby.GetComponentsInChildren<UnityEngine.Light>(true)) if (l.type == UnityEngine.LightType.Point && l.lightmapBakeType == UnityEngine.LightmapBakeType.Baked && !l.name.Contains("Lift")) lights.Add(l);
foreach (var l in cor.GetComponentsInChildren<UnityEngine.Light>(true)) if (l.type == UnityEngine.LightType.Point && l.lightmapBakeType == UnityEngine.LightmapBakeType.Baked && (l.name.Contains("Fill") || l.name.Contains("Lounge"))) lights.Add(l);
foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.MeshRenderer>()) {
    if (!r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
    bool near = false; foreach (var l in lights) if ((r.bounds.ClosestPoint(l.transform.position) - l.transform.position).magnitude < 1.2f) { near = true; break; }
    if (!near) continue; var mf = r.GetComponent<UnityEngine.MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
    var c = r.gameObject.AddComponent<UnityEngine.MeshCollider>(); c.sharedMesh = mf.sharedMesh; temp.Add(c);
}
UnityEngine.Physics.SyncTransforms();
foreach (var l in lights) {
    for (int pass = 0; pass < 4; pass++) {
        var p = l.transform.position; float best = 9f; UnityEngine.Vector3 away = UnityEngine.Vector3.zero;
        for (int k = 0; k < 16; k++) { var d = UnityEngine.Quaternion.Euler(0, k * 22.5f, 0) * UnityEngine.Vector3.forward;
            foreach (var c in temp) { UnityEngine.RaycastHit h; if (c.Raycast(new UnityEngine.Ray(p, d), out h, 0.9f) && h.distance < best) { best = h.distance; away = -d; } } }
        if (best >= 0.9f) break;
        l.transform.position = p + away * (0.9f - best + 0.05f); sb.Append(l.name + " moved " + (0.9f - best + 0.05f).ToString("0.00") + "m; ");
    }
}
foreach (var c in temp) UnityEngine.Object.DestroyImmediate(c);
// sun blockers on the south and east of the south hall (shadow only, realtime sun only)
var cube = UnityEngine.Resources.GetBuiltinResource<UnityEngine.Mesh>("Cube.fbx"); var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Art/Generated/Rooms/shared/M_Cor_Wall.mat");
System.Action<string, UnityEngine.Vector3, UnityEngine.Vector3> Block = (name, c, s) => {
    var old = cor.Find(name); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var g = new UnityEngine.GameObject(name); g.transform.SetParent(cor, false); g.transform.localPosition = c; g.transform.localRotation = UnityEngine.Quaternion.identity; g.transform.localScale = s;
    g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = cube; var mr = g.AddComponent<UnityEngine.MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; mr.receiveShadows = false;
    UnityEditor.GameObjectUtility.SetStaticEditorFlags(g, 0);
};
Block("Cor_SunBlock_South", new UnityEngine.Vector3(-8.5f, 1.6f, -26.6f), new UnityEngine.Vector3(26f, 3.4f, 0.1f));
Block("Cor_SunBlock_East", new UnityEngine.Vector3(4.2f, 1.6f, -19f), new UnityEngine.Vector3(0.1f, 3.4f, 16f));
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return sb.ToString();
