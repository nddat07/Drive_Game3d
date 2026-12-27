using System.Collections.Generic;
using UnityEngine;

// Cao tốc trên cao (x = 480): cầu cạn có trụ, 2 làn mỗi chiều, lối lên/xuống, biển báo, mũi tên, xe chạy
public class Highway : MonoBehaviour {
    public const float X = 480, H = 8, Half = 8.5f, ZMin = -700, ZMax = 1300; // dài 2 km
    // lối lên/xuống: A -> B -> C theo chiều xe chạy
    public static readonly List<(Vector3 a, Vector3 b)> decks = new List<(Vector3, Vector3)>();
    static readonly Color asphalt = new Color(.16f, .16f, .18f), concrete = new Color(.68f, .68f, .66f),
        green = new Color(.05f, .4f, .22f), yellow = new Color(1f, .8f, .1f);

    static GameObject Box(string n, Vector3 p, Vector3 s, Color c, bool solid = false) => WorldBuilder.Box(n, p, s, c, null, solid);
    static void Strip(string n, Vector3 a, Vector3 b, float w, float t, Color c, bool solid = false)
        => Box(n, (a + b) / 2, new Vector3(w, t, Vector3.Distance(a, b)), c, solid).transform.rotation = Quaternion.LookRotation(b - a);
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Mũi tên sơn trên mặt đường, chỉ theo hướng dir
    public static void Arrow(Vector3 p, Vector3 dir) {
        var f = dir.normalized; var r = Vector3.Cross(Vector3.up, f).normalized;
        p += Vector3.up * .05f;
        Strip("Mark", p - f * 2.2f, p + f * .8f, .3f, .02f, Color.white);
        Strip("Mark", p + f * 2.2f, p + f * .4f + r * .9f, .3f, .02f, Color.white);
        Strip("Mark", p + f * 2.2f, p + f * .4f - r * .9f, .3f, .02f, Color.white);
    }
    // Biển chỉ dẫn lớn; yaw = hướng người lái đang đi
    static void Board(Vector3 p, string s, float yaw, Color bg, float height = 4) {
        var q = Quaternion.Euler(0, yaw, 0);
        var side = q * Vector3.right * 2.4f;
        foreach (var k in new[] { -1f, 1f }) Box("Pole", p + side * k + Vector3.up * height / 2, V(.2f, height, .2f), Color.gray, true);
        var c = p + Vector3.up * (height + .9f);
        Box("Plate", c, V(6, 2.2f, .12f), bg).transform.rotation = q;
        WorldBuilder.Text(s, c - q * Vector3.forward * .1f, .085f, Color.white, null, yaw);
    }

    public static void Build() {
        decks.Clear();
        // ----- Cầu chính -----
        for (float z = ZMin; z < ZMax; z += 30) {
            float m = z + 15;
            Box("Deck", V(X, H - .25f, m), V(Half * 2, .45f, 30), asphalt);
            Box("Girder", V(X, H - .9f, m), V(10, .9f, 30), concrete);
            if (Mathf.Abs(z - 365) > 10) { // chừa đường chui bên dưới
                Box("Building", V(X, (H - 1.9f) / 2, z), V(2.4f, H - 1.9f, 2), concrete, true); // trụ
                Box("Building", V(X, H - 1.6f, z), V(13, .6f, 2.4f), concrete, true); // xà mũ
            }
        }
        // Lan can, hở ra ở chỗ nhập và tách làn
        for (float z = ZMin; z < ZMax; z += 2.5f) {
            float m = z + 1.25f;
            bool gapE = m > 190 && m < 227 || m > 508 && m < 545, gapW = m > 168 && m < 205 || m > 415 && m < 452;
            if (!gapE) Box("Building", V(X + Half, H + .5f, m), V(.3f, 1, 2.5f), concrete, true);
            if (!gapW) Box("Building", V(X - Half, H + .5f, m), V(.3f, 1, 2.5f), concrete, true);
        }
        foreach (var z in new[] { ZMin, ZMax }) Box("Building", V(X, H + .5f, z), V(Half * 2, 1, .4f), concrete, true);
        // Dải phân cách giữa, chừa hai đầu tuyến để quay đầu
        Box("Building", V(X, H + .45f, (ZMin + ZMax) / 2), V(.5f, .9f, ZMax - ZMin - 60), concrete, true);

        // Vạch làn
        float len = ZMax - ZMin - 20, mid = (ZMin + ZMax) / 2;
        foreach (var s in new[] { -1f, 1f }) {
            Box("Mark", V(X + s * .7f, H + .01f, mid), V(.18f, .02f, len), yellow);
            Box("Mark", V(X + s * 7.6f, H + .01f, mid), V(.18f, .02f, len), Color.white);
            for (float z = ZMin + 12; z < ZMax - 10; z += 12) Box("Mark", V(X + s * 4.1f, H + .01f, z), V(.15f, .02f, 6), Color.white);
            for (float z = ZMin + 90; z < ZMax - 60; z += 90) foreach (var lane in new[] { 2.4f, 5.9f })
                Arrow(V(X + s * lane, H, z), Vector3.forward * s); // phía đông đi bắc, phía tây đi nam
        }

        // ----- Lối lên / xuống (A, B, C theo chiều chạy) -----
        Ramp(V(510, 0, 420), V(492, H, 505), V(485, H, 545), 1, true);   // lên, hướng bắc
        Ramp(V(485, H, 190), V(492, H, 230), V(510, 0, 315), -1, false); // xuống, hướng bắc
        Ramp(V(455, 0, 540), V(468, H, 455), V(475, H, 415), -1, true);  // lên, hướng nam
        Ramp(V(475, H, 205), V(468, H, 165), V(455, 0, 80), 1, false);   // xuống, hướng nam

        // Đường nối mặt đất
        WorldBuilder.Road(580, 389, 510, 420); WorldBuilder.Road(510, 315, 580, 341);
        WorldBuilder.Road(403.5f, 590, 455, 540); WorldBuilder.Road(455, 80, 403.5f, 40);

        // ----- Biển báo -----
        Board(V(548, 0, 411), "CAO TỐC ↑\nHƯỚNG BẮC", -66, green);
        Board(V(542, 0, 397), "CẤM XE MÁY\nTỐI ĐA 120 - TỐI THIỂU 60", -66, new Color(.7f, .1f, .08f), 2.5f);
        Board(V(422, 0, 584), "CAO TỐC ↑\nHƯỚNG NAM", 134, green);
        Board(V(436, 0, 567), "CẤM XE MÁY\nTỐI ĐA 120 - TỐI THIỂU 60", 134, new Color(.7f, .1f, .08f), 2.5f);
        Board(V(X + 4.2f, H, 90), "LỐI RA 100 m\nVÒNG XUYẾN ↗", 0, green);
        Board(V(X - 4.2f, H, 310), "LỐI RA 100 m\nQUỐC LỘ ↘", 180, green);
        Board(V(X + 4.2f, H, 620), "ĐI THẲNG ↑\nHƯỚNG BẮC", 0, green);
        Board(V(X - 4.2f, H, 100), "ĐI THẲNG ↑\nHƯỚNG NAM", 180, green);

        new GameObject("Highway").AddComponent<Highway>();
    }

    static void Ramp(Vector3 a, Vector3 b, Vector3 c, float outer, bool up) {
        var pts = new[] { a, b, c };
        for (int i = 0; i < 2; i++) {
            Vector3 p = pts[i], q = pts[i + 1];
            decks.Add((p, q));
            var right = Vector3.Cross(Vector3.up, q - p).normalized;
            Strip("Deck", p + Vector3.down * .22f, q + Vector3.down * .22f, 7, .42f, asphalt);
            bool merge = Mathf.Abs(p.y - q.y) < .1f; // đoạn nhập/tách làn: chỉ rào phía ngoài
            var edge = right.x > 0 ? 1f : -1f;
            float outside = a.x + c.x > 2 * X ? 1 : -1; // phía đông: rào phía đông, phía tây: rào phía tây
            foreach (var s in new[] { -1f, 1f }) {
                if (merge && s * edge != outside) continue;
                var o = right * s * 3.5f + Vector3.up * .5f;
                Strip("Building", p + o, q + o, .3f, 1, concrete, true);
            }
            // hàng cột chống dưới dốc và đoạn nhập làn, khoảng trống giữa các cột để đi qua được
            int n = Mathf.CeilToInt(Vector3.Distance(p, q) / 15);
            for (int k = 0; k < n; k++) {
                var m = Vector3.Lerp(p, q, (k + .5f) / n);
                if (m.y < 2) continue; // chỗ quá thấp không cần cột
                Box("Building", V(m.x, (m.y - .45f) / 2, m.z), V(1.2f, m.y - .45f, 1.2f), concrete, true);
                Strip("Cap", m - right * 3 + Vector3.down * .65f, m + right * 3 + Vector3.down * .65f, 1.2f, .45f, concrete);
            }
            if (!merge) {
                foreach (var t in new[] { .2f, .5f, .8f }) Arrow(Vector3.Lerp(p, q, t), q - p);
            }
            foreach (var s in new[] { -3f, 3f }) Strip("Mark", p + right * s + Vector3.up * .02f, q + right * s + Vector3.up * .02f, .15f, .02f, Color.white);
        }
    }

    // ----- Xe chạy trên cao tốc: ô tô, xe tải; lâu lâu có 1 xe máy vi phạm -----
    class Car { public Transform t; public float x, dir, speed, v; }
    readonly List<Car> cars = new List<Car>();
    Car bike; float nextBike = 20;

    void Start() {
        var lanes = new[] { 2.4f, 5.9f, -2.4f, -5.9f };
        for (int i = 0; i < 36; i++) {
            float lane = lanes[i % 4];
            bool truck = i % 4 == 1 || i % 4 == 3 && i % 8 == 3; // xe tải đi làn phải
            var car = Make(truck ? 2 : 1, lane, truck ? Random.Range(17f, 22f) : Random.Range(23f, 30f));
            car.t.position = V(X + lane, H, ZMin + 30 + (i / 4) * 215 + (i % 4) * 45);
            cars.Add(car);
        }
    }
    Car Make(int kind, float lane, float speed) {
        var g = new GameObject("Building"); // đụng vào tính va chạm
        g.transform.SetParent(transform, false);
        g.AddComponent<Rigidbody>().isKinematic = true;
        var size = kind == 0 ? V(.7f, 1.4f, 2) : kind == 1 ? V(1.8f, 1.4f, 4.3f) : V(2.3f, 3, 8);
        var col = g.AddComponent<BoxCollider>(); col.size = size; col.center = Vector3.up * size.y / 2;
        System.Action<Vector3, Vector3, Color> part = (p, s, c) => WorldBuilder.Box("Part", p, s, c, g.transform, false);
        var paint = Color.HSVToRGB(Random.value, .7f, .85f);
        if (kind == 0) { // xe máy và người lái
            part(V(0, .55f, 0), V(.35f, .45f, 1.6f), Color.red);
            part(V(0, 1.15f, -.1f), V(.5f, .7f, .35f), new Color(.15f, .2f, .5f));
            part(V(0, 1.65f, -.05f), V(.34f, .32f, .34f), yellow);
        } else if (kind == 1) {
            part(V(0, .65f, 0), V(1.8f, .65f, 4.3f), paint);
            part(V(0, 1.2f, -.25f), V(1.65f, .55f, 2.1f), paint);
        } else {
            part(V(0, 1.35f, 3), V(2.3f, 2.1f, 2), paint);
            part(V(0, 1.85f, -1), V(2.3f, 2.5f, 5.8f), new Color(.85f, .85f, .82f));
        }
        if (kind > 0) foreach (var wz in new[] { -size.z * .32f, size.z * .32f }) part(V(0, .3f, wz), V(size.x + .1f, .6f, .65f), Color.black);
        var dir = Mathf.Sign(lane);
        g.transform.rotation = Quaternion.LookRotation(Vector3.forward * dir);
        return new Car { t = g.transform, x = X + lane, dir = dir, speed = speed, v = speed };
    }

    void Update() {
        if (Game.I == null || Game.I.menu || Time.timeScale == 0) return;
        if (bike == null && Time.time > nextBike) {
            bike = Make(0, 5.9f, 14);
            bike.t.position = V(bike.x, H, ZMin + 12);
            cars.Add(bike);
        }
        var p = Game.I.player.transform.position;
        foreach (var c in cars) {
            // giữ khoảng cách với xe phía trước cùng làn (kể cả xe người chơi)
            float gap = 999;
            foreach (var o in cars)
                if (o != c && Mathf.Abs(o.x - c.x) < 1) { float d = (o.t.position.z - c.t.position.z) * c.dir; if (d > 0 && d < gap) gap = d; }
            if (p.y > 6 && Mathf.Abs(p.x - c.x) < 2) { float d = (p.z - c.t.position.z) * c.dir; if (d > 0 && d < gap) gap = d; }
            float target = Mathf.Min(c.speed, Mathf.Max(0, gap - 10) * .7f);
            c.v = Mathf.MoveTowards(c.v, target, 9 * Time.deltaTime);
            var pos = c.t.position + Vector3.forward * c.dir * c.v * Time.deltaTime;
            if (pos.z > ZMax - 8) pos.z = ZMin + 8;
            if (pos.z < ZMin + 8) pos.z = ZMax - 8;
            c.t.position = pos;
        }
        if (bike != null && bike.t.position.z > ZMax - 60) { // xe máy biến mất, lâu sau mới có xe khác
            cars.Remove(bike); Destroy(bike.t.gameObject); bike = null;
            nextBike = Time.time + Random.Range(60f, 120f);
        }
    }
}
