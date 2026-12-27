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
        if (p.y > 6 && Mathf.Abs(p.x - Highway.X) < 9) return ("Cao tốc", p.z > 300 ? 100 : 120);
        if (p.x < -10) return ("Đường làng", 50);
        if (p.x > 410) return ("Đường dẫn cao tốc", 60);
        if (p.z >= 540) return ("Khu dân cư 1", 50);
        if (p.z <= 60) return ("Khu dân cư 2", 40);
        if (p.x < 200 && Mathf.Abs(p.z - 200) < 15) return ("Giao lộ", 50);
        if (p.x < 200) return p.z < 300 ? ("Đường nông thôn", 60) : ("Quốc lộ", 80);
        return ("Quốc lộ", 80);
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
    // ===== MỞ RỘNG MAP: nông thôn, vòng xuyến, cầu vượt, đường lên cao tốc =====
    public static readonly List<(Vector3 a, Vector3 b, float half)> extraRoads = new List<(Vector3, Vector3, float)>();
    static readonly Vector2[] bridges = { new Vector2(400, 365), new Vector2(-8, 340) }; // tâm cầu (x, z), cầu chạy đông - tây
    const float BridgeH = 6, Deck = 20, Ramp = 60;
    static readonly Color asphalt = new Color(.18f, .18f, .2f);

    // Độ cao mặt cầu tại vị trí xe. Xe đi bên dưới cầu thì trả về 0
    public static float HeightAt(Vector3 p) {
        float best = 0, limit = p.y - .6f + 1.5f; // mặt cầu cao hơn mức này là đang đi bên dưới
        if (Mathf.Abs(p.x - Highway.X) <= Highway.Half && p.z > Highway.ZMin && p.z < Highway.ZMax && Highway.H < limit) best = Highway.H;
        foreach (var d in Highway.decks) {
            var flat = d.b - d.a; flat.y = 0;
            var rel = p - d.a; rel.y = 0;
            float t = Vector3.Dot(rel, flat) / flat.sqrMagnitude;
            if (t < -.03f || t > 1.03f || (rel - flat * t).magnitude > 3.6f) continue;
            float y = Mathf.Lerp(d.a.y, d.b.y, t);
            if (y < limit && y > best) best = y;
        }
        foreach (var br in bridges) {
            float dx = Mathf.Abs(p.x - br.x);
            if (Mathf.Abs(p.z - br.y) > 4.5f || dx > Deck + Ramp) continue;
            float h = BridgeH * Mathf.Clamp01((Deck + Ramp - dx) / Ramp);
            if (h < limit && h > best) best = h;
        }
        return best;
    }
    public static bool OnRoad(float x, float z, float margin) {
        var p = new Vector3(x, 0, z);
        foreach (var r in extraRoads) {
            var ab = r.b - r.a; var t = Mathf.Clamp01(Vector3.Dot(p - r.a, ab) / ab.sqrMagnitude);
            if ((p - r.a - ab * t).magnitude < r.half + margin) return true;
        }
        foreach (var br in bridges) if (Mathf.Abs(z - br.y) < 4.5f + margin && Mathf.Abs(x - br.x) < Deck + Ramp) return true;
        return false;
    }
    public static void Road(float x0, float z0, float x1, float z1, float width = 7) {
        Vector3 a = new Vector3(x0, 0, z0), b = new Vector3(x1, 0, z1), d = b - a;
        extraRoads.Add((a, b, width / 2));
        float y = -.09f + extraRoads.Count * .0002f; // tránh nhấp nháy chỗ hai đường đè nhau
        var rot = Quaternion.LookRotation(d);
        Box("Road", (a + b) / 2 + Vector3.up * y, new Vector3(width, .2f, d.magnitude), asphalt, null, false).transform.rotation = rot;
        for (float s = 6; s < d.magnitude - 4; s += 9)
            Box("Line", a + d.normalized * s + Vector3.up * .025f, new Vector3(.15f, .01f, 3), width < 6.4f ? Color.white : Color.yellow, null, false).transform.rotation = rot; // vàng: đường hai chiều
    }
    static void Roundabout(float x, float z) {
        Box("Road", new Vector3(x, -.08f, z), new Vector3(48, .1f, 48), asphalt, null, false, PrimitiveType.Cylinder);
        Box("Island", new Vector3(x, .05f, z), new Vector3(20, .1f, 20), new Color(.25f, .55f, .2f), null, false, PrimitiveType.Cylinder);
        Box("Building", new Vector3(x, 1.5f, z), new Vector3(5, 3, 5), new Color(.85f, .82f, .75f)); // tượng đài giữa đảo
        for (int i = 0; i < 12; i++) { // mũi chỉ chiều đi ngược kim đồng hồ
            var q = Quaternion.Euler(0, i * 30, 0);
            Text(">", new Vector3(x, .06f, z) + q * Vector3.forward * 17, .4f, Color.white).transform.rotation = Quaternion.Euler(90, i * 30 + 180, 0);
        }
        extraRoads.Add((new Vector3(x - .1f, 0, z), new Vector3(x + .1f, 0, z), 24));
        Sign(new Vector3(x + 30, 0, z + 6), "VÒNG\nXUYẾN", -90);
    }
    static void Bridge(Vector2 c) {
        var concrete = new Color(.6f, .6f, .62f);
        var pts = new[] { new Vector3(c.x - Deck - Ramp, 0, c.y), new Vector3(c.x - Deck, BridgeH, c.y),
                          new Vector3(c.x + Deck, BridgeH, c.y), new Vector3(c.x + Deck + Ramp, 0, c.y) };
        for (int i = 0; i < 3; i++) {
            var d = pts[i + 1] - pts[i]; var mid = (pts[i] + pts[i + 1]) / 2; var rot = Quaternion.LookRotation(d);
            Box("Deck", mid + Vector3.down * .18f, new Vector3(8.6f, .35f, d.magnitude), asphalt, null, false).transform.rotation = rot;
            foreach (var s in new[] { -4.3f, 4.3f }) // lan can, đụng vào bị tính va chạm
                Box("Building", mid + new Vector3(0, .5f, s), new Vector3(.3f, 1, d.magnitude), concrete).transform.rotation = rot;
        }
        foreach (var dx in new[] { -14f, 14f, -35f, 35f }) {
            float h = BridgeH * Mathf.Clamp01((Deck + Ramp - Mathf.Abs(dx)) / Ramp) - .35f;
            float px = Mathf.Abs(c.x + dx) < 10 ? 10.8f : c.x + dx; // không dựng trụ giữa đường
            Box("Building", new Vector3(px, h / 2, c.y), new Vector3(1.2f, h, 6), concrete);
        }
    }
    static void House(float x, float z, float yaw) {
        var rot = Quaternion.Euler(0, yaw, 0);
        var wall = Color.HSVToRGB(Random.Range(.08f, .16f), Random.Range(.15f, .45f), .95f);
        var roof = Random.value < .6f ? new Color(.65f, .22f, .15f) : new Color(.3f, .35f, .45f);
        var center = new Vector3(x, 0, z);
        Box("Building", center + Vector3.up * 1.6f, new Vector3(8, 3.2f, 6), wall).transform.rotation = rot;
        foreach (var s in new[] { -1f, 1f }) // mái dốc hai bên
            Box("Roof", center + Vector3.up * 4 + rot * new Vector3(0, 0, s * 1.6f), new Vector3(9, .2f, 3.9f), roof, null, false).transform.rotation = rot * Quaternion.Euler(s * 28, 0, 0);
        Box("Door", center + Vector3.up + rot * new Vector3(0, 0, 3.02f), new Vector3(1.2f, 2, .05f), new Color(.4f, .25f, .12f), null, false).transform.rotation = rot;
        foreach (var s in new[] { -2.5f, 2.5f })
            Box("Window", center + Vector3.up * 1.8f + rot * new Vector3(s, 0, 3.02f), new Vector3(1.4f, 1, .05f), new Color(.3f, .5f, .7f), null, false).transform.rotation = rot;
        var tree = center + rot * new Vector3(6, 0, 1);
        Box("Trunk", tree + Vector3.up, new Vector3(.3f, 1, .3f), new Color(.4f, .25f, .12f), null, false, PrimitiveType.Cylinder);
        Box("Leaf", tree + Vector3.up * 2.8f, Vector3.one * 2.4f, new Color(.15f, .5f, .18f), null, false, PrimitiveType.Sphere);
    }
    static void Expansion() {
        extraRoads.Clear();
        // Làng quê phía tây
        Road(-30, 200, -160, 200); Roundabout(-180, 200);
        Road(-180, 222, -180, 340); Road(-180, 178, -180, 60); Road(-202, 200, -320, 200);
        for (int i = 0; i < 6; i++) {
            float x = -55 - i * 18;
            House(x, 188, 0); House(x, 212, 180);
            House(-216 - i * 18, 188, 0); House(-216 - i * 18, 212, 180);
            float n = 232 + i * 17, s = 72 + i * 17;
            House(-192, n, 90); House(-168, n, -90); House(-192, s, 90); House(-168, s, -90);
        }
        // Cầu vượt qua quốc lộ
        Road(-183.5f, 340, -88, 340); Road(72, 340, 100, 340); Road(100, 340, 100, 365);
        // Cầu vượt qua cao tốc
        Road(3.5f, 365, 320, 365); Road(480, 365, 558, 365); Roundabout(580, 365);
        foreach (var br in bridges) Bridge(br);
    }
    public static void Build() {
        stops.Clear(); lamps.Clear();
        routes = new[] {
            new Route(new Vector3(1.8f,0,1.8f), new Vector3(1.8f,0,598.2f), new Vector3(398.2f,0,598.2f), new Vector3(398.2f,0,1.8f)),
            new Route(new Vector3(-1.8f,0,-1.8f), new Vector3(401.8f,0,-1.8f), new Vector3(401.8f,0,601.8f), new Vector3(-1.8f,0,601.8f)) };
        Box("Ground", new Vector3(200, -.52f, 300), new Vector3(1200, 1, 2200), new Color(.25f, .5f, .2f));
        var road = new Color(.18f, .18f, .2f);
        foreach (var z in new[] { 0f, 600f }) Box("Road", new Vector3(200, -.09f, z), new Vector3(419, .2f, 19), road, null, false);
        Box("Road", new Vector3(0, -.095f, 300), new Vector3(19, .2f, 619), road, null, false);
        Box("Road", new Vector3(400, -.095f, 300), new Vector3(19.2f, .2f, 619), road, null, false);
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
                Box("StopLine", stop + Vector3.Cross(Vector3.up, Vector3.right * d) * 2.7f + Vector3.up * .03f, new Vector3(.4f, .01f, 9), Color.white, null, false);
                var lp = new Vector3(stop.x, 0, z + (lane > z ? 10f : -10f));
                Box("Pole", lp + Vector3.up * 2, new Vector3(.2f, 4, .2f), Color.gray);
                lamps.Add(Box("Lamp", lp + Vector3.up * 4.3f, Vector3.one * .7f, Color.green, null, false, PrimitiveType.Sphere).GetComponent<Renderer>());
            }
        }
        Box("Road", new Vector3(0, -.092f, 200), new Vector3(60, .2f, 7), road, null, false);
        Box("Road", new Vector3(18, -.093f, 150), new Vector3(30, .2f, 4), new Color(.5f, .35f, .2f), null, false);
        for (int z = 80; z < 290; z += 40) foreach (var x in new[] { -30f, 45f }) Box("Field", new Vector3(x, -.02f, z), new Vector3(30, .02f, 30), new Color(.7f, .65f, .2f), null, false);
        foreach (var d in new[] { 1f, -1f }) {
            var stop = new Vector3(d * 1.8f, 0, 200 - d * 8); stops.Add((stop, Vector3.forward * d));
            Box("StopLine", stop + Vector3.Cross(Vector3.up, Vector3.forward * d) * 2.7f + Vector3.up * .03f, new Vector3(9, .01f, .4f), Color.white, null, false);
            Box("Pole", new Vector3(d * 10, 2, stop.z), new Vector3(.2f, 4, .2f), Color.gray);
            lamps.Add(Box("Lamp", new Vector3(d * 10, 4.3f, stop.z), Vector3.one * .7f, Color.green, null, false, PrimitiveType.Sphere).GetComponent<Renderer>());
        }
        // TRANG TRÍ ĐƯỜNG
        var sidewalk = new Color(.65f, .63f, .6f);
        var trunk = new Color(.4f, .25f, .12f);
        var leaf = new Color(.15f, .55f, .2f);
        foreach (var z in new[] { 0f, 600f }) {
            foreach (var s in new[] { -1f, 1f }) {
                Box("Sidewalk", new Vector3(200, -.05f, z + s * 10.4f), new Vector3(370, .2f, 1.8f), sidewalk, null, false);
                for (int x = 31; x < 385; x += 22) {
                    if (Mathf.Abs(x - 200) < 15) continue;
                    var p = new Vector3(x, 0, z + s * 10.7f);
                    Box("Trunk", p + Vector3.up, new Vector3(.3f, 1, .3f), trunk, null, false, PrimitiveType.Cylinder);
                    Box("Leaf", p + Vector3.up * 2.8f, Vector3.one * 2.2f, leaf, null, false, PrimitiveType.Sphere);
                }
            }
        }
        Expansion();
        RoadLanes.Build();
        Highway.Build();
        Scenery.Build();
        new GameObject("SaHinh").AddComponent<SaHinh>();
        new GameObject("RoadRules").AddComponent<RoadRules>();
        foreach (var rt in routes) {
            foreach (var st in stops) rt.Add(rt.stopS, st.pos, st.dir);
            foreach (var b in busStops) { rt.Get(rt.Project(b), out _, out var d); rt.Add(rt.busS, b, d); }
        }
        foreach (var b in busStops) Sign(b + new Vector3(0, 0, b.z > 300 ? -12 : 12), "BUS", 90);
        Sign(new Vector3(11, 0, 70), "60", 0); Sign(new Vector3(11, 0, 305), "80", 0); Sign(new Vector3(30, 0, 589), "50", 90);
        Sign(new Vector3(389, 0, 535), "80", 180); Sign(new Vector3(411, 0, 305), "80", 0);
        Sign(new Vector3(370, 0, 11), "40", -90);
        Sign(new Vector3(130, 0, 589), "CẤM\nDỪNG", 90); Sign(new Vector3(260, 0, 11), "CẤM\nĐỖ", -90);
    }
}