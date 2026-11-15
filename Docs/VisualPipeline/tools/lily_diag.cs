// Read-only: where the leaf, knob and frame of Lily's door are, in floor coordinates.
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
var O = new UnityEngine.Vector3(-2312f, 111.68f, 595.6f);
System.Func<UnityEngine.Vector3, string> F = p => { var d = p - O; return "(" + (d.x * ca + d.z * sa).ToString("0.00") + "," + d.y.ToString("0.00") + "," + (-d.x * sa + d.z * ca).ToString("0.00") + ")"; };
var door = UnityEngine.GameObject.Find("Floor17/Apartment_17F04/Door_2_Brown (1)"); var sb = new System.Text.StringBuilder();
foreach (var r in door.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) { var b = r.bounds; sb.Append(r.name + " c=" + F(b.center) + " min=" + F(b.min) + " max=" + F(b.max) + " cast=" + r.shadowCastingMode + " static=" + r.gameObject.isStatic + "; "); }
foreach (var n in new[] { "Light_LilyDoorGap", "Light_LilyDeskWarm" }) { var l = UnityEngine.GameObject.Find("Floor17/Apartment_17F04/VisualPass_17F04/Lights/" + n).GetComponent<UnityEngine.Light>(); sb.Append(n + " pos=" + F(l.transform.position) + " fwd=" + l.transform.forward.ToString("0.00") + " culling=" + l.cullingMask + "; "); }
return sb.ToString();
