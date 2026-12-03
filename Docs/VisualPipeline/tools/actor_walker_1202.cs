// 2026-12-02: puts the shared HearthActorWalker on the two walking story actors and wires it to
// their replay controllers (safe to run again). Run in Edit mode with SampleScene open; saves the scene.
//   17F02 Claire  Actor_Wife_17F02_BedroomRuntimeRoot  1.15 m/s, walk state WalkLoop (playback 0.77 matches 1.15 m/s)
//   17F03 Ava     daughter move root                  1.10 m/s, walk state Walk (playback 1.86 matches 1.10 m/s)
// Both: acceleration / deceleration 1.6 m/s², turn 220°/s, corner radius 0.3 m, settle over the last 0.5 m,
// walk-cycle cadence follows the speed down to 0.4x.
var sb = new System.Text.StringBuilder();
System.Action<HearthActorWalker, float, HearthActorAnimatorDriver, string> setup = (w, speed, driver, state) => {
    w.Configure(speed, 220f, driver, state);
    var so = new UnityEditor.SerializedObject(w);
    so.FindProperty("acceleration").floatValue = 1.6f;
    so.FindProperty("deceleration").floatValue = 1.6f;
    so.FindProperty("cornerRadius").floatValue = 0.3f;
    so.FindProperty("settleDistance").floatValue = 0.5f;
    so.FindProperty("minimumCadence").floatValue = 0.4f;
    so.FindProperty("useGameClock").boolValue = true;
    so.FindProperty("timeoutFactor").floatValue = 3f;
    so.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.EditorUtility.SetDirty(w); };
System.Func<UnityEngine.Transform, HearthActorWalker> ensure = root => {
    var w = root.GetComponent<HearthActorWalker>();
    if (w == null) w = root.gameObject.AddComponent<HearthActorWalker>();
    return w; };

var f2 = UnityEngine.Object.FindObjectOfType<HearthCompanion17F02ReplayController>(true);
var f3 = UnityEngine.Object.FindObjectOfType<HearthCompanion17F03ReplayController>(true);
if (f2 == null || f3 == null) return "replay controllers missing";

var so2 = new UnityEditor.SerializedObject(f2);
var wifeRoot = so2.FindProperty("bedroomWifeMoveRoot").objectReferenceValue as UnityEngine.Transform;
if (wifeRoot == null) { var actor = so2.FindProperty("bedroomWifeActor").objectReferenceValue as UnityEngine.GameObject; if (actor != null) wifeRoot = actor.transform; }
var wifeDriver = so2.FindProperty("bedroomWifeAnimation").objectReferenceValue as HearthActorAnimatorDriver;
var wifeWalkState = so2.FindProperty("bedroomWifeWalkLoopAnimationId").stringValue;
if (wifeRoot == null) return "17F02 wife move root missing";
var wifeWalker = ensure(wifeRoot);
setup(wifeWalker, 1.15f, wifeDriver, wifeWalkState);
so2.FindProperty("bedroomWifeWalker").objectReferenceValue = wifeWalker;
so2.ApplyModifiedPropertiesWithoutUndo();
sb.AppendLine("17F02: walker on " + wifeRoot.name + ", driver " + (wifeDriver != null ? wifeDriver.name : "none") + ", state " + wifeWalkState);

var so3 = new UnityEditor.SerializedObject(f3);
var daughterRoot = so3.FindProperty("daughterMoveRoot").objectReferenceValue as UnityEngine.Transform;
var daughterDriver = so3.FindProperty("daughterAnimation").objectReferenceValue as HearthActorAnimatorDriver;
var daughterWalkState = so3.FindProperty("daughterWalkId").stringValue;
if (daughterRoot == null) return sb + "17F03 daughter move root missing";
var daughterWalker = ensure(daughterRoot);
setup(daughterWalker, 1.1f, daughterDriver, daughterWalkState);
so3.FindProperty("daughterWalker").objectReferenceValue = daughterWalker;
so3.ApplyModifiedPropertiesWithoutUndo();
sb.AppendLine("17F03: walker on " + daughterRoot.name + ", driver " + (daughterDriver != null ? daughterDriver.name : "none") + ", state " + daughterWalkState);

var scene = f2.gameObject.scene;
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
sb.AppendLine("scene saved");
return sb.ToString();
