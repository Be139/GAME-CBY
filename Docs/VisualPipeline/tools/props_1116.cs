// 2026-11-16: places the 38 generated props (list_1116.txt) into the scene. Every object it makes is named P16_* under the room's own Props group and is rebuilt on each run.
// Positions are floor coordinates (u, height, v) chosen against the existing props so nothing stands in a doorway or inside furniture. Run the placement audit after it.
// Also: the box-built reception desk and the old water dispenser model are hidden (their colliders stay).
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var sb = new System.Text.StringBuilder();
const string Rooms = "Assets/Art/Generated/Rooms";
var glowSh = UnityEngine.Shader.Find("HEARTH/GlowCard");
var quadMesh = UnityEngine.Resources.GetBuiltinResource<UnityEngine.Mesh>("Quad.fbx");
System.Func<string, UnityEngine.Color> Hex = s => { UnityEngine.Color c; UnityEngine.ColorUtility.TryParseHtmlString("#" + s, out c); return c; };
UnityEngine.Transform root = null, props = null; int placed = 0;
System.Func<string, bool> Use = path => { var g = UnityEngine.GameObject.Find(path); if (g == null) { sb.AppendLine("missing root " + path); root = null; props = null; return false; } root = g.transform; props = root.Find("Props"); if (props == null) { sb.AppendLine("no Props under " + path); return false; }
    for (int i = props.childCount - 1; i >= 0; i--) if (props.GetChild(i).name.StartsWith("P16_")) UnityEngine.Object.DestroyImmediate(props.GetChild(i).gameObject); return true; };
// box of an object in the room's own axes
System.Func<UnityEngine.Transform, UnityEngine.Bounds> Box = t => { bool any = false; var b = new UnityEngine.Bounds();
    foreach (var mf in t.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) { if (mf.sharedMesh == null) continue; var mb = mf.sharedMesh.bounds; for (int i = 0; i < 8; i++) { var c = new UnityEngine.Vector3(i % 2 == 0 ? mb.min.x : mb.max.x, i / 2 % 2 == 0 ? mb.min.y : mb.max.y, i / 4 == 0 ? mb.min.z : mb.max.z); var p = root.InverseTransformPoint(mf.transform.TransformPoint(c)); if (!any) { b = new UnityEngine.Bounds(p, UnityEngine.Vector3.zero); any = true; } else b.Encapsulate(p); } } return b; };
// fit: 'H' height, 'F' longest side of the footprint. y is where the object's underside sits.
System.Func<string, string, char, float, float, float, float, float, bool, UnityEngine.GameObject> Put = (id, name, fit, size, u, y, v, yaw, solid) => { if (props == null) return null;
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Rooms + "/" + id + "/" + id + ".fbx"); if (src == null) { sb.AppendLine("missing model " + id); return null; }
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(src, props); go.name = "P16_" + name; var baseRot = src.transform.localRotation;
    go.transform.localPosition = UnityEngine.Vector3.zero; go.transform.localRotation = baseRot; go.transform.localScale = UnityEngine.Vector3.one;
    var unit = Box(go.transform).size; float refSize = fit == 'H' ? unit.y : UnityEngine.Mathf.Max(unit.x, unit.z); float s = size / UnityEngine.Mathf.Max(refSize, 1e-4f);
    go.transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f) * baseRot; go.transform.localScale = new UnityEngine.Vector3(s, s, s);
    var b = Box(go.transform); go.transform.localPosition += new UnityEngine.Vector3(u - b.center.x, y - b.min.y, v - b.center.z);
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) { UnityEditor.GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0); r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes; }
    if (solid) { var mf = go.GetComponentInChildren<UnityEngine.MeshFilter>(); var c = mf.gameObject.AddComponent<UnityEngine.BoxCollider>(); c.center = mf.sharedMesh.bounds.center; c.size = mf.sharedMesh.bounds.size; }
    placed++; return go; };
// a small light and glow for props that should read as lit (screens, lamps, charging rings)
System.Action<UnityEngine.GameObject, float, string, float, float, float> Lit = (go, dy, hex, power, range, cardSize) => { if (go == null) return; var b = Box(go.transform); var p = root.TransformPoint(new UnityEngine.Vector3(b.center.x, b.min.y + dy, b.center.z));
    if (power > 0f) { var lg = new UnityEngine.GameObject("Light"); lg.transform.SetParent(go.transform, true); lg.transform.position = p; var l = lg.AddComponent<UnityEngine.Light>(); l.type = UnityEngine.LightType.Point; l.color = Hex(hex); l.intensity = power; l.range = range; l.shadows = UnityEngine.LightShadows.None; l.lightmapBakeType = UnityEngine.LightmapBakeType.Realtime; }
    if (cardSize > 0f && glowSh != null) { var mp = "Assets/Art/Generated/Rooms/shared/atmos/M_Glow_" + hex + "_035.mat"; var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(mp); if (m == null) { m = new UnityEngine.Material(glowSh); UnityEditor.AssetDatabase.CreateAsset(m, mp); } m.SetColor("_Color", Hex(hex)); m.SetFloat("_Intensity", 0.35f);
        var cg = new UnityEngine.GameObject("Glow"); cg.transform.SetParent(go.transform, true); cg.transform.position = p; cg.transform.rotation = UnityEngine.Quaternion.identity; var ls = go.transform.lossyScale.x; cg.transform.localScale = new UnityEngine.Vector3(cardSize / ls, cardSize / ls, 1f);
        cg.AddComponent<UnityEngine.MeshFilter>().sharedMesh = quadMesh; var r = cg.AddComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; } };
System.Action<string> HideRenderers = path => { var g = UnityEngine.GameObject.Find(path); if (g == null) { sb.AppendLine("not found " + path); return; } foreach (var r in g.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) if (r.enabled) { r.enabled = false; UnityEditor.EditorUtility.SetDirty(r); } };

// ---------------- street, plaza, shop roofs ----------------
if (Use("OutdoorProps/VisualPass_Street")) {
    Lit(Put("vending_machine", "Vending", 'H', 1.9f, 22.3f, 0f, -1.4f, YAW_VENDING, false), 1.0f, "FFE2B8", 1.4f, 3.5f, 1.6f);
    Put("parcel_locker", "ParcelLocker", 'F', 2.6f, 3.0f, 0f, 42.0f, YAW_LOCKER, false);
    Lit(Put("unit_charging_dock", "UnitDock_A", 'F', 1.0f, 20.2f, 0f, 35.6f, YAW_DOCK, false), 0.15f, "BFE8FF", 0.6f, 2f, 1.1f);
    Lit(Put("unit_charging_dock", "UnitDock_B", 'F', 1.0f, 21.5f, 0f, 35.6f, YAW_DOCK, false), 0.15f, "BFE8FF", 0.6f, 2f, 1.1f);
    Put("traffic_light", "TrafficLight_SE", 'H', 4.2f, 26.3f, 0f, -9.0f, 0f, false); Put("traffic_light", "TrafficLight_Far", 'H', 4.2f, 37.7f, 0f, -20.4f, 180f, false);
    Put("pedestrian_signal", "PedSignal_E1", 'H', 2.8f, 26.25f, 0f, 19.0f, 90f, false); Put("pedestrian_signal", "PedSignal_E2", 'H', 2.8f, 37.75f, 0f, 23.0f, -90f, false); Put("pedestrian_signal", "PedSignal_S", 'H', 2.8f, 8.0f, 0f, -20.4f, 0f, false);
    Put("street_sign_pole", "SignPole", 'H', 3.4f, 26.2f, 0f, 33.8f, 0f, false);
    Put("fire_hydrant", "Hydrant_1", 'H', 0.75f, 25.6f, 0f, 6.6f, 0f, false); Put("fire_hydrant", "Hydrant_2", 'H', 0.75f, -15.6f, 0f, -7.8f, 0f, false);
    Put("utility_box", "UtilityBox", 'H', 1.2f, 25.4f, 0f, 23.6f, 90f, false);
    Put("cafe_table_set", "CafeSet_1", 'F', 1.7f, 22.6f, 0f, 14.6f, 0f, false); Put("cafe_table_set", "CafeSet_2", 'F', 1.7f, 22.6f, 0f, 24.0f, 35f, false);
    Put("cafe_table_set", "CafeSet_3", 'F', 1.7f, 42.2f, 0f, -9.6f, 0f, false); Put("cafe_table_set", "CafeSet_4", 'F', 1.7f, 42.2f, 0f, -17.2f, 60f, false);
    Put("a_frame_sign", "AFrame_1", 'H', 1.0f, 42.7f, 0f, -5.6f, YAW_FACE_WEST, false); Put("a_frame_sign", "AFrame_2", 'H', 1.0f, 42.7f, 0f, 18.4f, YAW_FACE_WEST, false); Put("a_frame_sign", "AFrame_3", 'H', 1.0f, -14.0f, 0f, -23.6f, YAW_FACE_NORTH, false);
    Put("e_scooter", "Scooter_1", 'F', 1.15f, 24.2f, 0f, -1.3f, 20f, false); Put("e_scooter", "Scooter_2", 'F', 1.15f, 23.6f, 0f, 40.0f, 110f, false);
    Put("newspaper_box", "NewsBox", 'H', 1.2f, 25.4f, 0f, 11.4f, YAW_FACE_WEST, false);
    Put("crates_stack", "Crates_1", 'H', 1.0f, 43.1f, 0f, 0.6f, 15f, false); Put("crates_stack", "Crates_2", 'H', 1.0f, 3.0f, 0f, -24.2f, -20f, false);
    Put("road_barrier", "Barrier_1", 'F', 1.4f, 37.2f, 0f, 31.0f, 90f, false); Put("road_barrier", "Barrier_2", 'F', 1.4f, 37.2f, 0f, 33.0f, 80f, false);
    Put("delivery_robot", "DeliveryBot_1", 'F', 0.85f, 23.9f, 0f, 27.2f, 0f, false); Put("delivery_robot", "DeliveryBot_2", 'F', 0.85f, 41.3f, 0f, 10.0f, 180f, false);
    Put("tree_planter_ring", "TreeRing_1", 'F', 2.2f, 10.8f, 0f, 40.6f, 0f, false); Put("tree_planter_ring", "TreeRing_2", 'F', 2.2f, 19.6f, 0f, 40.2f, 70f, false);
    Lit(Put("food_stall", "FoodStall", 'F', 2.3f, 42.0f, 0f, -13.0f, YAW_FACE_WEST, false), 1.6f, "FFB060", 2.2f, 5f, 2.2f);
    Put("fruit_stand", "FruitStand", 'F', 2.1f, 42.4f, 0f, -2.6f, YAW_FACE_WEST, false);
    Put("flower_stand", "FlowerStand", 'F', 2.1f, 42.4f, 0f, 22.0f, YAW_FACE_WEST, false);
    Lit(Put("newsstand", "Newsstand", 'F', 2.5f, -2.0f, 0f, -22.9f, YAW_FACE_NORTH, false), 1.5f, "FFE2B8", 1.6f, 4f, 0f);
    Put("delivery_van", "Van", 'F', 4.7f, 36.0f, 0f, 13.0f, YAW_VAN, false); Put("compact_taxi", "Taxi", 'F', 4.2f, 12.0f, 0f, -17.6f, YAW_TAXI, false);
    var hE = new[] { 12f, 16f, 10f, 14f, 18f, 11f, 15f };
    for (int i = 0; i < 7; i++) { float v = -14f + i * 12f, top = hE[i] + 0.4f; Put("roof_water_tank", "RoofTank_E" + i, 'H', 2.6f, 49f + (i % 2) * 2f, top, v + 2.5f, i * 40f, false); Put("roof_ac_unit", "RoofAC_E" + i, 'F', 1.6f, 47f, top, v - 2.6f, 0f, false);
        if (i == 1 || i == 4) Put("roof_antenna", "RoofAntenna_E" + i, 'H', 4.2f, 53f, top, v - 1f, 0f, false); }
    Put("billboard_frame", "Billboard_E2", 'F', 7.5f, 45.4f, 10.4f, 10f, YAW_FACE_WEST, false);
    var hS = new[] { 14f, 10f, 16f, 12f, 18f, 11f };
    for (int j = 0; j < 6; j++) { float u = -26f + j * 12f, top = hS[j] + 0.4f; Put("roof_water_tank", "RoofTank_S" + j, 'H', 2.6f, u + 2.5f, top, -31f - (j % 2) * 2f, j * 50f, false); Put("roof_ac_unit", "RoofAC_S" + j, 'F', 1.6f, u - 2.6f, top, -28.5f, 90f, false);
        if (j == 2) Put("roof_antenna", "RoofAntenna_S" + j, 'H', 4.2f, u, top, -34f, 0f, false); } }
// ---------------- lobby ----------------
if (Use("Lobby/VisualPass_Lobby")) {
    Put("reception_desk", "Reception", 'F', 5.2f, 8.6f, 0f, 12.2f, YAW_DESK, true); foreach (var n in new[] { "Lobby_ReceptionBody", "Lobby_ReceptionTopA", "Lobby_ReceptionTopB" }) HideRenderers("Lobby/VisualPass_Lobby/Shell/" + n);
    foreach (var sv in new[] { 10.2f, 11.6f, 13.0f, 14.4f }) Put("queue_stanchion", "Stanchion_" + sv.ToString("F0"), 'H', 1.0f, 11.1f, 0f, sv, 90f, false);
    Lit(Put("wayfinding_totem", "Totem", 'H', 2.0f, 11.0f, 0f, 21.0f, YAW_TOTEM, true), 1.2f, "FFE9C8", 1.2f, 3f, 1.4f);
    Put("magazine_rack", "MagazineRack", 'H', 1.0f, 7.9f, 0f, 20.2f, 0f, true);
    Lit(Put("coffee_cart", "CoffeeCart", 'F', 2.1f, 16.4f, 0f, 9.6f, YAW_CART, true), 1.3f, "FFC890", 1.4f, 3.5f, 0f);
    Lit(Put("work_pod", "WorkPod_1", 'H', 2.2f, 1.2f, 0f, 14.8f, YAW_POD, true), 1.4f, "FFD2A0", 1.2f, 2.5f, 0f);
    Lit(Put("work_pod", "WorkPod_2", 'H', 2.2f, 1.2f, 0f, 16.9f, YAW_POD, true), 1.4f, "FFD2A0", 1.2f, 2.5f, 0f);
    Put("lobby_sculpture", "Sculpture", 'H', 2.2f, 8.6f, 0f, 4.6f, 30f, true); }
// ---------------- 17F corridor and halls ----------------
if (Use("Floor17/VisualPass_Corridor")) {
    Put("door_number_plate", "Plate_F01", 'F', 0.36f, -6.64f, 2.18f, 2.1f, YAW_WALL_E, false); Put("door_number_plate", "Plate_F02", 'F', 0.36f, -6.64f, 2.18f, -15.7f, YAW_WALL_E, false);
    Put("door_number_plate", "Plate_F03", 'F', 0.36f, -9.52f, 2.18f, -2.85f, YAW_WALL_W, false); Put("door_number_plate", "Plate_F04", 'F', 0.36f, -3.3f, 2.18f, -24.72f, YAW_WALL_S, false);
    Put("mailbox_bank", "Mailboxes", 'F', 1.6f, -6.74f, 1.1f, -8.5f, YAW_WALL_E, false);
    foreach (var cv in new[] { 8f, 4.5f, 0f, -5f, -10f, -14.5f }) Put("ceiling_light_flush", "CeilingLight_" + cv.ToString("F0"), 'F', 0.62f, -8.1f, 2.74f, cv, 0f, false);
    Lit(Put("wayfinding_totem", "Totem_Arrival", 'H', 1.9f, -10.9f, 0f, 9.0f, YAW_TOTEM, true), 1.2f, "FFE9C8", 1.0f, 3f, 1.2f); }
// ---------------- flats ----------------
if (Use("Floor17/Apartment_17F03/VisualPass_17F03")) {
    Put("water_dispenser", "WaterDispenser", 'H', 1.25f, -13.36f, 0f, -2.47f, YAW_DISPENSER, false); HideRenderers("Floor17/Apartment_17F03/WaterDispenser");
    Lit(Put("home_unit_dock", "UnitDock", 'F', 0.95f, -15.06f, 0f, -3.19f, 90f, false), 0.12f, "BFE8FF", 0.5f, 1.6f, 0.9f); }
if (Use("Floor17/Apartment_17F04/VisualPass_17F04")) Lit(Put("home_unit_dock", "UnitDock", 'F', 0.95f, 1.38f, 0f, -33.0f, -90f, false), 0.12f, "BFE8FF", 0.5f, 1.6f, 0.9f);
// Noah room: no dock. The audit put it inside the swing zone of the room door (Door_2_Milk_01), so it was dropped; Use() still clears an old one.
Use("Floor17/Apartment_17F01/VisualPass_NoahRoom");
// the primitive roof kit on the shop rows is replaced by the models above
var shops = UnityEngine.GameObject.Find("OutdoorProps/VisualPass_Street/Shops_1115"); if (shops != null) foreach (UnityEngine.Transform t in shops.transform) if (t.name.StartsWith("RoofTank_") || t.name.StartsWith("RoofUnit")) t.gameObject.SetActive(false);
// props about a metre or larger take part in the bake (they cast baked shadows and bounce light) but stay lit by light probes, so no lightmap space is spent on them
int gi = 0; foreach (var mr in UnityEngine.Object.FindObjectsOfType<UnityEngine.MeshRenderer>(true)) { if (mr.name == "Glow") continue; bool mine = false; for (var p = mr.transform; p != null; p = p.parent) if (p.name.StartsWith("P16_")) { mine = true; break; } if (!mine) continue;
    var sz = mr.bounds.size; if (UnityEngine.Mathf.Max(sz.x, UnityEngine.Mathf.Max(sz.y, sz.z)) < 0.9f) continue;
    UnityEditor.GameObjectUtility.SetStaticEditorFlags(mr.gameObject, UnityEditor.StaticEditorFlags.ContributeGI | UnityEditor.StaticEditorFlags.ReflectionProbeStatic); mr.receiveGI = UnityEngine.ReceiveGI.LightProbes; gi++; }
sb.AppendLine("bake contributors " + gi);
UnityEditor.AssetDatabase.SaveAssets(); var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
sb.AppendLine("placed " + placed + " saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
return sb.ToString();
