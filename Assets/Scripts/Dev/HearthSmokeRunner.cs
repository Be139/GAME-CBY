#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

// Compiled in the editor (so compile errors show up there) and in development builds; release builds leave it out.
// It does nothing unless the player was started with -hearth-smoke, so editor Play mode is unaffected.
// Plays a scripted route in a built player so the package can be smoke-tested end to end:
//   HEARTH.exe -hearth-smoke route.txt [-hearth-smoke-out DIR]
// (Tools > Hearth > Build > Build Windows Development (Smoke Test) makes that build; Docs/VisualPipeline/tools/smoke/ holds
// the routes and run_smoke.sh.)
// route.txt holds steps separated by ';' or new lines, the same language as the editor's
// Docs/VisualPipeline/tools/_work/s1201/play_flow.cs:
//   wait S | shot NAME | adv | skipintro | auto on|off | call TYPE METHOD [ARG]
//   obj GAMEOBJECT METHOD [ARG] | until TYPE MEMBER VALUE TIMEOUT | walk S | quit
// "auto on" advances manual dialogue every 1.2 s, completes hold prompts after 1.5 s and resumes
// the pause menu if a focus change opened it. "walk S" pushes the human rig forward, back, right and
// left for S seconds each at its walking speed and logs the distances; movement switched off by a
// control lock, or a rig that cannot cover half the expected distance in any direction, is an error.
// Every step, warning, error and exception goes to DIR/smoke.log (default: next to the executable,
// folder SmokeOutput); the player quits after the last step.
public sealed class HearthSmokeRunner : MonoBehaviour
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private readonly Queue<string> steps = new Queue<string>();
    private readonly Dictionary<int, float> holdSeen = new Dictionary<int, float>();
    private string outputFolder;
    private string logPath;
    private float next;
    private bool auto;
    private float nextAuto;
    private string untilType, untilMember, untilValue;
    private float untilStart, untilEnd;
    private int errors;
    private bool finished;

    // "walk S" state: the rig is driven the way FirstPersonMovement drives it while a key is held
    // (velocity in the rig's frame, set every physics step), one direction after another.
    private static readonly Vector2[] WalkDirections =
    {
        new Vector2(0f, 1f), new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(-1f, 0f)
    };
    private FirstPersonMovement walkMover;
    private Rigidbody walkBody;
    private int walkIndex = -1;
    private float walkSeconds;
    private float walkStepEnd;
    private float walkBest;
    private Vector3 walkFrom;
    private string walkDistances;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string routeFile = Argument("-hearth-smoke");
        if (string.IsNullOrEmpty(routeFile))
        {
            return;
        }

        GameObject host = new GameObject("HearthSmokeRunner");
        DontDestroyOnLoad(host);
        host.AddComponent<HearthSmokeRunner>().Begin(routeFile, Argument("-hearth-smoke-out"));
    }

    private void Begin(string routeFile, string output)
    {
        Application.runInBackground = true;
        outputFolder = !string.IsNullOrEmpty(output)
            ? output
            : Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "SmokeOutput");
        Directory.CreateDirectory(outputFolder);
        logPath = Path.Combine(outputFolder, "smoke.log");
        File.WriteAllText(logPath, "HEARTH smoke " + Application.version + " " + Screen.width + "x" + Screen.height + " " + Screen.fullScreenMode + "\n");
        Application.logMessageReceived += OnLog;

        string text = File.Exists(routeFile) ? File.ReadAllText(routeFile) : string.Empty;
        foreach (string raw in text.Split(new[] { ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string step = raw.Trim();
            if (step.Length > 0 && !step.StartsWith("#", StringComparison.Ordinal))
            {
                steps.Enqueue(step);
            }
        }

        Write("route " + routeFile + ": " + steps.Count + " steps");
        next = Time.realtimeSinceStartup + 1f;
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
    }

    private void Update()
    {
        if (finished)
        {
            return;
        }

        float now = Time.realtimeSinceStartup;
        if (auto && now >= nextAuto)
        {
            nextAuto = now + 1.2f;
            AutoAdvance(now);
        }

        if (walkIndex >= 0)
        {
            if (Time.timeScale <= 0f)
            {
                // Paused (for example by a focus-loss pause menu that "auto on" is about to close):
                // physics does not run, so the walk clock waits as well.
                walkStepEnd += Time.unscaledDeltaTime;
                return;
            }

            UpdateWalk(now);
            return;
        }

        if (untilType != null)
        {
            object value = Member(FindInstance(FindType(untilType)), untilMember);
            bool hit = value != null && value.ToString() == untilValue;
            if (!hit && now < untilEnd)
            {
                return;
            }

            Write("until " + untilMember + "=" + untilValue + (hit
                ? " reached after " + (now - untilStart).ToString("F1", Inv) + "s"
                : " TIMEOUT (now " + value + ")"));
            untilType = null;
            next = now + 0.3f;
            return;
        }

        if (now < next)
        {
            return;
        }

        if (steps.Count == 0)
        {
            Finish();
            return;
        }

        RunStep(steps.Dequeue(), now);
    }

    private void RunStep(string step, float now)
    {
        string[] a = step.Split(' ');
        string note = string.Empty;
        next = now + 0.5f;
        try
        {
            switch (a[0])
            {
                case "wait":
                    next = now + float.Parse(a[1], Inv);
                    break;
                case "shot":
                    ScreenCapture.CaptureScreenshot(Path.Combine(outputFolder, a[1] + ".png"));
                    next = now + 0.3f;
                    break;
                case "adv":
                    foreach (MinLoopSubtitlePlayer player in FindObjectsOfType<MinLoopSubtitlePlayer>())
                    {
                        player.RequestManualAdvance();
                    }
                    next = now + 1f;
                    break;
                case "skipintro":
                    foreach (HearthIntroCinematic intro in FindObjectsOfType<HearthIntroCinematic>(true))
                    {
                        intro.Skip();
                    }
                    break;
                case "auto":
                    auto = a.Length > 1 && a[1] == "on";
                    next = now + 0.1f;
                    break;
                case "call":
                {
                    UnityEngine.Object target = FindInstance(FindType(a[1]));
                    note = target == null ? "NOT FOUND" : Invoke(target, a[2], a.Length > 3 ? a[3] : null);
                    break;
                }
                case "obj":
                {
                    // Same lookup as the editor driver: by name, inactive objects included, an active one preferred.
                    GameObject go = null;
                    foreach (Transform candidate in FindObjectsOfType<Transform>(true))
                    {
                        if (candidate.name == a[1] && (go == null || candidate.gameObject.activeInHierarchy))
                        {
                            go = candidate.gameObject;
                        }
                    }

                    note = "NOT FOUND";
                    if (go != null)
                    {
                        note = "NO METHOD";
                        foreach (MonoBehaviour component in go.GetComponents<MonoBehaviour>())
                        {
                            if (component != null && HasMethod(component, a[2]))
                            {
                                string result = Invoke(component, a[2], a.Length > 3 ? a[3] : null);
                                if (result == "ok")
                                {
                                    note = "ok " + component.GetType().Name;
                                    break;
                                }
                            }
                        }
                    }
                    break;
                }
                case "until":
                    untilType = a[1];
                    untilMember = a[2];
                    untilValue = a[3];
                    untilStart = now;
                    untilEnd = now + float.Parse(a[4], Inv);
                    return;
                case "walk":
                    if (BeginWalk(a.Length > 1 ? float.Parse(a[1], Inv) : 1f, now, out note))
                    {
                        return;
                    }
                    break;
                case "quit":
                    Finish();
                    return;
                default:
                    note = "UNKNOWN STEP";
                    break;
            }
        }
        catch (Exception exception)
        {
            note = "EXCEPTION " + (exception.InnerException ?? exception).Message;
            errors++;
        }

        Write(step + (note.Length > 0 ? " " + note : string.Empty));
    }

    private void FixedUpdate()
    {
        if (walkIndex < 0 || walkBody == null || walkMover == null)
        {
            return;
        }

        Vector2 direction = WalkDirections[walkIndex];
        float speed = walkMover.speed;
        walkBody.velocity = walkMover.transform.rotation *
            new Vector3(direction.x * speed, walkBody.velocity.y, direction.y * speed);
    }

    private bool BeginWalk(float seconds, float now, out string note)
    {
        walkMover = null;
        foreach (FirstPersonMovement mover in FindObjectsOfType<FirstPersonMovement>())
        {
            if (mover.gameObject.activeInHierarchy && (walkMover == null || mover.name == "HumanRig"))
            {
                walkMover = mover;
            }
        }

        walkBody = walkMover != null ? walkMover.GetComponent<Rigidbody>() : null;
        if (walkBody == null || !walkMover.enabled || walkBody.isKinematic)
        {
            errors++;
            note = walkBody == null ? "NO RIG" : "LOCKED (movement off or rigidbody kinematic)";
            walkMover = null;
            walkBody = null;
            return false;
        }

        // FirstPersonMovement would overwrite the velocity with zero input every physics step.
        walkMover.enabled = false;
        walkSeconds = Mathf.Max(0.2f, seconds);
        walkIndex = 0;
        walkBest = 0f;
        walkDistances = string.Empty;
        walkFrom = walkBody.position;
        walkStepEnd = now + walkSeconds;
        note = string.Empty;
        return true;
    }

    private void UpdateWalk(float now)
    {
        if (now < walkStepEnd)
        {
            return;
        }

        Vector3 moved = walkBody.position - walkFrom;
        moved.y = 0f;
        walkBest = Mathf.Max(walkBest, moved.magnitude);
        walkDistances += " " + moved.magnitude.ToString("F2", Inv);
        walkIndex++;
        if (walkIndex < WalkDirections.Length)
        {
            walkFrom = walkBody.position;
            walkStepEnd = now + walkSeconds;
            return;
        }

        walkIndex = -1;
        walkBody.velocity = new Vector3(0f, walkBody.velocity.y, 0f);
        walkMover.enabled = true;
        float expected = walkMover.speed * walkSeconds;
        bool stuck = walkBest < expected * 0.5f;
        if (stuck)
        {
            errors++;
        }

        Write("walk " + walkSeconds.ToString("F1", Inv) + " moved" + walkDistances +
              " m (forward back right left, expected " + expected.ToString("F1", Inv) + " each)" +
              (stuck ? " STUCK" : " ok"));
        walkMover = null;
        walkBody = null;
        next = now + 0.3f;
    }

    private void AutoAdvance(float now)
    {
        foreach (MinLoopSubtitlePlayer player in FindObjectsOfType<MinLoopSubtitlePlayer>())
        {
            if (player.IsPlaying)
            {
                player.RequestManualAdvance();
            }
        }

        foreach (HearthCompanionHoldPrompt prompt in FindObjectsOfType<HearthCompanionHoldPrompt>())
        {
            int id = prompt.GetInstanceID();
            if (!prompt.IsVisible)
            {
                holdSeen.Remove(id);
                continue;
            }

            float seen;
            if (!holdSeen.TryGetValue(id, out seen))
            {
                holdSeen[id] = now;
            }
            else if (now - seen > 1.5f)
            {
                prompt.ForceComplete();
                holdSeen.Remove(id);
                Write("auto: hold completed on " + prompt.name);
            }
        }

        foreach (HearthPauseMenuController pause in FindObjectsOfType<HearthPauseMenuController>())
        {
            if (pause.IsOpen)
            {
                pause.Resume();
                Write("auto: resumed a pause menu opened by a focus change");
            }
        }
    }

    private void Finish()
    {
        finished = true;
        Write("DONE errors=" + errors);
        Application.Quit();
    }

    private void OnLog(string message, string stackTrace, LogType type)
    {
        if (type == LogType.Log)
        {
            return;
        }

        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            errors++;
        }

        string first = string.IsNullOrEmpty(stackTrace) ? string.Empty : stackTrace.Split('\n')[0];
        string text = message.Length > 300 ? message.Substring(0, 300) : message;
        File.AppendAllText(logPath, "  !" + type + ": " + text.Replace("\n", " / ") + " @ " + first + "\n");
    }

    private void Write(string line)
    {
        File.AppendAllText(logPath, Time.realtimeSinceStartup.ToString("F1", Inv) + " " + line + " | " + State() + "\n");
    }

    private static string State()
    {
        var sb = new System.Text.StringBuilder();
        foreach (MinLoopFlowController flow in FindObjectsOfType<MinLoopFlowController>())
        {
            sb.Append("stage=").Append(flow.CurrentStage).Append(" res=").Append(flow.ActiveReplayResidentId).Append(' ');
        }

        foreach (HearthLobbyFlowController lobby in FindObjectsOfType<HearthLobbyFlowController>())
        {
            sb.Append("lobby=").Append(lobby.CurrentStage).Append(' ');
        }

        return sb.ToString();
    }

    private static string Argument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return null;
    }

    private static Type FindType(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null)
            {
                return type;
            }
        }

        return null;
    }

    private static UnityEngine.Object FindInstance(Type type)
    {
        if (type == null)
        {
            return null;
        }

        UnityEngine.Object best = null;
        foreach (UnityEngine.Object candidate in FindObjectsOfType(type, true))
        {
            Behaviour behaviour = candidate as Behaviour;
            if (behaviour != null && behaviour.isActiveAndEnabled)
            {
                return candidate;
            }

            if (best == null)
            {
                best = candidate;
            }
        }

        return best;
    }

    private static object Member(object target, string name)
    {
        for (Type type = target != null ? target.GetType() : null; type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, Members);
            if (field != null)
            {
                return field.GetValue(target);
            }

            PropertyInfo property = type.GetProperty(name, Members);
            if (property != null)
            {
                return property.GetValue(target);
            }
        }

        return null;
    }

    private static bool HasMethod(object target, string name)
    {
        foreach (MethodInfo method in target.GetType().GetMethods(Members))
        {
            if (method.Name == name)
            {
                return true;
            }
        }

        return false;
    }

    private static string Invoke(object target, string name, string argument)
    {
        foreach (MethodInfo method in target.GetType().GetMethods(Members))
        {
            if (method.Name != name)
            {
                continue;
            }

            ParameterInfo[] parameters = method.GetParameters();
            if (argument == null && parameters.Length == 0)
            {
                method.Invoke(target, null);
                return "ok";
            }

            if (argument != null && parameters.Length == 1)
            {
                Type parameterType = parameters[0].ParameterType;
                object value = parameterType.IsEnum
                    ? Enum.Parse(parameterType, argument)
                    : parameterType == typeof(string)
                        ? argument
                        : Convert.ChangeType(argument, parameterType, Inv);
                method.Invoke(target, new[] { value });
                return "ok";
            }
        }

        return "NO METHOD";
    }
}
#endif
