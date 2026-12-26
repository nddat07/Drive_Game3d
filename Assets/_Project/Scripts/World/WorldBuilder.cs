using System.Collections.Generic;
using UnityEngine;
public class Route {
    public Vector3[] p; public float length;
    public readonly List<float> stopS = new List<float>(), busS = new List<float>();
    public void Add(List<float> list, Vector3 q, Vector3 heading) { float s = Project(q); Get(s, out var x, out var d); if ((x - q).magnitude < 1 && Vector3.Dot(d, heading) > .9f) list.Add(s); }
    public Route(params Vector3[] pts) { p = pts; for (int i = 0; i < 4; i++) length += Vector3.Distance(p[i], p[(i + 1) % 4]); }
    public void Get(float s, out Vector3 pos, out Vector3 dir) {
        s = Mathf.Repeat(s, length);
        for (int i = 0; i < 4; i++) {
            var a = p[i]; var b = p[(i + 1) % 4]; float d = Vector3.Distance(a, b);
            if (s <= d) { dir = (b - a) / d; pos = a + dir * s; return; }
            s -= d;
        }
        pos = p[0]; dir = Vector3.forward;
    }
    public float Project(Vector3 q) {
        float best = 0, min = 1e9f;
        for (float s = 0; s < length; s += 0.5f) { Get(s, out var x, out _); float d = (x - q).sqrMagnitude; if (d < min) { min = d; best = s; } }
        return best;
    }
}
public static class WorldBuilder {
    public static Route[] routes;
    public static readonly List<(Vector3 pos, Vector3 dir)> stops = new List<(Vector3, Vector3)>();
    public static readonly List<Renderer> lamps = new List<Renderer>();
    public static readonly Vector3[] busStops = { new Vector3(100, 0, 598.2f), new Vector3(300, 0, 1.8f) };
    public static int Light() { float t = Time.time % 36; return t < 18 ? 0 : t < 21 ? 1 : 2; } // 0 xanh, 1 vàng, 2 đỏ
    public static (string name, int limit) Zone(Vector3 p) {
        if (p.z >= 540) return ("Khu dân cư 1", 50);
        if (p.z <= 60) return ("Khu dân cư 2", 40);
        if (p.x < 200 && Mathf.Abs(p.z - 200) < 15) return ("Giao lộ", 50);
        if (p.x < 200) return p.z < 300 ? ("Đường nông thôn", 60) : ("Quốc lộ", 80);
        return ("Cao tốc", p.z > 300 ? 70 : 100);
    }
    public static GameObject Box(string n, Vector3 pos, Vector3 size, Color c, Transform parent = null, bool solid = true, PrimitiveType t = PrimitiveType.Cube) {
        var g = GameObject.CreatePrimitive(t); g.name = n; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = size; var rd = g.GetComponent<Renderer>(); rd.sharedMaterial = new Material(rd.sharedMaterial) { color = c };
        if (!solid) Object.Destroy(g.GetComponent<Collider>());
        return g;
    }
    public static TextMesh Text(string s, Vector3 pos, float size, Color c, Transform parent = null, float yaw = 0) {
        var t = new GameObject("Text").AddComponent<TextMesh>();
        t.transform.SetParent(parent, false); t.transform.localPosition = pos; t.transform.localEulerAngles = new Vector3(0, yaw, 0);
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.font = f; t.GetComponent<MeshRenderer>().material = f.material;
        t.text = s; t.characterSize = size; t.fontSize = 60; t.anchor = TextAnchor.MiddleCenter; t.color = c;
        return t;
    }
    static void Sign(Vector3 p, string s, float yaw) {
        Box("Pole", p + Vector3.up, new Vector3(.1f, 2, .1f), Color.gray);
        var face = Quaternion.Euler(0, yaw, 0);
        Box("Plate", p + Vector3.up * 2.4f, new Vector3(1, 1, .05f), Color.white, null, false).transform.rotation = face;
        Text(s, p + Vector3.up * 2.4f - face * Vector3.forward * .05f, .08f, Color.red, null, yaw);
    }
    static Bounds GetBounds(GameObject g) {
        var rs = g.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
    static void Building(GameObject prefab, float x, float z, float yaw) {
        var m = Object.Instantiate(prefab);
        m.transform.Rotate(0, yaw, 0, Space.World);
        foreach (var c in m.GetComponentsInChildren<Collider>()) Object.Destroy(c);
        var b = GetBounds(m);
        m.transform.localScale *= Mathf.Min(14 / b.size.x, 10 / b.size.z); // vừa lô đất 14x10
        b = GetBounds(m);
        m.transform.position += new Vector3(x - b.center.x, -.1f - b.min.y, z - b.center.z);
        var hit = new GameObject("Building"); // giữ tên này để còn tính va chạm
        hit.transform.position = new Vector3(x, b.size.y / 2 - .1f, z);
        hit.AddComponent<BoxCollider>().size = b.size;
    }
    public static void Build() {
        stops.Clear(); lamps.Clear();
        routes = new[] {
            new Route(new Vector3(1.8f,0,1.8f), new Vector3(1.8f,0,598.2f), new Vector3(398.2f,0,598.2f), new Vector3(398.2f,0,1.8f)),
            new Route(new Vector3(-1.8f,0,-1.8f), new Vector3(401.8f,0,-1.8f), new Vector3(401.8f,0,601.8f), new Vector3(-1.8f,0,601.8f)) };
        Box("Ground", new Vector3(200, -.52f, 300), new Vector3(600, 1, 800), new Color(.25f, .5f, .2f));
        var road = new Color(.18f, .18f, .2f);
        foreach (var z in new[] { 0f, 600f }) Box("Road", new Vector3(200, -.09f, z), new Vector3(407, .2f, 7), road, null, false);
        Box("Road", new Vector3(0, -.095f, 300), new Vector3(7, .2f, 607), road, null, false);
        Box("Road", new Vector3(400, -.095f, 300), new Vector3(7.5f, .2f, 607), road, null, false);
        for (int z = 8; z < 600; z += 8) foreach (var x in new[] { 0f, 400f }) Box("Line", new Vector3(x, .02f, z), new Vector3(.15f, .01f, 3), Color.white, null, false);
        var list = Resources.LoadAll<GameObject>("Buildings"); // MỚI
        foreach (var z in new[] { 0f, 600f }) {
            for (int x = 20; x < 390; x += 22) {
                if (Mathf.Abs(x - 200) < 15) continue;
                foreach (var side in new[] { -16f, 16f }) {
                    if (list.Length > 0) Building(list[Random.Range(0, list.Length)], x, z + side, side > 0 ? 180 : 0); // MỚI
                    else {
                        float h = Random.value < .25f ? Random.Range(25, 45) : Random.Range(6, 12);
                        Box("Building", new Vector3(x, h / 2, z + side), new Vector3(14, h, 10), Color.HSVToRGB(Random.value, .25f, .85f));
                    }
                }
            }
            foreach (var d in new[] { 1f, -1f }) {
                float lane = z == 600 ? z - d * 1.8f : z + (-d) * 1.8f;
                var stop = new Vector3(200 - d * 8, 0, lane);
                stops.Add((stop, Vector3.right * d));
                Box("StopLine", stop + Vector3.up * .03f, new Vector3(.4f, .01f, 3.4f), Color.white, null, false);
                var lp = new Vector3(stop.x, 0, z + (lane > z ? 4.5f : -4.5f));
                Box("Pole", lp + Vector3.up * 2, new Vector3(.2f, 4, .2f), Color.gray);
                lamps.Add(Box("Lamp", lp + Vector3.up * 4.3f, Vector3.one * .7f, Color.green, null, false, PrimitiveType.Sphere).GetComponent<Renderer>());
            }
        }
        Box("Road", new Vector3(0, -.092f, 200), new Vector3(60, .2f, 7), road, null, false);
        Box("Road", new Vector3(18, -.093f, 150), new Vector3(30, .2f, 4), new Color(.5f, .35f, .2f), null, false);
        for (int z = 80; z < 290; z += 40) foreach (var x in new[] { -30f, 45f }) Box("Field", new Vector3(x, -.02f, z), new Vector3(30, .02f, 30), new Color(.7f, .65f, .2f), null, false);
        foreach (var d in new[] { 1f, -1f }) {
            var stop = new Vector3(d * 1.8f, 0, 200 - d * 8); stops.Add((stop, Vector3.forward * d));
            Box("StopLine", stop + Vector3.up * .03f, new Vector3(3.4f, .01f, .4f), Color.white, null, false);
            Box("Pole", new Vector3(d * 5, 2, stop.z), new Vector3(.2f, 4, .2f), Color.gray);
            lamps.Add(Box("Lamp", new Vector3(d * 5, 4.3f, stop.z), Vector3.one * .7f, Color.green, null, false, PrimitiveType.Sphere).GetComponent<Renderer>());
        }
        // TRANG TRÍ ĐƯỜNG
        var sidewalk = new Color(.65f, .63f, .6f);
        var trunk = new Color(.4f, .25f, .12f);
        var leaf = new Color(.15f, .55f, .2f);
        foreach (var z in new[] { 0f, 600f }) {
            Box("CenterLine", new Vector3(200, .02f, z), new Vector3(393, .01f, .15f), Color.yellow, null, false);
            foreach (var s in new[] { -1f, 1f }) {
                Box("EdgeLine", new Vector3(200, .02f, z + s * 3.2f), new Vector3(393, .01f, .15f), Color.white, null, false);
                Box("Sidewalk", new Vector3(200, -.05f, z + s * 5.2f), new Vector3(390, .2f, 3), sidewalk, null, false);
                for (int x = 31; x < 385; x += 22) {
                    if (Mathf.Abs(x - 200) < 15) continue;
                    var p = new Vector3(x, 0, z + s * 6f);
                    Box("Trunk", p + Vector3.up, new Vector3(.3f, 1, .3f), trunk, null, false, PrimitiveType.Cylinder);
                    Box("Leaf", p + Vector3.up * 2.8f, Vector3.one * 2.2f, leaf, null, false, PrimitiveType.Sphere);
                }
            }
        }
        foreach (var x in new[] { 0f, 400f })
            foreach (var s in new[] { -1f, 1f })
                Box("EdgeLine", new Vector3(x + s * 3.2f, .02f, 300), new Vector3(.15f, .01f, 593), Color.white, null, false);
                Scenery.Build();
                new GameObject("SaHinh").AddComponent<SaHinh>();
        foreach (var rt in routes) {
            foreach (var st in stops) rt.Add(rt.stopS, st.pos, st.dir);
            foreach (var b in busStops) { rt.Get(rt.Project(b), out _, out var d); rt.Add(rt.busS, b, d); }
        }
        foreach (var b in busStops) Sign(b + new Vector3(0, 0, b.z > 300 ? -4 : 4), "BUS", 90);
        Sign(new Vector3(5, 0, 70), "60", 0); Sign(new Vector3(5, 0, 305), "80", 0); Sign(new Vector3(30, 0, 595), "50", 90);
        Sign(new Vector3(395, 0, 535), "70", 180); Sign(new Vector3(395, 0, 295), "100", 180); Sign(new Vector3(370, 0, 5), "40", -90);
        Sign(new Vector3(130, 0, 595), "CẤM\nDỪNG", 90); Sign(new Vector3(260, 0, 5), "CẤM\nĐỖ", -90);
    }
}