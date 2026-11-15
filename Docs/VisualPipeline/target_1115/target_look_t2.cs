    // target look v2, night spaces: shared grade, depth fog, lower sun; lamp glow, light cones, window shafts; street blockout (shop row, crossing); calmer city windows
    float F17 = 111.68f, FG = 0.2f;
    Bloom(1.0f, 0.82f, 0.74f); Vig(0.36f, 0.45f); Grade(0.75f, 16f, 8f); Fog("55639A", 0.0030f); Sun(3f, 330f, "FF8A5A", 0.40f);
    System.Action<float, float, float, float, float, float, float, string, float> Cone = (fy, u, y, v, r1, yb, r2, hex, inten) => {
        Shaft(FP(fy, u - r1, y, v), FP(fy, u + r1, y, v), FP(fy, u - r2, yb, v), FP(fy, u + r2, yb, v), hex, inten);
        Shaft(FP(fy, u, y, v - r1), FP(fy, u, y, v + r1), FP(fy, u, yb, v - r2), FP(fy, u, yb, v + r2), hex, inten); };
    var floorRot = UnityEngine.Quaternion.Euler(0f, -21.4f, 0f);
    // city windows: fewer lit, mostly warm, a little brighter so they bloom; restored afterwards
    foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:Material M_WindowNight_", new[] { "Assets/materials/City/WindowNight" })) {
        var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)); if (m == null || !m.HasProperty("_LitRatio")) continue;
        float r0 = m.GetFloat("_LitRatio"), i0 = m.GetFloat("_Intensity"); var mix0 = m.GetVector("_Mix"); var mm = m;
        undo.Add(() => { mm.SetFloat("_LitRatio", r0); mm.SetFloat("_Intensity", i0); mm.SetVector("_Mix", mix0); });
        m.SetFloat("_LitRatio", r0 * 0.5f); m.SetFloat("_Intensity", 2.4f); m.SetVector("_Mix", new UnityEngine.Vector4(0.66f, 0.18f, 0.10f, 0.04f)); }
    // lobby: less flat overhead wash, stronger warm pools under the pendants
    LScale("Spot Light (1)", 0.35f);
    foreach (var p in new[] { new[] { 1.9f, 0.6f }, new[] { 17.5f, 20.9f }, new[] { 2.75f, 23.2f }, new[] { 16.3f, 1.2f } }) {
        TL(FP(FG, p[0], 4.0f, p[1]), FP(FG, p[0], 0f, p[1]), "FFB060", 60f, 9f, 80f, false);
        Card(FP(FG, p[0], 4.25f, p[1]), 5.5f, "FFC070", 0.55f); Cone(FG, p[0], 4.2f, p[1], 1.0f, 0.05f, 2.8f, "FFC070", 0.14f); }
    TL(FP(FG, 10.6f, 2.4f, 12.5f), UnityEngine.Vector3.zero, "FFC890", 3.0f, 5f, 0f, false);
    // street lamps: glow at the head and a cone down to the pavement
    foreach (var p in new[] { new[] { 25.7f, -3f }, new[] { 25.7f, 9f }, new[] { 25.7f, 21f }, new[] { 25.7f, 32f }, new[] { 6f, 36f }, new[] { 6f, 46f }, new[] { 18f, 46f }, new[] { 29f, 42f }, new[] { -6f, -8f }, new[] { 6f, -8f }, new[] { 18f, -8f } }) {
        Card(FP(FG, p[0], 5.0f, p[1]), 2.4f, "FFC48A", 0.9f); Cone(FG, p[0], 5.0f, p[1], 0.15f, 0.05f, 2.8f, "FFC48A", 0.16f); }
    // street blockout: low-rise shop rows across the east and south streets, textures from tgt_facades.py
    var lit = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); temps.Add(lit); lit.SetColor("_BaseColor", Hex("20242F")); lit.SetFloat("_Smoothness", 0.2f);
    var fdir = "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/target/facades/";
    System.Action<string, float, float, float, float, float, bool> Shop = (name, u, v, w, h, depth, east) => {
        var box = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube); box.hideFlags = UnityEngine.HideFlags.HideAndDontSave; temps.Add(box);
        box.transform.rotation = floorRot; box.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = lit;
        if (east) { box.transform.position = FP(0f, u + depth * 0.5f, h * 0.5f, v); box.transform.localScale = new UnityEngine.Vector3(depth, h, w); }
        else { box.transform.position = FP(0f, u, h * 0.5f, v - depth * 0.5f); box.transform.localScale = new UnityEngine.Vector3(w, h, depth); }
        var tx = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGB24, true); temps.Add(tx); UnityEngine.ImageConversion.LoadImage(tx, System.IO.File.ReadAllBytes(fdir + "facade_" + name + ".png"));
        var fm = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit")); temps.Add(fm); fm.SetTexture("_BaseMap", tx); fm.SetColor("_BaseColor", new UnityEngine.Color(1.15f, 1.15f, 1.15f, 1f));
        var q = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad); q.hideFlags = UnityEngine.HideFlags.HideAndDontSave; temps.Add(q); q.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = fm; q.transform.localScale = new UnityEngine.Vector3(w, h, 1f);
        if (east) { q.transform.position = FP(0f, u - 0.03f, h * 0.5f, v); q.transform.rotation = floorRot * UnityEngine.Quaternion.Euler(0f, 90f, 0f); }
        else { q.transform.position = FP(0f, u, h * 0.5f, v + 0.03f); q.transform.rotation = floorRot * UnityEngine.Quaternion.Euler(0f, 180f, 0f); } };
    var hE = new[] { 12f, 16f, 10f, 14f, 18f, 11f, 15f }; for (int i = 0; i < 7; i++) Shop("E" + i, 44f, -14f + i * 12f, 12f, hE[i], 14f, true);
    var hS = new[] { 14f, 10f, 16f, 12f, 18f, 11f }; for (int i = 0; i < 6; i++) Shop("S" + i, -26f + i * 12f, -25f, 12f, hS[i], 14f, false);
    // shop light on the far pavement, and a crossing in front of the lobby
    foreach (var sv in new[] { -8f, 16f, 40f }) TL(FP(0f, 42.2f, 2.6f, sv), UnityEngine.Vector3.zero, "FFC890", 5f, 9f, 0f, false);
    foreach (var su in new[] { -8f, 16f }) TL(FP(0f, su, 2.6f, -23.2f), UnityEngine.Vector3.zero, "FFC890", 5f, 9f, 0f, false);
    var paint = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); temps.Add(paint); paint.SetColor("_BaseColor", Hex("B8BCC8")); paint.SetFloat("_Smoothness", 0.3f);
    for (int i = 0; i < 11; i++) { var s = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube); s.hideFlags = UnityEngine.HideFlags.HideAndDontSave; temps.Add(s); s.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = paint;
        s.transform.rotation = floorRot; s.transform.position = FP(0f, 27f + i * 1.0f, 0.03f, 21f); s.transform.localScale = new UnityEngine.Vector3(0.5f, 0.02f, 3.2f); }
    // 17F corridor: sconces, ceiling panels, terminal screen spill
    foreach (var p in new[] { new[] { -7.12f, 0.9f }, new[] { -9.12f, -1.6f }, new[] { -7.02f, -17f }, new[] { -2f, -24.32f } }) Card(FP(F17, p[0], 1.85f, p[1]), 1.6f, "FFC080", 0.9f);
    foreach (var cv in new[] { 8f, 4.5f, 0f, -5f, -10f, -14.5f }) { Card(FP(F17, -8.1f, 2.8f, cv), 1.3f, "FFE0C0", 0.5f); Cone(F17, -8.1f, 2.82f, cv, 0.25f, 0.05f, 1.1f, "FFE0C0", 0.07f); }
    TL(FP(F17, -7.5f, 1.5f, 3.39f), UnityEngine.Vector3.zero, "5FD8FF", 1.6f, 3.2f, 0f, false);
    // Noah's room: moonlight through the blinds, lamp glow
    for (int i = 0; i < 7; i++) { float y = 1.0f + i * 0.2f; Shaft(FP(F17, 1.9f, y, -1.9f), FP(F17, 1.9f, y, 1.4f), FP(F17, -1.4f, y - 1.6f, -1.9f), FP(F17, -1.4f, y - 1.6f, 1.4f), "7F9BFF", 0.22f); }
    Card(FP(F17, 0.67f, 1.0f, 1.53f), 1.6f, "FFB060", 0.6f);
    // 17F03: the unit's screen is the lit thing in the room; stronger blind stripes and shafts
    TL(FP(F17, -14.6f, 1.05f, -3.3f), UnityEngine.Vector3.zero, "CFEFFF", 1.2f, 3.2f, 0f, false); Card(FP(F17, -14.68f, 1.0f, -3.29f), 0.9f, "BFE8FF", 0.35f);
    LScale("Light_BlindStripes", 2.2f);
    for (int i = 0; i < 7; i++) { float y = 1.1f + i * 0.2f; Shaft(FP(F17, -18.15f, y, -5.4f), FP(F17, -18.15f, y, -2.7f), FP(F17, -14.5f, y - 1.1f, -4.3f), FP(F17, -14.5f, y - 1.1f, -1.6f), "8FA8FF", 0.15f); }
    // Lily's door: lamp glow and a soft bloom at the gap
    Card(FP(F17, -3.10f, 1.05f, -32.30f), 1.6f, "FFB060", 0.8f); Card(FP(F17, -1.62f, 1.1f, -30.9f), 2.2f, "FFA050", 0.5f);
