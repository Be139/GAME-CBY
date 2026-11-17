// Play-mode sequencer for acceptance checks: play_seq.sh "step; step; ..."   Runs the steps on the editor update loop (exact timing, no CLI round trip per step)
// and appends one line per step to _work/play/seq.log ("DONE" at the end).  Steps:
//   wait S | shot NAME | adv [S] (advance the dialogue line, then wait S, default 1) | skipintro | obj GAMEOBJECT METHOD | msg TYPE METHOD
if (!UnityEngine.Application.isPlaying) return "not playing";
var steps = new System.Collections.Generic.Queue<string>("SCRIPT_TOKEN".Split(';'));
string dir = "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/play/"; string logPath = dir + "seq.log"; System.IO.File.WriteAllText(logPath, "");
double next = UnityEditor.EditorApplication.timeSinceStartup; int total = steps.Count;
var inv = System.Globalization.CultureInfo.InvariantCulture;
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () => {
    double now = UnityEditor.EditorApplication.timeSinceStartup;
    if (!UnityEngine.Application.isPlaying) { UnityEditor.EditorApplication.update -= tick; System.IO.File.AppendAllText(logPath, "STOPPED\n"); return; }
    if (now < next) return;
    if (steps.Count == 0) { UnityEditor.EditorApplication.update -= tick; System.IO.File.AppendAllText(logPath, "DONE\n"); return; }
    var st = steps.Dequeue().Trim(); if (st.Length == 0) return; var a = st.Split(' '); string note = "";
    try {
        if (a[0] == "wait") next = now + double.Parse(a[1], inv);
        else if (a[0] == "shot") { UnityEngine.ScreenCapture.CaptureScreenshot(dir + a[1] + ".png"); next = now + 0.2; }
        else if (a[0] == "adv") { var fi = typeof(MinLoopSubtitlePlayer).GetField("manualAdvanceRequested", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); foreach (var sp in UnityEngine.Object.FindObjectsOfType<MinLoopSubtitlePlayer>(true)) fi.SetValue(sp, true); next = now + (a.Length > 1 ? double.Parse(a[1], inv) : 1.0); }
        else if (a[0] == "skipintro") { foreach (var c in UnityEngine.Object.FindObjectsOfType<HearthIntroCinematic>(true)) c.Skip(); next = now + 0.5; }
        else if (a[0] == "obj") { bool hit = false; foreach (var tr in UnityEngine.Object.FindObjectsOfType<UnityEngine.Transform>(true)) if (tr.name == a[1]) { tr.gameObject.SendMessage(a[2]); hit = true; break; } note = hit ? "sent" : "NOT FOUND"; next = now + 0.3; }
        else if (a[0] == "msg") { bool hit = false; foreach (var mb in UnityEngine.Object.FindObjectsOfType<UnityEngine.MonoBehaviour>(true)) if (mb.GetType().Name == a[1]) { mb.SendMessage(a[2]); hit = true; break; } note = hit ? "sent" : "NOT FOUND"; next = now + 0.3; }
        else note = "unknown step";
    } catch (System.Exception e) { note = "ERR " + e.Message; }
    var sb = new System.Text.StringBuilder();
    foreach (var f in UnityEngine.Object.FindObjectsOfType<HearthLobbyFlowController>(true)) sb.Append("lobby=" + f.CurrentStage + " ");
    foreach (var f in UnityEngine.Object.FindObjectsOfType<MinLoopFlowController>(true)) sb.Append("stage=" + f.CurrentStage + " ");
    foreach (var t in UnityEngine.Object.FindObjectsOfType<TMPro.TMP_Text>()) if (t.name == "Body" && t.gameObject.activeInHierarchy && !string.IsNullOrEmpty(t.text) && t.canvas != null && t.canvas.rootCanvas.name.Contains("Subtitle")) sb.Append("Body=[" + (t.text.Length > 40 ? t.text.Substring(0, 40) : t.text) + "] ");
    foreach (var r in UnityEngine.Object.FindObjectsOfType<HearthUiStreamRoll>()) { var rt = r.transform.Find("V3_StreamMask/V3_StreamRoll") as UnityEngine.RectTransform; if (rt != null) sb.Append("roll.y=" + rt.anchoredPosition.y.ToString("F1") + " "); }
    System.IO.File.AppendAllText(logPath, now.ToString("F1", inv) + " " + st + " " + note + " | " + sb + "\n");
};
UnityEditor.EditorApplication.update += tick;
return "started " + total + " steps";
