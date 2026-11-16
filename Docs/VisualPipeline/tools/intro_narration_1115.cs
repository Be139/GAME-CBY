// 2026-11-15: the opening narration (seven Corporate Voice lines, requested by the user on this date) as a normal dialogue sequence, played by the game's subtitle player during the intro.
//   - measures loudness of the seven clips against the rest of the voice collection (RMS over non-silent frames, dBFS)
//   - writes Assets/Data/MinLoop/Dialogues/Prologue/Prologue_HEARTHCommercial.asset (AudioComplete: lines advance on their own, Space does nothing)
//   - links it to Gameplay/IntroCinematic together with the lobby's subtitle player and startup fader; no skip key; overlay canvas goes to the IntroCinematic band (below Dialogue)
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var sb = new System.Text.StringBuilder();
const string VoiceDir = "Assets/Audio/HEARTH/Dialogue/FinalVoiceCollection_2026-07-31";
System.Func<UnityEngine.AudioClip, float[]> Loud = clip => {
    if (clip == null) return null; if (clip.loadState != UnityEngine.AudioDataLoadState.Loaded) clip.LoadAudioData();
    var data = new float[clip.samples * clip.channels]; if (!clip.GetData(data, 0)) return null;
    int win = clip.frequency * clip.channels / 20; double sum = 0; int used = 0; float peak = 0f;
    for (int i = 0; i + win <= data.Length; i += win) { double s = 0; for (int j = 0; j < win; j++) { float v = data[i + j]; s += v * v; if (v > peak) peak = v; else if (-v > peak) peak = -v; } double rms = System.Math.Sqrt(s / win); if (rms > 0.0056) { sum += s / win; used++; } }
    if (used == 0) return null; return new[] { (float)(10.0 * System.Math.Log10(sum / used)), 20f * UnityEngine.Mathf.Log10(UnityEngine.Mathf.Max(peak, 1e-5f)) }; };
var others = new System.Collections.Generic.List<float>(); var byPrefix = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<float>>();
var pro = new System.Collections.Generic.SortedDictionary<string, UnityEngine.AudioClip>();
foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:AudioClip", new[] { VoiceDir })) { var path = UnityEditor.AssetDatabase.GUIDToAssetPath(g); var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(path); var name = System.IO.Path.GetFileNameWithoutExtension(path);
    if (name.StartsWith("Prologue_HEARTHCommercial")) { pro[name] = clip; continue; }
    var l = Loud(clip); if (l == null) continue; others.Add(l[0]); string key = name.Contains("FieldUnit") ? "FieldUnit" : name.Contains("_Mia_") ? "Mia" : name.Contains("SynthVoice") ? "SynthVoice" : "Residents"; if (!byPrefix.ContainsKey(key)) byPrefix[key] = new System.Collections.Generic.List<float>(); byPrefix[key].Add(l[0]); }
others.Sort(); float median = others.Count > 0 ? others[others.Count / 2] : 0f;
sb.AppendLine("other voice clips " + others.Count + ": median " + median.ToString("F1") + " dB, 10%-90% " + others[others.Count / 10].ToString("F1") + " .. " + others[others.Count * 9 / 10].ToString("F1"));
foreach (var kv in byPrefix) { kv.Value.Sort(); sb.AppendLine("  " + kv.Key + " x" + kv.Value.Count + " median " + kv.Value[kv.Value.Count / 2].ToString("F1")); }
float proSum = 0f; int proN = 0;
foreach (var kv in pro) { var l = Loud(kv.Value); sb.AppendLine("  " + kv.Key.Replace("Prologue_HEARTHCommercial_", "") + " " + kv.Value.length.ToString("F2") + " s  rms " + (l != null ? l[0].ToString("F1") : "?") + " dB  peak " + (l != null ? l[1].ToString("F1") : "?")); if (l != null) { proSum += l[0]; proN++; } }
float proMean = proN > 0 ? proSum / proN : 0f; sb.AppendLine("prologue mean " + proMean.ToString("F1") + " dB, difference to median " + (proMean - median).ToString("F1") + " dB");
if (pro.Count != 7) return sb + "expected 7 prologue clips, found " + pro.Count;
// ---- sequence asset ----
System.IO.Directory.CreateDirectory("Assets/Data/MinLoop/Dialogues/Prologue"); UnityEditor.AssetDatabase.Refresh();
var seqPath = "Assets/Data/MinLoop/Dialogues/Prologue/Prologue_HEARTHCommercial.asset";
var seq = UnityEditor.AssetDatabase.LoadAssetAtPath<HearthDialogueSequence>(seqPath);
if (seq == null) { seq = UnityEngine.ScriptableObject.CreateInstance<HearthDialogueSequence>(); UnityEditor.AssetDatabase.CreateAsset(seq, seqPath); }
var so = new UnityEditor.SerializedObject(seq);
so.FindProperty("sequenceId").stringValue = "Prologue_HEARTHCommercial";
so.FindProperty("notes").stringValue = "Opening narration for the intro camera sequence (HearthIntroCinematic). Re-added on 2026-11-15 at the user's request. Text from HEARTH_ElevenLabs_v3_API_Voice_Lines_Manual_Revision.jsonl with the performance tags removed; it is not in the formal script file, so the final-script sync does not manage it. Lines advance when their audio ends.";
so.FindProperty("dialogueChannel").enumValueIndex = 0; so.FindProperty("defaultSpeakerSide").enumValueIndex = 0; so.FindProperty("advancePolicy").enumValueIndex = 1; so.FindProperty("postSequenceDelay").floatValue = 0.4f;
var rows = System.IO.File.ReadAllLines("D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/target/prologue_lines.tsv", System.Text.Encoding.UTF8);
var lines = so.FindProperty("lines"); lines.arraySize = rows.Length;
for (int i = 0; i < rows.Length; i++) { var f = rows[i].Split('\t'); var e = lines.GetArrayElementAtIndex(i); var clip = pro[f[0]];
    e.FindPropertyRelative("lineId").stringValue = f[0]; e.FindPropertyRelative("presentationKind").enumValueIndex = 2; e.FindPropertyRelative("dialogueMode").enumValueIndex = 0; e.FindPropertyRelative("speakerSide").enumValueIndex = 0; e.FindPropertyRelative("advancePolicy").enumValueIndex = 2;
    e.FindPropertyRelative("startDelay").floatValue = i == 0 ? 0.2f : 0.45f; e.FindPropertyRelative("speaker").stringValue = f[1]; e.FindPropertyRelative("text").stringValue = f[2];
    e.FindPropertyRelative("holdSeconds").floatValue = clip.length; e.FindPropertyRelative("voiceClip").objectReferenceValue = clip; e.FindPropertyRelative("durationMode").enumValueIndex = 0; e.FindPropertyRelative("voiceTailSeconds").floatValue = 0.3f; }
so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(seq); UnityEditor.AssetDatabase.SaveAssets();
// ---- link to the intro ----
HearthIntroCinematic intro = null; foreach (var c in UnityEngine.Object.FindObjectsOfType<HearthIntroCinematic>(true)) intro = c; if (intro == null) return sb + "no intro object";
HearthLobbyFlowController flow = null; foreach (var c in UnityEngine.Object.FindObjectsOfType<HearthLobbyFlowController>(true)) flow = c; var fso = new UnityEditor.SerializedObject(flow);
var iso = new UnityEditor.SerializedObject(intro);
iso.FindProperty("narrationPlayer").objectReferenceValue = fso.FindProperty("subtitlePlayer").objectReferenceValue; iso.FindProperty("narration").objectReferenceValue = seq; iso.FindProperty("faderToHold").objectReferenceValue = fso.FindProperty("screenFader").objectReferenceValue;
iso.FindProperty("fitShotsToNarration").boolValue = true; iso.FindProperty("narrationLeadSeconds").floatValue = 1.2f; iso.FindProperty("narrationTailSeconds").floatValue = 1.6f; iso.FindProperty("skipKey").intValue = (int)UnityEngine.KeyCode.None;
iso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(intro);
var canvas = iso.FindProperty("overlayCanvas").objectReferenceValue as UnityEngine.Canvas; if (canvas != null) { canvas.GetComponent<HearthUiCanvasOrder>().Configure(HearthUiCanvasBand.IntroCinematic, true); UnityEditor.EditorUtility.SetDirty(canvas.GetComponent<HearthUiCanvasOrder>()); UnityEditor.EditorUtility.SetDirty(canvas); }
sb.AppendLine("narration " + intro.NarrationSeconds.ToString("F1") + " s; shots authored " + intro.TotalSeconds.ToString("F1") + " s; scale " + intro.ShotTimeScale.ToString("F2") + " -> plays " + (intro.TotalSeconds * intro.ShotTimeScale).ToString("F1") + " s; player=" + (iso.FindProperty("narrationPlayer").objectReferenceValue != null) + " fader=" + (iso.FindProperty("faderToHold").objectReferenceValue != null));
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); sb.AppendLine("saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
return sb.ToString();
