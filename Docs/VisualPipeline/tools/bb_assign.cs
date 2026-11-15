// Puts the 2026-11-07 HEARTH ads on every billboard, matching each one's old image shape; the lobby TV and the nearest tall outdoor board get the slow looping clips.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
const string D = "Assets/Art/Environment/Billboards/HEARTH_1107/";
UnityEditor.AssetDatabase.Refresh();
System.Func<string, UnityEngine.Texture2D> T = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(D + n + ".png");
var portrait = new[] { T("bb_listen"), T("bb_calmer"), T("bb_product"), T("bb_sync") };
var land = new[] { T("bb_goodnight"), T("bb_quiet"), T("bb_sayit") };
var square = new[] { T("bb_product_square"), T("bb_sync_square"), T("bb_vertical_square") };
var tall = T("bb_vertical");
var clipQuiet = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(D + "bb_quiet_loop.mp4");
var clipListen = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(D + "bb_listen_loop.mp4");
var site = new UnityEngine.Vector3(-2306f, 0f, 590f);
int i = 0, imgs = 0, vids = 0; bool listenUsed = false;
foreach (var b in UnityEngine.Object.FindObjectsOfType<CityBillboardContentController>(true)) {
    var old = b.ImageTexture; if (old == null) continue;
    float a = old.width / (float)old.height;
    var r = b.TargetRenderer; float dist = r != null ? new UnityEngine.Vector2(r.bounds.center.x - site.x, r.bounds.center.z - site.z).magnitude : 999f;
    if (b.transform.parent != null && b.transform.parent.name == "TelevisionFurniture" && clipQuiet != null) { b.SetVideo(clipQuiet); UnityEditor.EditorUtility.SetDirty(b); vids++; continue; }
    if (!listenUsed && a < 0.7f && dist < 250f && clipListen != null) { b.SetVideo(clipListen); UnityEditor.EditorUtility.SetDirty(b); listenUsed = true; vids++; continue; }
    var pick = a > 1.2f ? land[i % land.Length] : (a < 0.7f ? portrait[i % portrait.Length] : (a < 0.9f ? tall : square[i % square.Length]));
    i++;
    if (pick == null) continue;
    b.SetImage(pick); UnityEditor.EditorUtility.SetDirty(b); imgs++;
}
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "images=" + imgs + " videos=" + vids + " clips=" + (clipQuiet != null) + "/" + (clipListen != null);
