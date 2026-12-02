// 2026-12-02: in-place copies of the IndieCat run and trot cycles for the 17F04 guide cat.
// Run_F / Trot_F in A_Cat_Move.fbx carry their forward travel in the "Root" bone. The cat's Animator has no avatar and
// plays with root motion off, so that travel stays in the body: during the jump the body runs ~1 m ahead of the actor
// and slides back when Lie_to starts. The copies remove only the net travel of the root bone (linear detrend), keeping
// the bounce and sway, and loop seamlessly. The source FBX and its import settings are not changed.
// Also points the cat's HearthActorAnimationPlayer slots at the copies (Run_F, and a Trot_F slot for the speed-matched gait)
// and saves the scene. Safe to run more than once.
var srcPath = "Assets/IndieCat Animals/Cats/Animations/A_Cat_Move.fbx";
var outDir = "Assets/Animations/Hearth/17F04/Clips";
var sb = new System.Text.StringBuilder();
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Animations/Hearth/17F04")) UnityEditor.AssetDatabase.CreateFolder("Assets/Animations/Hearth", "17F04");
if (!UnityEditor.AssetDatabase.IsValidFolder(outDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/Animations/Hearth/17F04", "Clips");
var made = new System.Collections.Generic.Dictionary<string, UnityEngine.AnimationClip>();
foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(srcPath)) {
    var src = o as UnityEngine.AnimationClip;
    if (src == null || (src.name != "Run_F" && src.name != "Trot_F") || src.name.StartsWith("__preview__")) continue;
    var clip = new UnityEngine.AnimationClip(); clip.name = "Cat_" + src.name + "_InPlace"; clip.frameRate = src.frameRate;
    float T = src.length;
    foreach (var b in UnityEditor.AnimationUtility.GetCurveBindings(src)) {
        var curve = UnityEditor.AnimationUtility.GetEditorCurve(src, b);
        if (curve == null) continue;
        bool rootPos = b.type == typeof(UnityEngine.Transform) && b.propertyName.StartsWith("m_LocalPosition") && (b.path == "Cat/Root" || b.path.EndsWith("/Root") || b.path == "Root");
        if (rootPos && curve.length > 1) {
            float v0 = curve.Evaluate(0f), v1 = curve.Evaluate(T), net = v1 - v0;
            var keys = curve.keys; float slope = T > 0f ? net / T : 0f;
            for (int k = 0; k < keys.Length; k++) { keys[k].value -= slope * keys[k].time; keys[k].inTangent -= slope; keys[k].outTangent -= slope; }
            curve.keys = keys;
            sb.Append(src.name + " " + b.path + " " + b.propertyName + " net travel removed " + net.ToString("F4") + " (local units)\n");
        }
        UnityEditor.AnimationUtility.SetEditorCurve(clip, b, curve);
    }
    foreach (var b in UnityEditor.AnimationUtility.GetObjectReferenceCurveBindings(src)) UnityEditor.AnimationUtility.SetObjectReferenceCurve(clip, b, UnityEditor.AnimationUtility.GetObjectReferenceCurve(src, b));
    clip.EnsureQuaternionContinuity();
    var st = UnityEditor.AnimationUtility.GetAnimationClipSettings(src); st.loopTime = true; st.loopBlend = false;
    UnityEditor.AnimationUtility.SetAnimationClipSettings(clip, st);
    var path = outDir + "/" + clip.name + ".anim";
    var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>(path);
    if (existing != null) { UnityEditor.EditorUtility.CopySerialized(clip, existing); existing.name = clip.name; UnityEditor.EditorUtility.SetDirty(existing); made[src.name] = existing; }
    else { UnityEditor.AssetDatabase.CreateAsset(clip, path); made[src.name] = clip; }
    sb.Append("  -> " + path + " length " + T.ToString("F2") + "s\n");
}
UnityEditor.AssetDatabase.SaveAssets();
if (!made.ContainsKey("Run_F") || !made.ContainsKey("Trot_F")) return sb + "source clips not found";

// Point the cat's clip slots at the copies.
var cat = UnityEngine.Object.FindObjectOfType<Hearth17F04CatGuideController>(true);
var player = cat != null ? cat.GetComponent<HearthActorAnimationPlayer>() : null;
if (player == null) return sb + "cat animation player not found";
var so = new UnityEditor.SerializedObject(player); var arr = so.FindProperty("clips");
int runIdx = -1, trotIdx = -1, walkIdx = -1;
for (int i = 0; i < arr.arraySize; i++) { var id = arr.GetArrayElementAtIndex(i).FindPropertyRelative("clipId").stringValue; if (id == "Run_F") runIdx = i; if (id == "Trot_F") trotIdx = i; if (id == "Walk_F") walkIdx = i; }
if (runIdx >= 0) arr.GetArrayElementAtIndex(runIdx).FindPropertyRelative("clip").objectReferenceValue = made["Run_F"];
if (trotIdx < 0) {
    arr.InsertArrayElementAtIndex(walkIdx >= 0 ? walkIdx : arr.arraySize - 1); trotIdx = (walkIdx >= 0 ? walkIdx : arr.arraySize - 2) + 1;   // copy of the Walk_F slot (same fade/foot IK), then renamed
    var e = arr.GetArrayElementAtIndex(trotIdx); e.FindPropertyRelative("clipId").stringValue = "Trot_F";
    e.FindPropertyRelative("loop").boolValue = true; e.FindPropertyRelative("playbackSpeed").floatValue = 1f;
}
arr.GetArrayElementAtIndex(trotIdx).FindPropertyRelative("clip").objectReferenceValue = made["Trot_F"];
so.ApplyModifiedProperties();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
sb.Append("slots:"); for (int i = 0; i < arr.arraySize; i++) { var e = arr.GetArrayElementAtIndex(i); var c = e.FindPropertyRelative("clip").objectReferenceValue; sb.Append(" " + e.FindPropertyRelative("clipId").stringValue + "=" + (c != null ? c.name : "-")); }
return sb.ToString();
