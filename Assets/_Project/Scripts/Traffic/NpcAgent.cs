using UnityEngine;
public class NpcAgent : MonoBehaviour {
    public enum Kind { Car, Motorbike, Truck, Bus, Pedestrian, Dog, Cat, Buffalo, Cow, SideMoto, SideCar }
    public Kind kind; public Vector3 size, velocity;
    Route route; int r; float s, speed, lat, wait, cooldown, moved; bool cross, cut; Vector3 home, dir;
    static readonly Vector3[] sizes = { new Vector3(1.8f,1.5f,4.5f), new Vector3(.7f,1.1f,1.9f), new Vector3(2.4f,3,7.5f), new Vector3(2.5f,3.2f,10.5f), new Vector3(.5f,1.7f,.3f), new Vector3(.3f,.55f,.8f), new Vector3(.2f,.25f,.45f), new Vector3(.8f,1.4f,2.3f), new Vector3(.7f,1.3f,2), new Vector3(.7f,1.1f,1.9f), new Vector3(1.8f,1.5f,4.5f) };
    static readonly float[] walk = { 1.4f, 3.5f, 3, 1.2f, 1.2f, 7, 6 };
    static NpcAgent Make(Kind k) {
        var pf = Resources.Load<GameObject>("PF_" + k);
        var n = (pf ? Instantiate(pf) : Build(k)).GetComponent<NpcAgent>();
        Game.I.agents.Add(n); return n;
    }
    // Gắn ngẫu nhiên một model trong Resources/Npc/<name> vào parent; byHeight: co theo chiều cao, ngược lại theo chiều dài
    public static bool AddModel(string name, Transform parent, float target, bool byHeight, float bottom) {
        var list = Resources.LoadAll<GameObject>("Npc/" + name); // mọi prefab trong thư mục
        if (list.Length == 0) return false;
        var chosen = list[Random.Range(0, list.Length)];
        if (name == "Player") { // xe đã chọn trong hồ sơ
            chosen = list[0];
            foreach (var x in list) if (x.name == PlayerPrefs.GetString("car")) chosen = x;
        }
        var m = Instantiate(chosen);
        var rs = m.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) { Destroy(m); return false; }
        foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (var rb in m.GetComponentsInChildren<Rigidbody>()) Destroy(rb);
        Bounds Measure() { var x = rs[0].bounds; foreach (var rd in rs) x.Encapsulate(rd.bounds); return x; }
        var b = Measure();
        m.transform.localScale *= target / (byHeight ? b.size.y : b.size.z);
        b = Measure();
        var want = parent.position + Vector3.up * bottom;
        m.transform.position += new Vector3(want.x - b.center.x, want.y - b.min.y, want.z - b.center.z);
        m.transform.SetParent(parent, true);
        return true;
    }
    public static GameObject Build(Kind k) {
        var a = new GameObject(k.ToString()).AddComponent<NpcAgent>();
        a.kind = k; a.size = sizes[(int)k];
        var box = WorldBuilder.Box("Body", Vector3.up * a.size.y / 2, a.size, Color.HSVToRGB((int)k / 11f, .7f, .9f), a.transform);
        bool living = k >= Kind.Pedestrian && k <= Kind.Cow;
        if (AddModel(k.ToString(), a.transform, living ? a.size.y : a.size.z, living, 0))
            box.GetComponent<Renderer>().enabled = false; // ẩn khối, giữ va chạm
        a.gameObject.AddComponent<Rigidbody>().isKinematic = true;
        return a.gameObject;
    }
    public static void Vehicle(Kind k, int r, float s, float lat) { var a = Make(k); a.r = r; a.route = WorldBuilder.routes[r]; a.s = s; a.lat = lat; a.Place(); }
    public static void Walker(Kind k, Vector3 home, Vector3 dir) { var a = Make(k); a.home = home; a.dir = dir; a.transform.SetPositionAndRotation(home, Quaternion.LookRotation(dir)); }
    void Place() { route.Get(s, out var p, out var d); transform.SetPositionAndRotation(p + Vector3.Cross(Vector3.up, d) * lat, Quaternion.LookRotation(d)); velocity = d * speed; }
    void FixedUpdate() { if (route == null) Walk(); else Drive(); }
    void Walk() {
        var pc = Game.I.player; float v = pc.rb.velocity.magnitude; cooldown -= Time.fixedDeltaTime;
        if (Game.I.mode != Mode.Free && !cross && cooldown <= 0 && v > 3) {
            var q = pc.transform.InverseTransformPoint(home);
            float min = v + v * v / 16; // đủ để phản ứng 1s và phanh 8 m/s²
            if (q.z > min && q.z < min + 8 && Mathf.Abs(q.x) < 16) { cross = true; Game.I.Hazard(); }
        }
        velocity = cross ? dir * walk[kind - Kind.Pedestrian] : Vector3.zero;
        transform.position += velocity * Time.fixedDeltaTime; moved += velocity.magnitude * Time.fixedDeltaTime;
        if (moved >= (kind >= Kind.SideMoto ? 28 : 22)) { home = transform.position; dir = -dir; transform.rotation = Quaternion.LookRotation(dir); cross = false; moved = 0; cooldown = 20; }
    }
    void Drive() {
        float dt = Time.fixedDeltaTime, gap = 999, leadV = 0;
        var pc = Game.I.player;
        void Check(Vector3 pos, Vector3 vel, Vector3 os) {
            var now = transform.InverseTransformPoint(pos); var next = transform.InverseTransformPoint(pos + vel);
            float w = (size.x + os.x) / 2 + .4f;
            if (now.z <= 0 || (Mathf.Abs(now.x) > w && Mathf.Abs(next.x) > w)) return;
            float g = now.z - (size.z + os.z) / 2;
            if (g < gap) { gap = g; leadV = Mathf.Max(0, Vector3.Dot(vel, transform.forward)); }
        }
        foreach (var a in Game.I.agents) if (a != this) Check(a.transform.position, a.velocity, a.size);
        Check(pc.transform.position, pc.rb.velocity, new Vector3(1.8f, 1.5f, 4.5f));
        void StopAt(float d) { if (d + 2 < gap) { gap = d + 2; leadV = 0; } }
        int light = WorldBuilder.Light();
        foreach (var at in route.stopS) {
            float dist = Mathf.Repeat(at - s, route.length) - size.z / 2;
            if (light != 0 && dist > -1 && dist < 60 && (light == 2 || dist > speed * speed / 8)) StopAt(dist);
        }
        if (kind == Kind.Bus) {
            cooldown -= dt;
            foreach (var at in route.busS) {
                float dist = Mathf.Repeat(at - s, route.length);
                if (cooldown <= 0 && dist < 50) { StopAt(dist); if (speed < .3f && dist < 4) { wait = 6; cooldown = 15; } }
            }
        }
        if (kind == Kind.Motorbike && r == 0) { // xe máy tạt đầu
            var q = pc.transform.InverseTransformPoint(transform.position);
            if (!cut && q.z > 8 && q.z < 22 && Mathf.Abs(q.x) < 4 && pc.rb.velocity.magnitude > 5) { cut = true; Game.I.Hazard(); }
            if (cut) lat = Mathf.MoveTowards(lat, 0, 2 * dt);
        }
        float v0 = WorldBuilder.Zone(transform.position).limit / 3.6f * (kind == Kind.Truck || kind == Kind.Bus ? .8f : .95f);
        float want = 2 + Mathf.Max(0, speed * 1.6f + speed * (speed - leadV) / 4.9f);
        float acc = Mathf.Clamp(2 * (1 - Mathf.Pow(speed / v0, 4) - Mathf.Pow(want / Mathf.Max(gap, .1f), 2)), -9, 2);
        speed = Mathf.Max(0, speed + acc * dt);
        wait -= dt; if (wait > 0 || gap < .5f) speed = 0;
        s += speed * dt; Place();
    }
}