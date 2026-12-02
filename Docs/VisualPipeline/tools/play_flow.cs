// Play-mode route driver (extends play_seq.cs). Steps separated by ';':
//   wait S | shot NAME | adv | skipintro | auto on|off (advance manual lines every 1.2 s, finish hold prompts after 1.5 s)
//   call TYPE METHOD [ARG] (reflection on the first active instance; ARG parsed to the parameter type, enums by name)
//   obj GAMEOBJECT METHOD [ARG] (reflection on the first component of that object that has METHOD)
//   until TYPE MEMBER VALUE TIMEOUT (waits until the field/property's ToString() equals VALUE)
// Writes one line per step plus every error/exception to _work/play/flow.log; "DONE" at the end.
if (!UnityEngine.Application.isPlaying) return "not playing";
var steps = new System.Collections.Generic.Queue<string>("SCRIPT_TOKEN".Split(';'));
string dir = "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/play/"; string logPath = dir + "flow.log"; System.IO.File.WriteAllText(logPath, "");
var inv = System.Globalization.CultureInfo.InvariantCulture;
var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
double next = UnityEditor.EditorApplication.timeSinceStartup; int total = steps.Count;
bool auto = false; double nextAuto = 0; var holdSeen = new System.Collections.Generic.Dictionary<int, double>();
string untilType = null, untilMember = null, untilValue = null; double untilEnd = 0, untilStart = 0;
System.Func<string, System.Type> findType = n => { foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies()) { var t = asm.GetType(n); if (t != null) return t; } return null; };
System.Func<System.Type, UnityEngine.Object> findInst = t => { UnityEngine.Object best = null; foreach (var o in UnityEngine.Object.FindObjectsOfType(t, true)) { var b = o as UnityEngine.Behaviour; if (b != null && b.isActiveAndEnabled) return o; if (best == null) best = o; } return best; };
System.Func<object, string, object> member = (o, m) => { if (o == null) return null; var t = o.GetType(); while (t != null) { var f = t.GetField(m, bf); if (f != null) return f.GetValue(o); var p = t.GetProperty(m, bf); if (p != null) return p.GetValue(o); t = t.BaseType; } return null; };
System.Func<object, string, string, string> invoke = (o, m, arg) => {
    foreach (var mi in o.GetType().GetMethods(bf)) {
        if (mi.Name != m) continue; var ps = mi.GetParameters();
        if (arg == null && ps.Length == 0) { mi.Invoke(o, null); return "ok"; }
        if (arg != null && ps.Length == 1) { var pt = ps[0].ParameterType; object v = pt.IsEnum ? System.Enum.Parse(pt, arg) : pt == typeof(string) ? (object)arg : System.Convert.ChangeType(arg, pt, inv); mi.Invoke(o, new[] { v }); return "ok"; }
    }
    return "NO METHOD";
};
System.Func<string> state = () => {
    var sb = new System.Text.StringBuilder();
    foreach (var f in UnityEngine.Object.FindObjectsOfType<MinLoopFlowController>()) sb.Append("stage=" + f.CurrentStage + " res=" + f.ActiveReplayResidentId + " ");
    foreach (var f in UnityEngine.Object.FindObjectsOfType<HearthLobbyFlowController>()) sb.Append("lobby=" + f.CurrentStage + " ");
    var c2 = UnityEngine.Object.FindObjectOfType<HearthCompanion17F02ReplayController>(); if (c2 != null) { var s = member(c2, "currentStep"); if (s != null && s.ToString() != "Inactive") sb.Append("f02=" + s + " "); }
    var c3 = UnityEngine.Object.FindObjectOfType<HearthCompanion17F03ReplayController>(); if (c3 != null) { var s = member(c3, "currentStep"); if (s != null && s.ToString() != "Inactive") sb.Append("f03=" + s + " "); }
    var c4 = UnityEngine.Object.FindObjectOfType<Hearth17F04FinaleController>(); if (c4 != null) { var s = member(c4, "currentStage"); if (s != null && s.ToString() != "Inactive") sb.Append("f04=" + s + " "); }
    foreach (var t in UnityEngine.Object.FindObjectsOfType<TMPro.TMP_Text>()) if (t.name == "Body" && t.gameObject.activeInHierarchy && !string.IsNullOrEmpty(t.text) && t.canvas != null && t.canvas.rootCanvas.name.Contains("Subtitle")) sb.Append("Body=[" + (t.text.Length > 40 ? t.text.Substring(0, 40) : t.text) + "] ");
    return sb.ToString();
};
UnityEngine.Application.LogCallback onLog = (msg, st, type) => {
    if (type == UnityEngine.LogType.Log) return;
    string first = st == null ? "" : st.Split('\n')[0];
    System.IO.File.AppendAllText(logPath, "  !" + type + ": " + (msg.Length > 260 ? msg.Substring(0, 260) : msg).Replace("\n", " / ") + " @ " + first + "\n");
};
UnityEngine.Application.logMessageReceived += onLog;
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () => {
    double now = UnityEditor.EditorApplication.timeSinceStartup;
    if (!UnityEngine.Application.isPlaying) { UnityEditor.EditorApplication.update -= tick; UnityEngine.Application.logMessageReceived -= onLog; System.IO.File.AppendAllText(logPath, "STOPPED\n"); return; }
    if (auto && now >= nextAuto) {
        nextAuto = now + 1.2;
        foreach (var sp in UnityEngine.Object.FindObjectsOfType<MinLoopSubtitlePlayer>()) if (sp.IsPlaying) sp.RequestManualAdvance();
        foreach (var hp in UnityEngine.Object.FindObjectsOfType<HearthCompanionHoldPrompt>()) {
            int id = hp.GetInstanceID();
            if (hp.IsVisible) { if (!holdSeen.ContainsKey(id)) holdSeen[id] = now; else if (now - holdSeen[id] > 1.5) { hp.ForceComplete(); holdSeen.Remove(id); System.IO.File.AppendAllText(logPath, now.ToString("F1", inv) + " auto: hold completed on " + hp.name + " | " + state() + "\n"); } }
            else holdSeen.Remove(id);
        }
    }
    if (untilType != null) {
        var ty = findType(untilType); var o = ty == null ? null : findInst(ty); var v = member(o, untilMember); bool hit = v != null && v.ToString() == untilValue;
        if (!hit && now < untilEnd) return;
        System.IO.File.AppendAllText(logPath, now.ToString("F1", inv) + " until " + untilMember + "=" + untilValue + (hit ? " reached after " + (now - untilStart).ToString("F1", inv) + "s" : " TIMEOUT (now " + v + ")") + " | " + state() + "\n");
        untilType = null; next = now + 0.3; return;
    }
    if (now < next) return;
    if (steps.Count == 0) { UnityEditor.EditorApplication.update -= tick; UnityEngine.Application.logMessageReceived -= onLog; System.IO.File.AppendAllText(logPath, "DONE\n"); return; }
    var st = steps.Dequeue().Trim(); if (st.Length == 0) return; var a = st.Split(' '); string note = "";
    try {
        if (a[0] == "wait") next = now + double.Parse(a[1], inv);
        else if (a[0] == "shot") { UnityEngine.ScreenCapture.CaptureScreenshot(dir + a[1] + ".png"); next = now + 0.3; }
        else if (a[0] == "adv") { foreach (var sp in UnityEngine.Object.FindObjectsOfType<MinLoopSubtitlePlayer>()) sp.RequestManualAdvance(); next = now + 1.0; }
        else if (a[0] == "skipintro") { foreach (var c in UnityEngine.Object.FindObjectsOfType<HearthIntroCinematic>(true)) c.Skip(); next = now + 0.5; }
        else if (a[0] == "auto") { auto = a[1] == "on"; next = now + 0.1; }
        else if (a[0] == "call") { var t = findType(a[1]); var o = t == null ? null : findInst(t); note = o == null ? "NOT FOUND" : invoke(o, a[2], a.Length > 3 ? a[3] : null); next = now + 0.5; }
        else if (a[0] == "obj") {
            UnityEngine.GameObject go = null; foreach (var tr in UnityEngine.Object.FindObjectsOfType<UnityEngine.Transform>(true)) if (tr.name == a[1] && (go == null || tr.gameObject.activeInHierarchy)) go = tr.gameObject;
            note = "NOT FOUND";
            if (go != null) { note = "NO METHOD"; foreach (var c in go.GetComponents<UnityEngine.MonoBehaviour>()) { if (c == null) continue; var r = invoke(c, a[2], a.Length > 3 ? a[3] : null); if (r == "ok") { note = "ok " + c.GetType().Name; break; } } }
            next = now + 0.5;
        }
        else if (a[0] == "until") { untilType = a[1]; untilMember = a[2]; untilValue = a[3]; untilStart = now; untilEnd = now + double.Parse(a[4], inv); return; }
        else note = "unknown step";
    } catch (System.Exception e) { note = "ERR " + (e.InnerException ?? e).Message; }
    System.IO.File.AppendAllText(logPath, now.ToString("F1", inv) + " " + st + " " + note + " | " + state() + "\n");
};
UnityEditor.EditorApplication.update += tick;
return "started " + total + " steps";
