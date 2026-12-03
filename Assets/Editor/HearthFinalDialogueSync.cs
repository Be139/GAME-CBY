#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;

public static class HearthFinalDialogueSync
{
    private const string FinalScriptFileName = "HEARTH_Full_Game_Script_No_Audio_Tags_Native_English.md";
    private const string SupplementalFolder = "Assets/Data/MinLoop/Dialogues/FinalScriptSupplemental";
    private const string SubtitleStylePath = "Assets/Data/MinLoop/UI/Hearth_SubtitleStyle.asset";
    private const string ThemeProfilePath = "Assets/UI/HEARTH/V2/Profiles/Hearth_UiV2Theme.asset";
    // Visible body lines of the standard dialogue box (MinLoopSubtitlePlayer); longer lines are paged.
    private const int RuntimePageLines = 3;
    private const string MarkerPrefix = "<!-- HEARTH:SEQUENCES ";
    private const string VoiceMarkerPrefix = "<!-- HEARTH:VOICE ";
    private const string TimeCardMarkerPrefix = "<!-- HEARTH:TIME_CARD ";

    private static readonly Regex SceneRegex = new Regex(
        @"^### Scene\s+([0-9]+\.[0-9]+)\b",
        RegexOptions.Compiled);

    private static readonly Regex DialogueRegex = new Regex(
        "^(?<prefix>\\*\\*(?<speaker>.+?):\\*\\*\\s*(?:\\([^)]*\\)\\s*)?)\"(?<text>.*)\"\\s*$",
        RegexOptions.Compiled);

    private static readonly Regex MarkerRegex = new Regex(
        @"^<!--\s*HEARTH:SEQUENCES\s+(.+?)\s*-->$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex VoiceMarkerRegex = new Regex(
        @"^<!--\s*HEARTH:VOICE\s+(.+?)\s*-->$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TimeCardMarkerRegex = new Regex(
        @"^<!--\s*HEARTH:TIME_CARD\s+([^|]+?)\s*\|\s*(.+?)\s*-->$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private sealed class DialogueLine
    {
        public string SceneId;
        public int SceneIndex;
        public string Speaker;
        public string Prefix;
        public string Text;
        public string LineId;
        public int SourceLine;
        public HearthSubtitleLinePresentationKind PresentationKind;
        public readonly List<string> SequenceIds = new List<string>();
    }

    private sealed class PreservedLineState
    {
        public AudioClip VoiceClip;
        public string VoiceKey;
        public HearthSubtitleLinePresentationKind PresentationKind;
        public HearthDialogueLineMode DialogueMode;
        public SpeakerSide SpeakerSide;
        public HearthDialogueLineAdvancePolicy AdvancePolicy;
        public float StartDelay;
        public float HoldSeconds;
        public HearthSubtitleDurationMode DurationMode;
        public float VoiceTailSeconds;
    }

    private sealed class ParsedScript
    {
        public readonly Dictionary<string, List<DialogueLine>> Scenes =
            new Dictionary<string, List<DialogueLine>>(StringComparer.OrdinalIgnoreCase);

        public bool HasStableMarkers;

        public IEnumerable<DialogueLine> AllLines
        {
            get { return Scenes.Values.SelectMany(lines => lines).OrderBy(line => line.SourceLine); }
        }
    }

    private sealed class DialogueMapping
    {
        public string AssetPath;
        public string SceneId;
        public int[] LegacyIndices;
        public string Purpose;

        public string SequenceId
        {
            get { return Path.GetFileNameWithoutExtension(AssetPath); }
        }

        public DialogueMapping(string assetPath, string sceneId, int[] legacyIndices, string purpose)
        {
            AssetPath = assetPath;
            SceneId = sceneId;
            LegacyIndices = legacyIndices;
            Purpose = purpose;
        }
    }

    private sealed class SubtitleLineMeasurer : IDisposable
    {
        private readonly GameObject root;
        private readonly TextMeshProUGUI text;
        private readonly float widthPixels;
        private readonly float heightPixels;

        public SubtitleLineMeasurer()
        {
            HearthSubtitleStyleProfile profile = AssetDatabase.LoadAssetAtPath<HearthSubtitleStyleProfile>(SubtitleStylePath);
            HearthSubtitleLayoutSettings layout = profile != null
                ? profile.GetLayout(HearthSubtitlePresentationMode.StandardDialogue)
                : new HearthSubtitleLayoutSettings();

            widthPixels = 1920f * Mathf.Clamp(layout.widthFraction, 0.35f, 0.95f);
            heightPixels = 1080f * Mathf.Clamp(layout.bodyHeightFraction, 0.06f, 0.4f);

            root = new GameObject("Hearth Subtitle Measurement", typeof(RectTransform), typeof(Canvas), typeof(TextMeshProUGUI));
            root.hideFlags = HideFlags.HideAndDontSave;
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(widthPixels, heightPixels);

            text = root.GetComponent<TextMeshProUGUI>();
            // Measure with the font the game draws dialogue bodies in (theme Dialogue Font), not TMP's default.
            HearthUiThemeProfile theme = AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>(ThemeProfilePath);
            if (theme == null)
            {
                string[] themeGuids = AssetDatabase.FindAssets("t:HearthUiThemeProfile");
                theme = themeGuids.Length > 0
                    ? AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>(AssetDatabase.GUIDToAssetPath(themeGuids[0]))
                    : null;
            }

            if (theme != null && theme.DialogueFontAsset != null)
            {
                text.font = theme.DialogueFontAsset;
            }

            text.fontSize = Mathf.Max(1f, layout.bodyFontSize);
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = Mathf.Min(layout.bodyMinimumFontSize, text.fontSize);
            text.enableAutoSizing = true;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.Center;
            text.lineSpacing = layout.lineSpacing;
            text.maxVisibleLines = 0;
        }

        public bool FitsTwoLines(string value)
        {
            text.text = value ?? string.Empty;
            text.ForceMeshUpdate(true, true);
            return text.textInfo.lineCount <= 2 && text.preferredHeight <= heightPixels + 0.5f;
        }

        public int GetLineCount(string value)
        {
            text.text = value ?? string.Empty;
            text.ForceMeshUpdate(true, true);
            return Mathf.Max(1, text.textInfo.lineCount);
        }

        public void Dispose()
        {
            if (root != null)
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }

    [MenuItem("Tools/Hearth/Dialogue/Normalize Final Script To Two-Line Segments")]
    public static void NormalizeFinalScriptToTwoLineSegmentsMenu()
    {
        if (NormalizeAndTagFinalScript())
        {
            SyncAllFromFinalScript(true);
        }
    }

    [MenuItem("Tools/Hearth/Dialogue/Sync All Dialogue From Final Script")]
    public static void SyncAllFromFinalScriptMenu()
    {
        SyncAllFromFinalScript(true);
    }

    [MenuItem("Tools/Hearth/Dialogue/Validate Final Script Coverage")]
    public static void ValidateFinalScriptCoverageMenu()
    {
        ParsedScript script;
        string error;
        if (!TryParseFinalScript(out script, out error))
        {
            Debug.LogError("[HearthFinalDialogueSync] " + error);
            return;
        }

        List<string> issues = ValidateMappings(script, BuildMappings());
        if (issues.Count == 0)
        {
            Debug.Log(
                "[HearthFinalDialogueSync] Coverage valid: all " + script.AllLines.Count() +
                " final-script dialogue segments use stable sequence markers and are represented by dialogue assets.");
            return;
        }

        Debug.LogError("[HearthFinalDialogueSync] Coverage validation failed:\n- " + string.Join("\n- ", issues));
    }

    [MenuItem("Tools/Hearth/Dialogue/Validate V2 Playback Policy")]
    public static void ValidateV2PlaybackPolicyMenu()
    {
        List<string> issues = new List<string>();
        HashSet<string> foundAutomaticLineIds =
            new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> foundEpilogueSequenceIds =
            new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> foundDedicatedMessageLineIds =
            new HashSet<string>(StringComparer.Ordinal);

        foreach (DialogueMapping mapping in BuildMappings())
        {
            HearthDialogueSequence sequence =
                AssetDatabase.LoadAssetAtPath<HearthDialogueSequence>(mapping.AssetPath);
            if (sequence == null)
            {
                issues.Add("Missing dialogue asset: " + mapping.AssetPath);
                continue;
            }

            bool epilogue =
                HearthDialoguePlaybackPolicy.IsAutomaticEpilogueSequence(sequence.SequenceId);
            if (epilogue)
            {
                foundEpilogueSequenceIds.Add(sequence.SequenceId);
            }

            for (int lineIndex = 0; lineIndex < sequence.Lines.Count; lineIndex++)
            {
                MinLoopSubtitleLine line = sequence.Lines[lineIndex];
                if (line == null)
                {
                    continue;
                }

                bool automatic = HearthDialoguePlaybackPolicy.IsAutomatic(
                    sequence.SequenceId,
                    line.lineId);
                if (HearthDialoguePlaybackPolicy.IsNaturalAutomaticLine(line.lineId))
                {
                    foundAutomaticLineIds.Add(line.lineId);
                }

                if (HearthDialoguePlaybackPolicy.IsDedicatedMessageLine(line.lineId))
                {
                    foundDedicatedMessageLineIds.Add(line.lineId);
                    if (line.dialogueMode != HearthDialogueLineMode.DedicatedMessage ||
                        line.advancePolicy != HearthDialogueLineAdvancePolicy.ManualSpace)
                    {
                        issues.Add(
                            mapping.AssetPath + " line " + lineIndex + " (" + line.lineId +
                            ") must be DedicatedMessage + ManualSpace.");
                    }
                }

                if (line.presentationKind ==
                    HearthSubtitleLinePresentationKind.TimeCard)
                {
                    if (line.voiceClip != null)
                    {
                        issues.Add(
                            mapping.AssetPath + " line " + lineIndex + " (" +
                            line.lineId + ") TimeCard must not bind a voice clip.");
                    }
                    if (line.advancePolicy !=
                        HearthDialogueLineAdvancePolicy.AudioComplete)
                    {
                        issues.Add(
                            mapping.AssetPath + " line " + lineIndex + " (" +
                            line.lineId + ") TimeCard must advance automatically.");
                    }
                    continue;
                }

                if (automatic)
                {
                    if (line.presentationKind != HearthSubtitleLinePresentationKind.NaturalCaption ||
                        line.advancePolicy != HearthDialogueLineAdvancePolicy.AudioComplete)
                    {
                        issues.Add(
                            mapping.AssetPath + " line " + lineIndex + " (" + line.lineId +
                            ") must be NaturalCaption + AudioComplete.");
                    }
                    continue;
                }

                if (line.presentationKind == HearthSubtitleLinePresentationKind.NaturalCaption)
                {
                    issues.Add(
                        mapping.AssetPath + " line " + lineIndex + " (" + line.lineId +
                        ") is an unregistered automatic caption.");
                }

                if (line.presentationKind != HearthSubtitleLinePresentationKind.TimeCard)
                {
                    AdvancePolicy effectiveAdvance =
                        line.advancePolicy == HearthDialogueLineAdvancePolicy.AudioComplete
                            ? AdvancePolicy.AudioComplete
                            : (line.advancePolicy == HearthDialogueLineAdvancePolicy.ManualSpace
                                ? AdvancePolicy.ManualSpace
                                : sequence.AdvancePolicy);
                    if (effectiveAdvance != AdvancePolicy.ManualSpace)
                    {
                        issues.Add(
                            mapping.AssetPath + " line " + lineIndex + " (" + line.lineId +
                            ") does not resolve to ManualSpace.");
                    }
                }
            }
        }

        foreach (string lineId in HearthDialoguePlaybackPolicy.NaturalAutomaticLines)
        {
            if (!foundAutomaticLineIds.Contains(lineId))
            {
                issues.Add("Automatic-caption line ID is missing from dialogue assets: " + lineId);
            }
        }

        foreach (string sequenceId in HearthDialoguePlaybackPolicy.AutomaticEpilogueSequences)
        {
            if (!foundEpilogueSequenceIds.Contains(sequenceId))
            {
                issues.Add("Automatic epilogue sequence is missing: " + sequenceId);
            }
        }

        foreach (string lineId in HearthDialoguePlaybackPolicy.DedicatedMessageLines)
        {
            if (!foundDedicatedMessageLineIds.Contains(lineId))
            {
                issues.Add("Dedicated-message line ID is missing from dialogue assets: " + lineId);
            }
        }

        if (issues.Count == 0)
        {
            Debug.Log(
                "[HearthFinalDialogueSync] V2 playback policy valid: " +
                HearthDialoguePlaybackPolicy.Version + ".");
        }
        else
        {
            Debug.LogError(
                "[HearthFinalDialogueSync] V2 playback policy validation failed:\n- " +
                string.Join("\n- ", issues));
        }
    }

    [MenuItem("Tools/Hearth/Dialogue/Validate Two-Line Subtitle Layout")]
    public static void ValidateTwoLineSubtitleLayoutMenu()
    {
        ParsedScript script;
        string error;
        if (!TryParseFinalScript(out script, out error))
        {
            Debug.LogError("[HearthFinalDialogueSync] " + error);
            return;
        }

        // Two lines stay the authoring target. The game shows a longer line as pages of up to
        // RuntimePageLines lines, breaking after sentences (MinLoopSubtitlePlayer.BuildPages), so a line
        // over two lines is reported for information only. It fails only when one sentence alone is longer
        // than a page, because the game would then have to break that sentence between words.
        List<string> issues = new List<string>();
        List<string> paged = new List<string>();
        using (SubtitleLineMeasurer measurer = new SubtitleLineMeasurer())
        {
            foreach (DialogueLine line in script.AllLines)
            {
                CheckSubtitleFit(
                    measurer,
                    line.Text,
                    "Final script source line " + line.SourceLine + " (" + line.Speaker + ")",
                    issues,
                    paged);
            }

            string[] assetGuids = AssetDatabase.FindAssets("t:HearthDialogueSequence");
            for (int i = 0; i < assetGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(assetGuids[i]);
                HearthDialogueSequence sequence = AssetDatabase.LoadAssetAtPath<HearthDialogueSequence>(path);
                if (sequence == null || sequence.Lines == null)
                {
                    continue;
                }

                for (int lineIndex = 0; lineIndex < sequence.Lines.Count; lineIndex++)
                {
                    MinLoopSubtitleLine line = sequence.Lines[lineIndex];
                    if (line != null)
                    {
                        CheckSubtitleFit(measurer, line.text, path + " line " + lineIndex, issues, paged);
                    }
                }
            }
        }

        if (paged.Count > 0)
        {
            Debug.Log(
                "[HearthFinalDialogueSync] " + paged.Count + " subtitle line(s) run past two lines and are shown " +
                "whole or as pages broken after sentences (no action needed):\n- " + string.Join("\n- ", paged));
        }

        if (issues.Count == 0)
        {
            Debug.Log(
                "[HearthFinalDialogueSync] Subtitle layout validation passed: every sentence of the final script and " +
                "every HearthDialogueSequence asset fits one " + RuntimePageLines + "-line dialogue page.");
        }
        else
        {
            Debug.LogError("[HearthFinalDialogueSync] Subtitle layout validation failed:\n- " + string.Join("\n- ", issues));
        }
    }

    private static void CheckSubtitleFit(
        SubtitleLineMeasurer measurer,
        string text,
        string label,
        List<string> issues,
        List<string> paged)
    {
        if (string.IsNullOrWhiteSpace(text) || measurer.FitsTwoLines(text))
        {
            return;
        }

        foreach (string sentence in MinLoopSubtitlePlayer.SplitSentences(text))
        {
            int sentenceLines = measurer.GetLineCount(sentence);
            if (sentenceLines > RuntimePageLines)
            {
                issues.Add(
                    label + " has a sentence of " + sentenceLines + " lines, longer than a " + RuntimePageLines +
                    "-line page, so the game would break it between words: " + sentence);
            }
        }

        int pageCount = MinLoopSubtitlePlayer.BuildPages(text, RuntimePageLines, measurer.GetLineCount).Count;
        paged.Add(label + ": " + measurer.GetLineCount(text) + " lines, " + pageCount + (pageCount == 1 ? " page" : " pages"));
    }

    public static bool SyncAllFromFinalScript(bool logSummary)
    {
        ParsedScript script;
        string error;
        if (!TryParseFinalScript(out script, out error))
        {
            Debug.LogError("[HearthFinalDialogueSync] " + error);
            return false;
        }

        List<DialogueMapping> mappings = BuildMappings();
        List<string> issues = ValidateMappings(script, mappings);
        if (issues.Count > 0)
        {
            Debug.LogError(
                "[HearthFinalDialogueSync] Sync stopped because the final script mapping is invalid:\n- " +
                string.Join("\n- ", issues));
            return false;
        }

        EnsureFolder(SupplementalFolder);
        int sequenceCount = 0;
        int lineCount = 0;
        foreach (DialogueMapping mapping in mappings)
        {
            List<DialogueLine> selected = SelectLines(script, mapping);
            if (!WriteSequence(mapping, selected))
            {
                return false;
            }

            sequenceCount++;
            lineCount += selected.Count;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (logSummary)
        {
            Debug.Log(
                "[HearthFinalDialogueSync] Synced " + sequenceCount + " dialogue assets (" + lineCount +
                " mapped entries) from " + FinalScriptFileName + ". Existing voice clips and authored playback " +
                "metadata were preserved by stable line ID (speaker/text fallback is used only for legacy lines). " +
                "Applied playback policy " + HearthDialoguePlaybackPolicy.Version + ".");
        }

        return true;
    }

    private static bool NormalizeAndTagFinalScript()
    {
        ParsedScript script;
        string error;
        if (!TryParseFinalScript(out script, out error))
        {
            Debug.LogError("[HearthFinalDialogueSync] " + error);
            return false;
        }

        List<DialogueMapping> mappings = BuildMappings();
        Dictionary<int, DialogueLine> dialogueBySourceLine = script.AllLines.ToDictionary(line => line.SourceLine);
        Dictionary<int, List<string>> markerIdsBySourceLine = new Dictionary<int, List<string>>();
        foreach (DialogueLine line in script.AllLines)
        {
            List<string> ids = line.SequenceIds.Count > 0
                ? line.SequenceIds.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                : FindLegacySequenceIds(line, mappings);
            if (ids.Count == 0)
            {
                Debug.LogError(
                    "[HearthFinalDialogueSync] Cannot tag source line " + line.SourceLine +
                    " because it is not represented by a dialogue mapping.");
                return false;
            }

            markerIdsBySourceLine[line.SourceLine] = ids;
        }

        string sourcePath = GetFinalScriptPath();
        string[] sourceLines = File.ReadAllLines(sourcePath, new UTF8Encoding(false));
        List<string> output = new List<string>(sourceLines.Length + 128);
        int splitCount = 0;
        using (SubtitleLineMeasurer measurer = new SubtitleLineMeasurer())
        {
            for (int i = 0; i < sourceLines.Length; i++)
            {
                string trimmed = sourceLines[i].Trim();
                if (TimeCardMarkerRegex.IsMatch(trimmed))
                {
                    DialogueLine timeCard = dialogueBySourceLine[i + 1];
                    output.Add(MarkerPrefix + string.Join(",", markerIdsBySourceLine[timeCard.SourceLine]) + " -->");
                    output.Add(sourceLines[i]);
                    continue;
                }

                if (MarkerRegex.IsMatch(trimmed) ||
                    VoiceMarkerRegex.IsMatch(trimmed))
                {
                    continue;
                }

                DialogueLine dialogue;
                if (!dialogueBySourceLine.TryGetValue(i + 1, out dialogue))
                {
                    output.Add(sourceLines[i]);
                    continue;
                }

                List<string> segments = !string.IsNullOrWhiteSpace(dialogue.LineId)
                    ? new List<string> { dialogue.Text }
                    : SplitNaturallyForTwoLines(dialogue.Text, measurer);
                splitCount += Mathf.Max(0, segments.Count - 1);
                List<string> sequenceIds = markerIdsBySourceLine[dialogue.SourceLine];
                for (int segmentIndex = 0; segmentIndex < segments.Count; segmentIndex++)
                {
                    output.Add(MarkerPrefix + string.Join(",", sequenceIds) + " -->");
                    if (!string.IsNullOrWhiteSpace(dialogue.LineId))
                    {
                        output.Add(VoiceMarkerPrefix + dialogue.LineId + " -->");
                    }
                    output.Add(dialogue.Prefix + "\"" + segments[segmentIndex] + "\"");
                    if (segmentIndex < segments.Count - 1)
                    {
                        output.Add(string.Empty);
                    }
                }
            }
        }

        string normalized = string.Join("\n", output).TrimEnd() + "\n";
        File.WriteAllText(sourcePath, normalized, new UTF8Encoding(false));
        AssetDatabase.Refresh();
        Debug.Log(
            "[HearthFinalDialogueSync] Added stable sequence markers and split " + splitCount +
            " long subtitle segments in " + FinalScriptFileName + ". Dialogue wording and order were preserved.");
        return true;
    }

    private static List<string> SplitNaturallyForTwoLines(string text, SubtitleLineMeasurer measurer)
    {
        string normalized = Regex.Replace(text ?? string.Empty, @"\s+", " ").Trim();
        if (normalized.Length == 0 || measurer.FitsTwoLines(normalized))
        {
            return new List<string> { normalized };
        }

        List<string> units = Regex.Split(normalized, @"(?<=[.!?;:])\s+")
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .ToList();

        if (units.Count <= 1)
        {
            units = Regex.Split(normalized, @"(?<=,)\s+")
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .ToList();
        }

        List<string> expandedUnits = new List<string>();
        foreach (string unit in units)
        {
            if (measurer.FitsTwoLines(unit))
            {
                expandedUnits.Add(unit);
            }
            else
            {
                expandedUnits.AddRange(SplitByWords(unit, measurer));
            }
        }

        List<string> result = new List<string>();
        string current = string.Empty;
        foreach (string unit in expandedUnits)
        {
            string candidate = string.IsNullOrEmpty(current) ? unit : current + " " + unit;
            if (string.IsNullOrEmpty(current) || measurer.FitsTwoLines(candidate))
            {
                current = candidate;
            }
            else
            {
                result.Add(current);
                current = unit;
            }
        }

        if (!string.IsNullOrWhiteSpace(current))
        {
            result.Add(current);
        }

        return result.Count > 0 ? result : new List<string> { normalized };
    }

    private static IEnumerable<string> SplitByWords(string text, SubtitleLineMeasurer measurer)
    {
        string[] words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        List<string> result = new List<string>();
        string current = string.Empty;
        for (int i = 0; i < words.Length; i++)
        {
            string candidate = string.IsNullOrEmpty(current) ? words[i] : current + " " + words[i];
            if (string.IsNullOrEmpty(current) || measurer.FitsTwoLines(candidate))
            {
                current = candidate;
            }
            else
            {
                result.Add(current);
                current = words[i];
            }
        }

        if (!string.IsNullOrWhiteSpace(current))
        {
            result.Add(current);
        }

        return result;
    }

    private static bool TryParseFinalScript(out ParsedScript script, out string error)
    {
        script = new ParsedScript();
        error = null;

        string sourcePath = GetFinalScriptPath();
        if (!File.Exists(sourcePath))
        {
            error = "Final dialogue source is missing: " + sourcePath;
            return false;
        }

        string currentScene = null;
        List<string> pendingMarkers = new List<string>();
        string pendingVoiceLineId = null;
        string[] sourceLines = File.ReadAllLines(sourcePath, new UTF8Encoding(false));
        for (int i = 0; i < sourceLines.Length; i++)
        {
            string raw = sourceLines[i].Trim();
            Match markerMatch = MarkerRegex.Match(raw);
            if (markerMatch.Success)
            {
                pendingMarkers = markerMatch.Groups[1].Value
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(value => value.Trim())
                    .Where(value => value.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                script.HasStableMarkers = true;
                continue;
            }

            Match voiceMarkerMatch = VoiceMarkerRegex.Match(raw);
            if (voiceMarkerMatch.Success)
            {
                pendingVoiceLineId = voiceMarkerMatch.Groups[1].Value.Trim();
                continue;
            }

            Match timeCardMarkerMatch = TimeCardMarkerRegex.Match(raw);
            if (timeCardMarkerMatch.Success)
            {
                if (string.IsNullOrEmpty(currentScene))
                {
                    error = "Found HEARTH:TIME_CARD before the first Scene heading at source line " +
                        (i + 1) + ".";
                    return false;
                }

                DialogueLine timeCard = new DialogueLine
                {
                    SceneId = currentScene,
                    SceneIndex = script.Scenes[currentScene].Count,
                    Speaker = string.Empty,
                    Prefix = string.Empty,
                    Text = timeCardMarkerMatch.Groups[2].Value.Trim(),
                    LineId = timeCardMarkerMatch.Groups[1].Value.Trim(),
                    SourceLine = i + 1,
                    PresentationKind = HearthSubtitleLinePresentationKind.TimeCard
                };
                timeCard.SequenceIds.AddRange(pendingMarkers);
                script.Scenes[currentScene].Add(timeCard);
                pendingMarkers.Clear();
                pendingVoiceLineId = null;
                script.HasStableMarkers = true;
                continue;
            }

            Match sceneMatch = SceneRegex.Match(raw);
            if (sceneMatch.Success)
            {
                currentScene = sceneMatch.Groups[1].Value;
                if (!script.Scenes.ContainsKey(currentScene))
                {
                    script.Scenes.Add(currentScene, new List<DialogueLine>());
                }

                pendingMarkers.Clear();
                pendingVoiceLineId = null;
                continue;
            }

            Match dialogueMatch = DialogueRegex.Match(raw);
            if (!dialogueMatch.Success)
            {
                if (raw.Length > 0 && !raw.StartsWith("<!--", StringComparison.Ordinal))
                {
                    pendingMarkers.Clear();
                    pendingVoiceLineId = null;
                }
                continue;
            }

            if (string.IsNullOrEmpty(currentScene))
            {
                error = "Found dialogue before the first Scene heading at source line " + (i + 1) + ".";
                return false;
            }

            DialogueLine line = new DialogueLine
            {
                SceneId = currentScene,
                SceneIndex = script.Scenes[currentScene].Count,
                Speaker = dialogueMatch.Groups["speaker"].Value.Trim(),
                Prefix = dialogueMatch.Groups["prefix"].Value,
                Text = dialogueMatch.Groups["text"].Value.Trim(),
                LineId = pendingVoiceLineId,
                SourceLine = i + 1,
                PresentationKind = string.Equals(
                    dialogueMatch.Groups["speaker"].Value.Trim(),
                    "TIME CARD",
                    StringComparison.OrdinalIgnoreCase)
                    ? HearthSubtitleLinePresentationKind.TimeCard
                    : HearthSubtitleLinePresentationKind.Dialogue
            };
            line.SequenceIds.AddRange(pendingMarkers);
            script.Scenes[currentScene].Add(line);
            pendingMarkers.Clear();
            pendingVoiceLineId = null;
        }

        if (script.Scenes.Count == 0 || !script.AllLines.Any())
        {
            error = "No dialogue could be parsed from " + FinalScriptFileName + ".";
            return false;
        }

        return true;
    }

    private static List<DialogueLine> SelectLines(ParsedScript script, DialogueMapping mapping)
    {
        if (script.HasStableMarkers)
        {
            return script.AllLines
                .Where(line => line.SequenceIds.Any(id => string.Equals(id, mapping.SequenceId, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        List<DialogueLine> sceneLines = script.Scenes[mapping.SceneId];
        return mapping.LegacyIndices.Select(index => sceneLines[index]).ToList();
    }

    private static bool WriteSequence(DialogueMapping mapping, List<DialogueLine> lines)
    {
        EnsureFolder(Path.GetDirectoryName(mapping.AssetPath).Replace('\\', '/'));
        HearthDialogueSequence asset = AssetDatabase.LoadAssetAtPath<HearthDialogueSequence>(mapping.AssetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<HearthDialogueSequence>();
            AssetDatabase.CreateAsset(asset, mapping.AssetPath);
        }

        SerializedObject serialized = new SerializedObject(asset);
        SerializedProperty oldLines = serialized.FindProperty("lines");
        Dictionary<string, PreservedLineState> preservedByLineId =
            new Dictionary<string, PreservedLineState>(StringComparer.Ordinal);
        Dictionary<string, AudioClip> preservedClips = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        for (int i = 0; i < oldLines.arraySize; i++)
        {
            SerializedProperty oldLine = oldLines.GetArrayElementAtIndex(i);
            SerializedProperty oldLineIdProperty = oldLine.FindPropertyRelative("lineId");
            string oldLineId = oldLineIdProperty != null ? oldLineIdProperty.stringValue : string.Empty;
            string speaker = oldLine.FindPropertyRelative("speaker").stringValue;
            string text = oldLine.FindPropertyRelative("text").stringValue;
            AudioClip clip = oldLine.FindPropertyRelative("voiceClip").objectReferenceValue as AudioClip;
            if (!string.IsNullOrWhiteSpace(oldLineId))
            {
                preservedByLineId[oldLineId] = new PreservedLineState
                {
                    VoiceClip = clip,
                    VoiceKey = BuildVoiceKey(speaker, text),
                    PresentationKind =
                        (HearthSubtitleLinePresentationKind)oldLine.FindPropertyRelative("presentationKind").enumValueIndex,
                    DialogueMode =
                        (HearthDialogueLineMode)oldLine.FindPropertyRelative("dialogueMode").enumValueIndex,
                    SpeakerSide =
                        (SpeakerSide)oldLine.FindPropertyRelative("speakerSide").enumValueIndex,
                    AdvancePolicy =
                        (HearthDialogueLineAdvancePolicy)oldLine.FindPropertyRelative("advancePolicy").enumValueIndex,
                    StartDelay = oldLine.FindPropertyRelative("startDelay").floatValue,
                    HoldSeconds = oldLine.FindPropertyRelative("holdSeconds").floatValue,
                    DurationMode =
                        (HearthSubtitleDurationMode)oldLine.FindPropertyRelative("durationMode").enumValueIndex,
                    VoiceTailSeconds = oldLine.FindPropertyRelative("voiceTailSeconds").floatValue
                };
            }

            if (clip != null)
            {
                preservedClips[BuildVoiceKey(speaker, text)] = clip;
            }
        }

        serialized.FindProperty("sequenceId").stringValue = mapping.SequenceId;
        serialized.FindProperty("notes").stringValue =
            mapping.Purpose + " Source: " + FinalScriptFileName + ", stable marker " + mapping.SequenceId +
            ". Text is synchronized by Tools/Hearth/Dialogue/Sync All Dialogue From Final Script. Playback policy " +
            HearthDialoguePlaybackPolicy.Version + ".";
        serialized.FindProperty("advancePolicy").enumValueIndex =
            (int)AdvancePolicy.ManualSpace;

        SerializedProperty targetLines = serialized.FindProperty("lines");
        targetLines.arraySize = lines.Count;
        for (int i = 0; i < lines.Count; i++)
        {
            DialogueLine source = lines[i];
            SerializedProperty target = targetLines.GetArrayElementAtIndex(i);
            SerializedProperty lineIdProperty = target.FindPropertyRelative("lineId");
            if (lineIdProperty != null)
            {
                lineIdProperty.stringValue = source.LineId ?? string.Empty;
            }

            PreservedLineState preservedState = null;
            bool hasPreservedState =
                !string.IsNullOrWhiteSpace(source.LineId) &&
                preservedByLineId.TryGetValue(source.LineId, out preservedState);
            HearthSubtitleLinePresentationKind resolvedPresentation =
                source.PresentationKind == HearthSubtitleLinePresentationKind.TimeCard
                    ? HearthSubtitleLinePresentationKind.TimeCard
                    : (hasPreservedState
                        ? preservedState.PresentationKind
                        : HearthSubtitleLinePresentationKind.Dialogue);
            HearthDialogueLineAdvancePolicy resolvedAdvancePolicy =
                source.PresentationKind == HearthSubtitleLinePresentationKind.TimeCard
                    ? HearthDialogueLineAdvancePolicy.AudioComplete
                    : hasPreservedState
                    ? preservedState.AdvancePolicy
                    : HearthDialogueLineAdvancePolicy.ManualSpace;
            HearthDialogueLineMode resolvedDialogueMode = hasPreservedState
                ? preservedState.DialogueMode
                : HearthDialogueLineMode.SequenceDefault;
            HearthDialoguePlaybackPolicy.Apply(
                mapping.SequenceId,
                source.LineId,
                ref resolvedPresentation,
                ref resolvedAdvancePolicy,
                ref resolvedDialogueMode);

            target.FindPropertyRelative("startDelay").floatValue = hasPreservedState
                ? preservedState.StartDelay
                : (i == 0 ? 0.15f : 0.18f);
            target.FindPropertyRelative("speaker").stringValue = source.PresentationKind == HearthSubtitleLinePresentationKind.TimeCard
                ? string.Empty
                : source.Speaker;
            target.FindPropertyRelative("text").stringValue = source.Text;
            SerializedProperty presentationKind = target.FindPropertyRelative("presentationKind");
            if (presentationKind != null)
            {
                presentationKind.enumValueIndex = (int)resolvedPresentation;
            }
            target.FindPropertyRelative("dialogueMode").enumValueIndex =
                (int)resolvedDialogueMode;
            target.FindPropertyRelative("speakerSide").enumValueIndex = hasPreservedState
                ? (int)preservedState.SpeakerSide
                : (int)SpeakerSide.Auto;
            target.FindPropertyRelative("advancePolicy").enumValueIndex =
                (int)resolvedAdvancePolicy;
            target.FindPropertyRelative("holdSeconds").floatValue =
                source.PresentationKind == HearthSubtitleLinePresentationKind.TimeCard
                    ? 1.5f
                    : (hasPreservedState
                        ? preservedState.HoldSeconds
                        : EstimateHoldSeconds(source.Text));
            AudioClip preserved;
            if (hasPreservedState && string.Equals(
                preservedState.VoiceKey,
                BuildVoiceKey(source.Speaker, source.Text),
                StringComparison.Ordinal))
            {
                preserved = preservedState.VoiceClip;
            }
            else
            {
                preservedClips.TryGetValue(BuildVoiceKey(
                    source.PresentationKind == HearthSubtitleLinePresentationKind.TimeCard ? string.Empty : source.Speaker,
                    source.Text), out preserved);
            }
            target.FindPropertyRelative("voiceClip").objectReferenceValue =
                source.PresentationKind == HearthSubtitleLinePresentationKind.TimeCard
                    ? null
                    : preserved;
            target.FindPropertyRelative("durationMode").enumValueIndex =
                source.PresentationKind == HearthSubtitleLinePresentationKind.TimeCard
                    ? (int)HearthSubtitleDurationMode.ManualHold
                    : (hasPreservedState
                        ? (int)preservedState.DurationMode
                        : (int)HearthSubtitleDurationMode.VoiceClipWhenAssigned);
            target.FindPropertyRelative("voiceTailSeconds").floatValue =
                source.PresentationKind == HearthSubtitleLinePresentationKind.TimeCard
                    ? 0f
                    : (hasPreservedState ? preservedState.VoiceTailSeconds : 0.12f);
        }

        serialized.FindProperty("postSequenceDelay").floatValue = 0.18f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
        return true;
    }

    private static string BuildVoiceKey(string speaker, string text)
    {
        return (speaker ?? string.Empty).Trim() + "\n" + (text ?? string.Empty).Trim();
    }

    private static float EstimateHoldSeconds(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 2.4f;
        }

        int words = text.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
        return Mathf.Clamp(1.15f + words / 2.65f, 2.2f, 12f);
    }

    private static List<string> ValidateMappings(ParsedScript script, List<DialogueMapping> mappings)
    {
        return script.HasStableMarkers
            ? ValidateStableMappings(script, mappings)
            : ValidateLegacyMappings(script, mappings);
    }

    private static List<string> ValidateStableMappings(ParsedScript script, List<DialogueMapping> mappings)
    {
        List<string> issues = new List<string>();
        HashSet<string> knownIds = new HashSet<string>(mappings.Select(mapping => mapping.SequenceId), StringComparer.OrdinalIgnoreCase);
        HashSet<string> usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> usedLineIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (DialogueLine line in script.AllLines)
        {
            if (string.IsNullOrWhiteSpace(line.LineId))
            {
                issues.Add(
                    "Scene " + line.SceneId + " source line " + line.SourceLine +
                    " has no stable HEARTH:VOICE / HEARTH:TIME_CARD line ID.");
            }
            else if (!usedLineIds.Add(line.LineId))
            {
                issues.Add(
                    "Duplicate stable dialogue/time-card line ID at source line " + line.SourceLine +
                    ": " + line.LineId + ".");
            }

            if (line.SequenceIds.Count == 0)
            {
                issues.Add(
                    "Scene " + line.SceneId + " source line " + line.SourceLine + " (" + line.Speaker +
                    ") has no HEARTH:SEQUENCES marker.");
                continue;
            }

            foreach (string id in line.SequenceIds)
            {
                usedIds.Add(id);
                if (!knownIds.Contains(id))
                {
                    issues.Add("Source line " + line.SourceLine + " references unknown sequence marker " + id + ".");
                }
            }
        }

        foreach (DialogueMapping mapping in mappings)
        {
            if (!usedIds.Contains(mapping.SequenceId))
            {
                issues.Add(mapping.AssetPath + " has no marked dialogue in the final script.");
            }
        }

        return issues;
    }

    private static List<string> ValidateLegacyMappings(ParsedScript script, List<DialogueMapping> mappings)
    {
        List<string> issues = new List<string>();
        Dictionary<string, HashSet<int>> covered = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);

        foreach (DialogueMapping mapping in mappings)
        {
            List<DialogueLine> sceneLines;
            if (!script.Scenes.TryGetValue(mapping.SceneId, out sceneLines))
            {
                issues.Add(mapping.AssetPath + " references missing Scene " + mapping.SceneId + ".");
                continue;
            }

            if (!covered.ContainsKey(mapping.SceneId))
            {
                covered.Add(mapping.SceneId, new HashSet<int>());
            }

            foreach (int index in mapping.LegacyIndices)
            {
                if (index < 0 || index >= sceneLines.Count)
                {
                    issues.Add(
                        mapping.AssetPath + " references Scene " + mapping.SceneId + " dialogue index " + index +
                        ", but that scene has " + sceneLines.Count + " dialogue lines.");
                    continue;
                }

                covered[mapping.SceneId].Add(index);
            }
        }

        foreach (KeyValuePair<string, List<DialogueLine>> scene in script.Scenes)
        {
            HashSet<int> sceneCoverage;
            covered.TryGetValue(scene.Key, out sceneCoverage);
            for (int i = 0; i < scene.Value.Count; i++)
            {
                if (sceneCoverage == null || !sceneCoverage.Contains(i))
                {
                    DialogueLine line = scene.Value[i];
                    issues.Add(
                        "Scene " + scene.Key + " dialogue index " + i + " (source line " + line.SourceLine +
                        ", " + line.Speaker + ") is not represented by any dialogue asset.");
                }
            }
        }

        return issues;
    }

    private static List<string> FindLegacySequenceIds(DialogueLine line, List<DialogueMapping> mappings)
    {
        return mappings
            .Where(mapping =>
                string.Equals(mapping.SceneId, line.SceneId, StringComparison.OrdinalIgnoreCase) &&
                mapping.LegacyIndices.Contains(line.SceneIndex))
            .Select(mapping => mapping.SequenceId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<DialogueMapping> BuildMappings()
    {
        const string root = "Assets/Data/MinLoop/Dialogues/";
        const string finale = root + "17F04/";
        const string lobby = root + "Lobby/";
        const string extra = SupplementalFolder + "/";

        return new List<DialogueMapping>
        {
            M(lobby + "Lobby_OpeningBriefing.asset", "1.1", R(0, 6), "Lobby opening briefing; movement and view are locked."),
            M(lobby + "Lobby_LilyVoiceMessage.asset", "1.1", I(7), "Lily's recorded lobby voice message."),
            M(lobby + "Lobby_OpeningCloseout.asset", "1.1", R(8, 10), "Mia and the Field Unit close the lobby introduction."),
            M(lobby + "Lobby_Group01_Girl.asset", "1.1", R(11, 13), "Optional lobby girl and public-unit conversation."),
            M(lobby + "Lobby_Group01_MiaExit.asset", "1.1", I(14), "Mia's commentary after leaving the lobby girl conversation zone."),
            M(lobby + "Lobby_Group02_YoungMan.asset", "1.1", R(15, 20), "Optional young-man and work-unit conversation."),
            M(lobby + "Lobby_Group02_MiaExit.asset", "1.1", I(21), "Mia's commentary after leaving the young-man conversation zone."),
            M(lobby + "Lobby_Group03_Grandmother.asset", "1.1", R(22, 28), "Optional Mrs. Ellis and care-unit conversation."),
            M(lobby + "Lobby_Group03_MiaExit.asset", "1.1", I(29), "Mia's commentary after leaving the grandmother conversation zone."),
            M(lobby + "Lobby_AssignmentLoaded.asset", "1.1", R(30, 33), "Plays after the assignment is loaded and unlocks the elevator."),
            M(lobby + "Lobby_ElevatorRide.asset", "1.2", R(0, 14), "Elevator briefing before arrival on floor 17."),

            M(extra + "17F01_CorridorArrival.asset", "1.2", I(15), "Floor-17 arrival direction toward the first household."),
            M(extra + "17F01_TerminalIntro.asset", "1.3", R(0, 2), "17F01 corridor-terminal household introduction."),
            M(root + "17F01_BedroomPrelude.asset", "1.4", R(0, 3), "17F01 bedroom playback before the soothe interaction."),
            M(root + "17F01_BedsideSoothing.asset", "1.4", R(4, 11), "17F01 soothe interaction and event archive."),
            M(root + "17F01_LivingRoomObservation.asset", "1.5", R(0, 13), "17F01 morning parent observation."),
            M(extra + "17F01_TerminalSignoffIntro.asset", "1.6", I(0), "17F01 sign-off recommendation."),
            M(extra + "17F01_TerminalSignoff_A.asset", "1.6", I(1, 2, 8), "17F01 option A sign-off and next-household direction."),
            M(extra + "17F01_TerminalSignoff_B.asset", "1.6", R(3, 8), "17F01 option B sign-off and next-household direction."),

            M(extra + "17F02_TerminalIntro.asset", "2.0", R(0, 1), "17F02 terminal introduction."),
            M(root + "17F02_BedroomWake.asset", "2.1", R(0, 6), "17F02 dormant-unit bedroom opening."),
            M(root + "17F02_BedroomConfide.asset", "2.2", R(0, 2), "17F02 companion-mode decision and Claire's account."),
            M(root + "17F02_BedroomComfort.asset", "2.2", R(3, 5), "17F02 comfort response and session archive."),
            M(root + "17F02_WifeExit.asset", "2.3", R(0, 1), "17F02 dinner call and Claire's response."),
            M(root + "17F02_DiningObservation.asset", "2.3", R(2, 10), "17F02 dining-room observation."),
            M(root + "17F02_LogAccess.asset", "2.4", R(0, 12), "17F02 household-log access and soft-guidance decision."),
            M(root + "17F02_ForcedShutdown.asset", "2.4", R(13, 15), "17F02 forced shutdown exchange."),
            M(root + "17F02_BlackAudioArgument.asset", "2.5", R(0, 28), "17F02 black-screen argument recording."),
            M(extra + "17F02_TerminalSignoffIntro.asset", "2.6", R(0, 4), "17F02 terminal recommendation."),
            M(extra + "17F02_TerminalSignoff_A.asset", "2.6", I(5, 6, 13, 14), "17F02 option A sign-off and 17F03 alert."),
            M(extra + "17F02_TerminalSignoff_B.asset", "2.6", R(7, 14), "17F02 option B sign-off and 17F03 alert."),

            M(extra + "17F03_CorridorTerminal.asset", "3.0", R(0, 2), "17F03 corridor-terminal alert and emergency-entry briefing."),
            M(extra + "17F03_TerminalEntry.asset", "3.1", I(0), "17F03 enter-unit instruction."),
            M(root + "17F03_HumanEntryParents.asset", "3.2", R(0, 6), "17F03 parent explanation after Mia enters the unit."),
            M(extra + "17F03_InspectionRecallPrompt.asset", "3.2", I(7), "Field Unit instruction shown at the physical-unit inspection camera."),
            M(root + "17F03_MiddayConflict.asset", "3.3", R(0, 1), "17F03 midday conflict opening."),
            M(root + "17F03_MediateToDaughter.asset", "3.3", I(2), "17F03 mediation line addressed to Ava."),
            M(root + "17F03_MediateToMother.asset", "3.3", I(3, 4), "17F03 mediation line addressed to Laura and completion cue."),
            M(root + "17F03_NightDaughter.asset", "3.4", R(0, 6), "17F03 night conversation with Ava."),
            M(root + "17F03_NightShutdownLeadIn.asset", "3.4", R(7, 9), "17F03 failed standard response and Ava's interruption."),
            M(root + "17F03_NightShutdown.asset", "3.4", I(10), "17F03 deep-sleep system line."),
            M(root + "17F03_NightShutdownAction.asset", "3.4", I(10), "Compatibility copy of the 17F03 deep-sleep system line."),
            M(extra + "17F03_PostReplayQuestion.asset", "3.5", R(0, 1), "Laura and Mia speak immediately after the recorded replay."),
            M(root + "17F03_PostReplayExplanation.asset", "3.5", R(2, 5), "17F03 technical explanation before the disposition panel reopens."),
            M(extra + "17F03_PostReplay_A.asset", "3.5", R(3, 7), "17F03 option A result."),
            M(extra + "17F03_PostReplay_B.asset", "3.5", I(8, 10, 11, 12, 13, 14, 15), "17F03 option B result excluding the conditional warning."),
            M(extra + "17F03_CorridorEvaluation_A.asset", "3.5", I(16), "17F03 corridor evaluation after option A."),
            M(extra + "17F03_CorridorEvaluation_B.asset", "3.5", I(17), "17F03 corridor evaluation after option B."),
            M(extra + "17F03_PositiveTrustShiftResult.asset", "3.5", I(18), "17F03 positive cumulative-rating result in the corridor."),
            M(extra + "17F03_NegativeTrustSupervisorWarning.asset", "3.5", I(9), "17F03 option B warning used only when resulting trust is negative."),
            M(extra + "17F03_AllInspectionsComplete.asset", "3.5", I(16), "17F03 common completion cue after either disposition."),

            M(finale + "17F04_HomeGreeting_High.asset", "4.1", R(0, 3), "17F04 terminal-side guardian-confirmation exchange (positive trust variant)."),
            M(finale + "17F04_HomeGreeting_Low.asset", "4.1", R(0, 3), "17F04 terminal-side guardian-confirmation exchange (negative trust variant)."),
            M(finale + "17F04_ChristmasPhoto.asset", "4.2", R(0, 1), "17F04 first photo narration."),
            M(finale + "17F04_SecondPhoto.asset", "4.2", R(2, 4), "Optional 17F04 second photo narration."),
            M(finale + "17F04_PhotoCompletion.asset", "4.2", I(5), "Objective shown after all available photo pages are reviewed."),
            M(finale + "17F04_HearingDaughterRoom.asset", "4.3", R(0, 8), "17F04 dialogue heard outside Lily's door."),
            M(finale + "17F04_DaughterRoom_High.asset", "4.4", R(0, 9), "17F04 daughter-room conversation (positive trust variant)."),
            M(finale + "17F04_DaughterRoom_Low.asset", "4.4", R(0, 9), "17F04 daughter-room conversation (negative trust variant)."),
            M(finale + "17F04_FinalChoiceAdvisory.asset", "4.5", R(0, 1), "Field Unit advisory before the final A/B choice unlocks."),
            M(finale + "17F04_AnswerSelf.asset", "4.5", R(0, 10), "17F04 path A: Mia answers Lily herself."),
            M(finale + "17F04_CompanionAnswer.asset", "4.7", R(18, 25), "17F04 path B: the home unit answers and the Field Unit closes the shift."),
            M(finale + "17F04_CompanionAnswer_PositiveRating.asset", "4.7", I(26), "Positive cumulative-rating line after retaining the unit."),
            M(finale + "17F04_CompanionAnswer_NegativeRating.asset", "4.7", I(27), "Negative cumulative-rating line after retaining the unit."),
            M(finale + "17F04_Shutdown_High.asset", "4.6", R(0, 12), "17F04 positive-trust shutdown and proper goodbye."),
            M(finale + "17F04_Shutdown_Low.asset", "4.6", I(0, 1, 2, 13, 14, 15, 16), "17F04 negative-trust forced shutdown."),
            M(finale + "17F04_Epilogue_High_Shutdown.asset", "4.7", R(0, 17), "17F04 path A black-screen epilogue (positive trust compatibility variant)."),
            M(finale + "17F04_Epilogue_Low_Shutdown.asset", "4.7", R(0, 17), "17F04 path A black-screen epilogue (negative trust compatibility variant)."),
            M(finale + "17F04_Epilogue_High_Retain.asset", "4.8", R(0, 24), "17F04 path B black-screen epilogue (positive trust compatibility variant)."),
            M(finale + "17F04_Epilogue_Low_Retain.asset", "4.8", R(0, 24), "17F04 path B black-screen epilogue (negative trust compatibility variant).")
        };
    }

    private static DialogueMapping M(string path, string scene, int[] indices, string purpose)
    {
        return new DialogueMapping(path, scene, indices, purpose);
    }

    private static int[] I(params int[] indices)
    {
        return indices;
    }

    private static int[] R(int first, int last)
    {
        return Enumerable.Range(first, last - first + 1).ToArray();
    }

    private static string GetFinalScriptPath()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        return Path.Combine(projectRoot, FinalScriptFileName);
    }

    private static void EnsureFolder(string folder)
    {
        folder = folder.Replace('\\', '/').TrimEnd('/');
        if (AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        string name = Path.GetFileName(folder);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
