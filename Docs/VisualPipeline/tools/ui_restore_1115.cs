// 2026-11-15 (second pass): the user confirmed the original UI positions and sizes were right. Puts back the theme sizes, subtitle style and dialogue rectangles
// changed by ui_1115.cs. The three HUD prefabs were restored from the backup files before this runs; ui_font_1115.cs then re-applies the Oxanium font.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
UnityEditor.AssetDatabase.Refresh();
var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>("Assets/UI/HEARTH/V2/Profiles/Hearth_UiV2Theme.asset");
var tso = new UnityEditor.SerializedObject(theme);
tso.FindProperty("headingSize").floatValue = 36f; tso.FindProperty("sectionSize").floatValue = 28f; tso.FindProperty("speakerFontSize").floatValue = 34f;
tso.FindProperty("terminalDialogueSpeakerFontSize").floatValue = 34f; tso.FindProperty("companionIdentityValueFontSize").floatValue = 28f;
tso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(theme);
var style = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/Data/MinLoop/UI/Hearth_SubtitleStyle.asset");
var sso = new UnityEditor.SerializedObject(style); sso.FindProperty("standardDialogue.speakerFontSize").floatValue = 28f; sso.FindProperty("standardDialogue.speakerMinimumFontSize").floatValue = 28f; sso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(style);
int n = 0;
foreach (var sp in UnityEngine.Object.FindObjectsOfType<MinLoopSubtitlePlayer>(true)) { var so = new UnityEditor.SerializedObject(sp); if (so.FindProperty("formalBackdropRect") == null) continue;
    so.FindProperty("formalFrameRect").rectValue = new UnityEngine.Rect(480f, 670f, 960f, 256f); so.FindProperty("formalBackdropRect").rectValue = new UnityEngine.Rect(486f, 676f, 948f, 244f);
    so.FindProperty("formalLeftSpeakerRect").rectValue = new UnityEngine.Rect(480f, 622f, 340f, 48f); so.FindProperty("formalRightSpeakerRect").rectValue = new UnityEngine.Rect(1100f, 622f, 340f, 48f);
    so.FindProperty("formalBodyRect").rectValue = new UnityEngine.Rect(520f, 714f, 880f, 150f); so.FindProperty("formalAdvanceHintRect").rectValue = new UnityEngine.Rect(1176f, 884f, 224f, 24f);
    so.FindProperty("auxiliaryFrameRect").rectValue = new UnityEngine.Rect(1216f, 214f, 640f, 400f); so.FindProperty("auxiliaryBackdropRect").rectValue = new UnityEngine.Rect(1222f, 220f, 628f, 388f);
    so.FindProperty("auxiliarySpeakerRect").rectValue = new UnityEngine.Rect(1248f, 242f, 560f, 40f); so.FindProperty("auxiliaryBodyRect").rectValue = new UnityEngine.Rect(1248f, 300f, 560f, 236f); so.FindProperty("auxiliaryAdvanceHintRect").rectValue = new UnityEngine.Rect(1584f, 570f, 224f, 24f);
    so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(sp); UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(sp); n++; }
UnityEditor.AssetDatabase.SaveAssets(); var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
return "restored theme, style, rects on " + n + " players; saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
