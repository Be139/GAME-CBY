var s = UnityEngine.RenderSettings.sun; if (s == null) return "no sun";
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
var f = s.transform.forward; return s.name + " fwd=" + f.ToString("0.00") + " floor(u,v)=(" + (f.x * ca + f.z * sa).ToString("0.00") + "," + (-f.x * sa + f.z * ca).ToString("0.00") + ") elev=" + (UnityEngine.Mathf.Asin(-f.y) * UnityEngine.Mathf.Rad2Deg).ToString("0.0");
