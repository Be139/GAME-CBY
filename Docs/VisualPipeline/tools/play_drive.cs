// Play-mode driver for acceptance checks: play.sh CMD SHOT   (CMD: state | skipintro | adv (advance the dialogue line) | call:<MinLoopDebugHotkeys method> | flow:<MinLoopFlowController method> | msg:<Type>:<Method> | obj:<GameObject name>:<Method> | list | rib:on | rib:off)
// Reports flow state and the live values of the UI motion components, then saves a Game view screenshot to _work/play/SHOT.png.
var sb = new System.Text.StringBuilder(); string cmd = "CMD_TOKEN";
if (cmd == "rib:on") { UnityEditor.PlayerSettings.runInBackground = true; return "runInBackground=true"; }
if (cmd == "rib:off") { UnityEditor.PlayerSettings.runInBackground = false; UnityEditor.AssetDatabase.SaveAssets(); return "runInBackground=false"; }
if (!UnityEngine.Application.isPlaying) return "not playing";
sb.Append("t=" + UnityEngine.Time.realtimeSinceStartup.ToString("F1") + " ");
if (cmd == "skipintro") foreach (var c in UnityEngine.Object.FindObjectsOfType<HearthIntroCinematic>(true)) { c.Skip(); sb.Append("intro skipped "); }
if (cmd.StartsWith("call:")) foreach (var h in UnityEngine.Object.FindObjectsOfType<MinLoopDebugHotkeys>(true)) { h.SendMessage(cmd.Substring(5)); sb.Append("called " + cmd.Substring(5) + " "); break; }
if (cmd.StartsWith("flow:")) foreach (var h in UnityEngine.Object.FindObjectsOfType<MinLoopFlowController>(true)) { h.SendMessage(cmd.Substring(5)); sb.Append("flow " + cmd.Substring(5) + " "); break; }
if (cmd == "adv") foreach (var sp in UnityEngine.Object.FindObjectsOfType<MinLoopSubtitlePlayer>(true)) { var fi = typeof(MinLoopSubtitlePlayer).GetField("manualAdvanceRequested", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); if (fi != null) fi.SetValue(sp, true); }
if (cmd.StartsWith("obj:")) { var parts = cmd.Split(':'); foreach (var tr in UnityEngine.Object.FindObjectsOfType<UnityEngine.Transform>(true)) if (tr.name == parts[1]) { tr.gameObject.SendMessage(parts[2]); sb.Append("sent " + parts[2] + " to " + parts[1] + " "); break; } }
if (cmd == "list") { foreach (var mb in UnityEngine.Object.FindObjectsOfType<UnityEngine.MonoBehaviour>(true)) { var tn = mb.GetType().Name; if (tn.EndsWith("Interactable") || tn == "ResidentTerminalFlow" || tn == "HearthTvTerminalController") sb.Append(tn + "@" + mb.name + (mb.gameObject.activeInHierarchy ? "" : "(off)") + " | "); } return sb.ToString(); }
if (cmd.StartsWith("msg:")) { var parts = cmd.Split(':'); foreach (var mb in UnityEngine.Object.FindObjectsOfType<UnityEngine.MonoBehaviour>(true)) if (mb.GetType().Name == parts[1]) { mb.SendMessage(parts[2]); sb.Append("sent " + parts[1] + "." + parts[2] + " on " + mb.name + " "); break; } }
foreach (var c in UnityEngine.Object.FindObjectsOfType<HearthIntroCinematic>(true)) sb.Append("intro=" + c.IsPlaying + " ");
foreach (var f in UnityEngine.Object.FindObjectsOfType<HearthLobbyFlowController>(true)) sb.Append("lobby=" + f.CurrentStage + " ");
foreach (var f in UnityEngine.Object.FindObjectsOfType<MinLoopFlowController>(true)) sb.Append("stage=" + f.CurrentStage + " ");
var cam = UnityEngine.Camera.main; if (cam != null) sb.Append("cam=" + cam.name + "@" + cam.transform.position.ToString("F0") + " ");
foreach (var r in UnityEngine.Object.FindObjectsOfType<HearthUiStreamRoll>()) { var rt = r.transform.Find("V3_StreamMask/V3_StreamRoll") as UnityEngine.RectTransform; sb.Append("roll.y=" + (rt != null ? rt.anchoredPosition.y.ToString("F1") : "?") + " "); }
foreach (var e in UnityEngine.Object.FindObjectsOfType<HearthUiEcgLine>()) sb.Append("ecg.on "); foreach (var e in UnityEngine.Object.FindObjectsOfType<HearthUiLoopBar>()) sb.Append("loopbar.on ");
foreach (var w in UnityEngine.Object.FindObjectsOfType<HearthUiWaveBars>()) sb.Append("wave[" + w.transform.parent.name + "] ");
foreach (var t in UnityEngine.Object.FindObjectsOfType<TMPro.TMP_Text>()) if ((t.name == "Body" || t.name == "Speaker") && t.gameObject.activeInHierarchy && !string.IsNullOrEmpty(t.text) && t.canvas != null && t.canvas.rootCanvas.name.Contains("Subtitle")) sb.Append(t.name + "=[" + (t.text.Length > 46 ? t.text.Substring(0, 46) : t.text) + "] ");
UnityEngine.ScreenCapture.CaptureScreenshot("D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/play/SHOT_TOKEN.png");
return sb.ToString();
