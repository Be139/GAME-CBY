// Scene 4.3, 2026-11-09: Lily's door stands ajar with warm light through the gap (script: "The door is ajar, with warm light through the gap").
// Only the leaf and knob of Floor17/Apartment_17F04/Door_2_Brown (1) swing about the hinge, into Lily's room; the frame and the door's interactable stay put.
// Two realtime lights, so nothing is rebaked: a shadowed warm spot inside the room aimed through the gap at the hallway floor, and a small warm desk light.
// ANGLE is the opening in degrees; the original local transforms are printed so the door can be put back.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
float angle = ANGLE;
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
var O = new UnityEngine.Vector3(-2312f, 111.68f, 595.6f);
System.Func<UnityEngine.Vector3, UnityEngine.Vector3> ToF = p => { var d = p - O; return new UnityEngine.Vector3(d.x * ca + d.z * sa, d.y, -d.x * sa + d.z * ca); };
System.Func<float, float, float, UnityEngine.Vector3> W = (u, y, v) => new UnityEngine.Vector3(-2312f + ca * u - sa * v, 111.68f + y, 595.6f + sa * u + ca * v);
var door = UnityEngine.GameObject.Find("Floor17/Apartment_17F04/Door_2_Brown (1)"); if (door == null) return "door not found";
UnityEngine.Transform leaf = null, knob = null; foreach (var t in door.GetComponentsInChildren<UnityEngine.Transform>(true)) { if (t.name == "Door" && t.GetComponent<UnityEngine.MeshFilter>() != null && leaf == null) leaf = t; if (t.name == "Knob" && knob == null) knob = t; } if (leaf == null || knob == null) return "leaf/knob missing";
var sb = new System.Text.StringBuilder();
// put the leaf back to the closed pose saved on first run, so the script can be re-run with another angle
var store = door.transform.Find("__ClosedPose");
if (store == null) {
    var g = new UnityEngine.GameObject("__ClosedPose"); g.transform.SetParent(door.transform, false); g.SetActive(false); store = g.transform;
    var a = new UnityEngine.GameObject("Door"); a.transform.SetParent(store, false); a.transform.localPosition = leaf.localPosition; a.transform.localRotation = leaf.localRotation;
    var b = new UnityEngine.GameObject("Knob"); b.transform.SetParent(store, false); b.transform.localPosition = knob.localPosition; b.transform.localRotation = knob.localRotation;
    sb.Append("saved closed pose leaf=" + leaf.localPosition.ToString("0.000") + "/" + leaf.localEulerAngles.ToString("0.0") + " knob=" + knob.localPosition.ToString("0.000") + "/" + knob.localEulerAngles.ToString("0.0") + " ");
} else {
    leaf.localPosition = store.Find("Door").localPosition; leaf.localRotation = store.Find("Door").localRotation;
    knob.localPosition = store.Find("Knob").localPosition; knob.localRotation = store.Find("Knob").localRotation;
}
// leaf extent along v from its mesh corners; the knob marks the latch side, the hinge is the far edge
var mesh = leaf.GetComponent<UnityEngine.MeshFilter>().sharedMesh; var mb = mesh.bounds; float vMin = 1e9f, vMax = -1e9f, uSum = 0f;
for (int i = 0; i < 8; i++) {
    var c = new UnityEngine.Vector3((i & 1) == 0 ? mb.min.x : mb.max.x, (i & 2) == 0 ? mb.min.y : mb.max.y, (i & 4) == 0 ? mb.min.z : mb.max.z);
    var f = ToF(leaf.TransformPoint(c)); vMin = UnityEngine.Mathf.Min(vMin, f.z); vMax = UnityEngine.Mathf.Max(vMax, f.z); uSum += f.x;
}
float u0 = uSum / 8f; var kf = ToF(knob.GetComponent<UnityEngine.MeshRenderer>().bounds.center);
// the "Knob" mesh also holds the hinge hardware, so its centre does not mark the latch; the handle was checked in a render: it is on the low-v side, toward the living room
    float vLatch = LATCHSIDE == "min" ? vMin : vMax; float vHinge = vLatch == vMin ? vMax : vMin; float s = UnityEngine.Mathf.Sign(vLatch - vHinge);
var hinge = W(u0, 0f, vHinge); var latch = W(u0, 1f, vLatch); latch.y = hinge.y;
// open into Lily's room (+u)
float sign = 1f; var test = UnityEngine.Quaternion.AngleAxis(angle, UnityEngine.Vector3.up) * (latch - hinge) + hinge; if (ToF(test).x < u0) sign = -1f;
leaf.RotateAround(hinge, UnityEngine.Vector3.up, sign * angle); knob.RotateAround(hinge, UnityEngine.Vector3.up, sign * angle);
sb.Append("u0=" + u0.ToString("0.00") + " hingeV=" + vHinge.ToString("0.00") + " latchV=" + vLatch.ToString("0.00") + " width=" + UnityEngine.Mathf.Abs(vLatch - vHinge).ToString("0.00") + " angle=" + (sign * angle) + " ");
// lights
var lightsRoot = UnityEngine.GameObject.Find("Floor17/Apartment_17F04/VisualPass_17F04/Lights");
System.Func<string, UnityEngine.LightType, UnityEngine.Light> MakeLight = (name, type) => {
    var old = lightsRoot.transform.Find(name); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var go = new UnityEngine.GameObject(name); go.transform.SetParent(lightsRoot.transform, false);
    var l = go.AddComponent<UnityEngine.Light>(); l.type = type; l.lightmapBakeType = UnityEngine.LightmapBakeType.Realtime; l.shadows = UnityEngine.LightShadows.Soft; l.shadowStrength = 1f; l.shadowBias = 0.02f; l.shadowNormalBias = 0.3f;
    go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>(); return l;
};
var warmCol = new UnityEngine.Color(1f, 0.70f, 0.42f);
var spot = MakeLight("Light_LilyDoorGap", UnityEngine.LightType.Spot);
spot.transform.position = W(u0 + 1.7f, 1.6f, vLatch + s * 0.45f); spot.transform.LookAt(W(u0 - 1.7f, 0f, vLatch - s * 0.25f));
spot.color = warmCol; spot.intensity = SPOTI; spot.range = 8f; spot.spotAngle = 60f; spot.innerSpotAngle = 28f; spot.shadowResolution = UnityEngine.Rendering.LightShadowResolution.High;
var desk = MakeLight("Light_LilyDeskWarm", UnityEngine.LightType.Point);
desk.transform.position = W(1.5f, 1.05f, -30.4f); desk.color = new UnityEngine.Color(1f, 0.67f, 0.40f); desk.intensity = DESKI; desk.range = 4.2f;
// a small warm light just inside the door, so the room seen through the gap is warm too
var inside = MakeLight("Light_LilyDoorInside", UnityEngine.LightType.Point);
inside.transform.position = W(u0 + 0.75f, 1.1f, vLatch - s * 0.15f); inside.color = warmCol; inside.intensity = INSIDEI; inside.range = 2.2f;
sb.Append("spot=" + ToF(spot.transform.position).ToString("0.00") + " ");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return sb.ToString();
