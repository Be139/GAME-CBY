// 2026-12-02: walk cadence and stop poses for the 17F02 wife and 17F03 daughter (scene data only; safe to run again).
// - Leg cadence matched to the move speed (measured with the runtime animation pipeline, world units):
//   wife  "Walking" legs 1.50 m/s at playback 1, moves 1.15 m/s  -> WalkLoop playback 0.77
//   daughter "Walk" legs 0.59 m/s at playback 1 (scale 0.861), moves 1.10 m/s -> Walk playback 1.86
//   Route anchors, walk speeds and timings are unchanged.
// - Wife: new "StandIdle" state (CityPeople idle_f_1_150f, humanoid, same character family) in BedroomWife17F02.controller
//   and a matching driver slot. HearthCompanion17F02ReplayController blends into it at the door pause and outside the door
//   instead of freezing the walk on a mid-stride frame.
float wifeWalkPlayback = 0.77f, daughterWalkPlayback = 1.86f;
var idlePath = "Assets/DenysAlmaral/CityPeople/Animations/idle_f_1_150f.fbx";
var sb = new System.Text.StringBuilder();
var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
System.Func<object, string, object> F = (o, n) => { if (o == null) return null; var t = o.GetType(); while (t != null) { var f = t.GetField(n, bf); if (f != null) return f.GetValue(o); t = t.BaseType; } return null; };
System.Func<UnityEditor.SerializedProperty, string, UnityEditor.SerializedProperty> slotOf = (list, id) => { for (int i = 0; i < list.arraySize; i++) { var e = list.GetArrayElementAtIndex(i); if (e.FindPropertyRelative("stateId").stringValue == id) return e; } return null; };

var c2 = UnityEngine.Object.FindObjectOfType<HearthCompanion17F02ReplayController>(true);
var wife = F(c2, "bedroomWifeAnimation") as HearthActorAnimatorDriver;
var c3 = UnityEngine.Object.FindObjectOfType<HearthCompanion17F03ReplayController>(true);
var daughter = F(c3, "daughterAnimation") as HearthActorAnimatorDriver;
if (wife == null || daughter == null) return "driver missing: wife=" + (wife != null) + " daughter=" + (daughter != null);

// 1. StandIdle state in the wife's controller.
UnityEngine.AnimationClip idle = null;
foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(idlePath)) { var c = o as UnityEngine.AnimationClip; if (c != null && !c.name.StartsWith("__preview__")) { idle = c; break; } }
if (idle == null) return "idle clip missing at " + idlePath;
var ac = wife.Animator.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
if (ac == null) return "wife controller missing";
UnityEditor.Animations.AnimatorState standState = null;
foreach (var cs in ac.layers[0].stateMachine.states) if (cs.state.name == "StandIdle") standState = cs.state;
if (standState == null) {
    var sm = ac.layers[0].stateMachine; var keepDefault = sm.defaultState;
    standState = sm.AddState("StandIdle", new UnityEngine.Vector3(300f, 260f, 0f));
    sm.defaultState = keepDefault;
    sb.Append("added state StandIdle to " + UnityEditor.AssetDatabase.GetAssetPath(ac) + "\n");
}
standState.motion = idle; standState.writeDefaultValues = true;
UnityEditor.EditorUtility.SetDirty(ac);

// 2. Driver slots: StandIdle (new), WalkLoop cadence.
var so = new UnityEditor.SerializedObject(wife); var arr = so.FindProperty("states");
var walk = slotOf(arr, "WalkLoop"); if (walk == null) return "wife WalkLoop slot missing";
var stand = slotOf(arr, "StandIdle");
if (stand == null) {
    arr.InsertArrayElementAtIndex(arr.arraySize - 1); stand = arr.GetArrayElementAtIndex(arr.arraySize - 1);
    sb.Append("added wife driver slot StandIdle\n");
}
stand.FindPropertyRelative("stateId").stringValue = "StandIdle"; stand.FindPropertyRelative("stateName").stringValue = "StandIdle";
stand.FindPropertyRelative("clip").objectReferenceValue = idle; stand.FindPropertyRelative("loop").boolValue = true;
stand.FindPropertyRelative("applyRootMotion").boolValue = false; stand.FindPropertyRelative("stabilizeAnimatorTransform").boolValue = true;
stand.FindPropertyRelative("fadeSeconds").floatValue = 0.35f; stand.FindPropertyRelative("playbackSpeed").floatValue = 1f;
walk.FindPropertyRelative("playbackSpeed").floatValue = wifeWalkPlayback;
so.ApplyModifiedProperties();

var so3 = new UnityEditor.SerializedObject(daughter); var arr3 = so3.FindProperty("states");
var dwalk = slotOf(arr3, (string)F(c3, "daughterWalkId")); if (dwalk == null) return "daughter walk slot missing";
dwalk.FindPropertyRelative("playbackSpeed").floatValue = daughterWalkPlayback;
so3.ApplyModifiedProperties();

// 3. Controller field (default value already "StandIdle"; set explicitly so an older serialized value cannot hide it).
var soc = new UnityEditor.SerializedObject(c2); var idProp = soc.FindProperty("bedroomWifeStandIdleAnimationId");
if (idProp != null) { idProp.stringValue = "StandIdle"; soc.ApplyModifiedProperties(); } else sb.Append("WARNING: controller field bedroomWifeStandIdleAnimationId not found (compile first)\n");

UnityEditor.AssetDatabase.SaveAssets();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
sb.Append("wife WalkLoop playback " + wifeWalkPlayback + ", daughter Walk playback " + daughterWalkPlayback + ", idle clip " + idle.name + " " + idle.length.ToString("F2") + "s (humanoid=" + idle.humanMotion + ")\n");
sb.Append("wife slots:"); for (int i = 0; i < arr.arraySize; i++) sb.Append(" " + arr.GetArrayElementAtIndex(i).FindPropertyRelative("stateId").stringValue + "@" + arr.GetArrayElementAtIndex(i).FindPropertyRelative("playbackSpeed").floatValue);
return sb.ToString();
