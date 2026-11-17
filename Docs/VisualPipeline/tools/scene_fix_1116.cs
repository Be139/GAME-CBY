// 2026-11-16 scene fixes found in the Play-mode pass. Re-runnable.
//   1. Lift button panel: its texture showed upside down (rotated 180 degrees) on the visible face -> flip the panel material on both axes.
//   3. Human HUD header label COMPANION UNIT -> FIELD UNIT.   4. Gameplay/TerminalDialogueLayout (HearthTerminalDialogueShift).
//   2. 17F02: characters in the flat were pale against the graded blue room -> HearthActorTintZone on Grade_F02 (same box as the grade zone).
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var sb = new System.Text.StringBuilder();
foreach (var t in UnityEngine.Object.FindObjectsOfType<UnityEngine.Transform>(true)) { if (t.name != "Lift_ButtonPanel") continue; var r = t.GetComponent<UnityEngine.Renderer>(); if (r == null || r.sharedMaterial == null) continue; var m = r.sharedMaterial;
    m.SetTextureScale("_BaseMap", new UnityEngine.Vector2(-1f, -1f)); m.SetTextureOffset("_BaseMap", new UnityEngine.Vector2(1f, 1f)); if (m.HasProperty("_MainTex")) { m.SetTextureScale("_MainTex", new UnityEngine.Vector2(-1f, -1f)); m.SetTextureOffset("_MainTex", new UnityEngine.Vector2(1f, 1f)); }
    if (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") != null) { m.SetTextureScale("_EmissionMap", new UnityEngine.Vector2(-1f, -1f)); m.SetTextureOffset("_EmissionMap", new UnityEngine.Vector2(1f, 1f)); }
    UnityEditor.EditorUtility.SetDirty(m); sb.AppendLine("lift panel material flipped: " + m.name); }
foreach (var z in UnityEngine.Object.FindObjectsOfType<HearthSpaceGrade>(true)) { if (z.name != "Grade_F02") continue; var so = new UnityEditor.SerializedObject(z); var size = so.FindProperty("size").vector3Value;
    var tz = z.GetComponent<HearthActorTintZone>(); if (tz == null) tz = z.gameObject.AddComponent<HearthActorTintZone>(); tz.Configure(size, new UnityEngine.Color(0.5f, 0.57f, 0.88f, 1f)); UnityEditor.EditorUtility.SetDirty(tz); sb.AppendLine("actor tint zone on " + z.name + " size " + size); }
// 3. Human HUD header reads FIELD UNIT (the player is the field unit; COMPANION UNIT stays on the robot replay HUD only).
{ var hp = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(hp); int n = 0;
    foreach (var tx in root.GetComponentsInChildren<TMPro.TMP_Text>(true)) { if (tx.text != null && tx.text.StartsWith("COMPANION UNIT") && tx.text.EndsWith("ACTIVE")) { tx.text = tx.text.Replace("COMPANION UNIT", "FIELD UNIT"); n++; } }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, hp); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine("prefab labels changed " + n); }
{ int n = 0; foreach (var tx in UnityEngine.Resources.FindObjectsOfTypeAll<TMPro.TMP_Text>()) { if (!tx.gameObject.scene.IsValid() || tx.text == null) continue; if (!tx.text.StartsWith("COMPANION UNIT") || !tx.text.EndsWith("ACTIVE")) continue; bool human = false; for (var p = tx.transform; p != null; p = p.parent) if (p.name == "PersistentHud" || p.name == "HearthHudRoot" || p.name == "HearthHudRoot_V2") human = true; if (!human) continue;
    tx.text = tx.text.Replace("COMPANION UNIT", "FIELD UNIT"); UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(tx); UnityEditor.EditorUtility.SetDirty(tx); n++; } sb.AppendLine("scene labels changed " + n); }
// 4. Terminal pages: picture moves left while the Field Unit box is up; room grade lowered on terminal cameras.
{ UnityEngine.GameObject host = UnityEngine.GameObject.Find("Gameplay/TerminalDialogueLayout"); var gp = UnityEngine.GameObject.Find("Gameplay"); if (host == null && gp != null) { host = new UnityEngine.GameObject("TerminalDialogueLayout"); host.transform.SetParent(gp.transform, false); }
    if (host != null) { var sh = host.GetComponent<HearthTerminalDialogueShift>(); if (sh == null) sh = host.AddComponent<HearthTerminalDialogueShift>(); MinLoopSubtitlePlayer pl = null; foreach (var sp in UnityEngine.Object.FindObjectsOfType<MinLoopSubtitlePlayer>(true)) if (sp.name == "MinLoopSubtitlePlayer") pl = sp; sh.Configure(pl, 0.8f, 0.17f, 0.15f); UnityEditor.EditorUtility.SetDirty(sh); sb.AppendLine("terminal dialogue layout on " + host.name + ", player " + (pl != null)); } }
UnityEditor.AssetDatabase.SaveAssets(); var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); sb.AppendLine("saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
return sb.ToString();
