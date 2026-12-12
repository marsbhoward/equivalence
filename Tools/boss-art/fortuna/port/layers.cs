var FPn = typeof(Convergence.Bosses.FortunaPainter);
var P = new Convergence.Bosses.FortunaPainter.Pose();
var spec = "SPEC";
foreach (var kv in spec.Split(',')) { if (kv.Length == 0) continue; var a = kv.Split('=');
  if (a[0] == "jig") { var j = System.Array.ConvertAll(a[1].Split('+'), q => float.Parse(q, System.Globalization.CultureInfo.InvariantCulture)); P.Jig = new[] { new UnityEngine.Vector3(j[0], j[1], j[1] * 0.12f), new UnityEngine.Vector3(j[2], j[3], j[3] * 0.12f) }; continue; }
  var name = char.ToUpper(a[0][0]) + a[0].Substring(1);
  var f = typeof(Convergence.Bosses.FortunaPainter.Pose).GetField(name);
  if (f.FieldType == typeof(float)) f.SetValue(P, float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture));
  else if (f.FieldType == typeof(bool)) f.SetValue(P, a[1] == "1" || a[1] == "true");
  else if (f.FieldType.IsEnum) f.SetValue(P, System.Enum.Parse(f.FieldType, a[1], true));
  else { var hs = (System.Collections.Generic.HashSet<string>)f.GetValue(P); foreach (var s in a[1].Split('+')) hs.Add(s); } }
var D = Convergence.Bosses.FortunaPainter.Of(Convergence.Bosses.FortunaPainter.Outfit.OUTFIT);
int N = 320 * 350; var C = new UnityEngine.Color[N]; var A = new float[N];
var VW = Convergence.Bosses.FortunaPainter.View.VIEWNAME;
for (int L = 0; L < (VW == Convergence.Bosses.FortunaPainter.View.Front ? 7 : 1); L++) {
  var p = VW == Convergence.Bosses.FortunaPainter.View.Front ? Convergence.Bosses.FortunaPainter.PaintFront(D, P, (Convergence.Bosses.FortunaPainter.Layer)L) : Convergence.Bosses.FortunaPainter.PaintView(D, P, VW);
  for (int i = 0; i < N; i++) { float a = p.A[i]; if (a <= 0f) continue; float o = A[i];
    if (a >= 1f || o <= 0f) { C[i] = p.C[i]; A[i] = a >= 1f ? 1f : a; } else { float na = o + a * (1f - o), k = a / na; C[i] = UnityEngine.Color.LerpUnclamped(C[i], p.C[i], k); A[i] = na; } }
}
var b = new byte[N * 4];
for (int i = 0; i < N; i++) { var c = C[i]; b[i*4] = (byte)UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Round(c.r*255f),0,255); b[i*4+1] = (byte)UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Round(c.g*255f),0,255); b[i*4+2] = (byte)UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Round(c.b*255f),0,255); b[i*4+3] = (byte)UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Round(A[i]*255f),0,255); }
System.IO.File.WriteAllBytes("OUTPATH", b);
return "ok";
