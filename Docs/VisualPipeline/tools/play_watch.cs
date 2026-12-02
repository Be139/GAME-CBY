// play_watch.cs (2026-12-02): run with the MCP CLI (code execute -f) after entering Play and before play_flow.sh; stays active until Play stops,
// including the end-card scene reload. Example:  ./Tools/Dev/unity-mcp.sh code execute -f Docs/VisualPipeline/tools/play_watch.cs
// Writes _work/play/regwatch.log, ending with "SUMMARY pages= cut= errors= warnings=" when Play stops:
//   PAGE  every subtitle page shown by any MinLoopSubtitlePlayer, with its line count against maxVisibleLines (CUT if over);
//   GAIT  every 0.5 s while the 17F02 wife exit, the 17F03 daughter night walk or the 17F04 cat guide is running;
//   LOG   every warning / error / exception from the console.
if (!UnityEngine.Application.isPlaying) return "not playing";
string logPath = "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/play/regwatch.log"; System.IO.File.WriteAllText(logPath, "");
var inv = System.Globalization.CultureInfo.InvariantCulture;
var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
System.Func<object, string, object> F = (o, n) => { if (o == null) return null; var t = o.GetType(); while (t != null) { var f = t.GetField(n, bf); if (f != null) return f.GetValue(o); t = t.BaseType; } return null; };
System.Action<string> log = s => System.IO.File.AppendAllText(logPath, UnityEngine.Time.realtimeSinceStartup.ToString("F1", inv) + " " + s + "\n");
var lastBody = new System.Collections.Generic.Dictionary<int, string>();
var lastPos = new System.Collections.Generic.Dictionary<string, UnityEngine.Vector3>();
double nextTick = 0, nextGait = 0; double lastGaitT = 0;
int pages = 0, cut = 0, errors = 0, warnings = 0;
UnityEngine.Application.LogCallback onLog = (msg, st, type) => {
    if (type == UnityEngine.LogType.Log) return;
    if (type == UnityEngine.LogType.Warning) warnings++; else errors++;
    string first = st == null ? "" : st.Split('\n')[0];
    log("LOG " + type + ": " + (msg.Length > 240 ? msg.Substring(0, 240) : msg).Replace("\n", " / ") + " @ " + first);
};
UnityEngine.Application.logMessageReceived += onLog;
System.Action<string, UnityEngine.Transform, string, double> gait = (who, root, extra, dt) => {
    if (root == null) return;
    UnityEngine.Vector3 p = root.position; string key = who;
    float spd = 0f;
    if (lastPos.ContainsKey(key) && dt > 0) { var d = p - lastPos[key]; d.y = 0f; spd = (float)(d.magnitude / dt); }
    lastPos[key] = p;
    log("GAIT " + who + " " + extra + " ground=" + spd.ToString("F2", inv) + " m/s pos=" + p.ToString("F2"));
};
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () => {
    if (!UnityEngine.Application.isPlaying) {
        UnityEditor.EditorApplication.update -= tick; UnityEngine.Application.logMessageReceived -= onLog;
        System.IO.File.AppendAllText(logPath, "SUMMARY pages=" + pages + " cut=" + cut + " errors=" + errors + " warnings=" + warnings + "\nSTOPPED\n"); return; }
    double now = UnityEditor.EditorApplication.timeSinceStartup;
    if (now < nextTick) return; nextTick = now + 0.1;
    try {
        foreach (var sp in UnityEngine.Object.FindObjectsOfType<MinLoopSubtitlePlayer>()) {
            var body = F(sp, "bodyText") as TMPro.TMP_Text; if (body == null) continue;
            int id = sp.GetInstanceID(); string text = body.gameObject.activeInHierarchy ? body.text : null;
            string prev; lastBody.TryGetValue(id, out prev);
            if (text == prev) continue; lastBody[id] = text;
            if (string.IsNullOrEmpty(text)) continue;
            body.ForceMeshUpdate(); int lines = body.textInfo.lineCount; pages++;
            bool over = lines > body.maxVisibleLines; if (over) cut++;
            var speaker = F(sp, "speakerText") as TMPro.TMP_Text;
            log("PAGE " + sp.name + " lines=" + lines + "/" + body.maxVisibleLines + (over ? " CUT" : "") + " [" + (speaker != null ? speaker.text : "") + "] " + (text.Length > 110 ? text.Substring(0, 110) + "..." : text).Replace("\n", " / "));
        }
        if (now >= nextGait) {
            double dt = lastGaitT > 0 ? now - lastGaitT : 0; lastGaitT = now; nextGait = now + 0.5;
            var c2 = UnityEngine.Object.FindObjectOfType<HearthCompanion17F02ReplayController>();
            var s2 = c2 != null ? F(c2, "currentStep") : null;
            if (s2 != null && s2.ToString() == "WifeExitLocked") {
                var drv = F(c2, "bedroomWifeAnimation") as HearthActorAnimatorDriver;
                var root = (F(c2, "bedroomWifeMoveRoot") as UnityEngine.Transform); var actor = F(c2, "bedroomWifeActor") as UnityEngine.GameObject; if (root == null && actor != null) root = actor.transform;
                gait("wife", root, "state=" + (drv != null ? drv.ActiveStateId : "-") + " animSpeed=" + (drv != null && drv.Animator != null ? drv.Animator.speed.ToString("F2", inv) : "-"), dt);
            }
            var c3 = UnityEngine.Object.FindObjectOfType<HearthCompanion17F03ReplayController>();
            var s3 = c3 != null ? F(c3, "currentStep") : null;
            if (s3 != null && s3.ToString() == "NightApproach") {
                var drv = F(c3, "daughterAnimation") as HearthActorAnimatorDriver;
                gait("daughter", F(c3, "daughterMoveRoot") as UnityEngine.Transform, "state=" + (drv != null ? drv.ActiveStateId : "-") + " animSpeed=" + (drv != null && drv.Animator != null ? drv.Animator.speed.ToString("F2", inv) : "-"), dt);
            }
            var cat = UnityEngine.Object.FindObjectOfType<Hearth17F04CatGuideController>();
            if (cat != null && cat.IsRunning) {
                var pl = cat.GetComponent<HearthActorAnimationPlayer>(); var clip = pl != null ? F(pl, "currentClip") as UnityEngine.AnimationClip : null;
                object pb = pl != null ? F(pl, "currentPlaybackSpeed") : null;
                gait("cat", (F(cat, "actorRoot") as UnityEngine.Transform) ?? cat.transform, "clip=" + (clip != null ? clip.name : "-") + " playback=" + (pb is float ? ((float)pb).ToString("F2", inv) : "-"), dt);
            }
            else lastPos.Remove("cat");
        }
    } catch (System.Exception e) { log("WATCH ERR " + e.Message); }
};
UnityEditor.EditorApplication.update += tick;
return "watching";
