using UnityEngine;

// Chấm lỗi đi ngược chiều và nhường đường ở đường mới (Luật 36/2024/QH15, Nghị định 168/2024/NĐ-CP).
// Điểm trừ trong game là quy ước; chế độ "Lái tự do" chỉ cảnh báo.
public class RoadRules : MonoBehaviour {
    static readonly Vector3[] centers = { new Vector3(-180, 0, 200), new Vector3(580, 0, 365) };
    const float Ring = 24, CarRadius = 16, CarSpeed = 5;
    class Car { public Transform t; public Vector3 c; public float angle; }
    readonly Car[] cars = new Car[4];
    readonly float[] timer = new float[8]; // thời gian đang vi phạm của từng lỗi
    readonly float[] lastDist = { 999, 999 };
    bool wasOutside, wasMain; string message = ""; float until;

    void Start() {
        for (int i = 0; i < cars.Length; i++) {
            var g = new GameObject("Building"); // tên này để đụng vào tính va chạm
            g.transform.SetParent(transform, false);
            g.AddComponent<Rigidbody>().isKinematic = true;
            g.AddComponent<BoxCollider>().size = new Vector3(1.8f, 1.4f, 4);
            var color = i % 2 == 0 ? new Color(.1f, .4f, .9f) : new Color(.95f, .75f, .1f);
            WorldBuilder.Box("Part", Vector3.zero, new Vector3(1.8f, .7f, 4), color, g.transform, false);
            WorldBuilder.Box("Part", new Vector3(0, .6f, -.3f), new Vector3(1.6f, .55f, 2), color, g.transform, false);
            cars[i] = new Car { t = g.transform, c = centers[i / 2], angle = (i % 2) * 180 };
            Place(cars[i]);
        }
    }
    // góc tăng dần = chạy ngược kim đồng hồ quanh đảo
    static Vector3 Dir(float a) => new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad));
    static float Angle(Vector3 v) => Mathf.Atan2(v.z, v.x) * Mathf.Rad2Deg;
    static void Place(Car c) {
        c.t.position = c.c + Dir(c.angle) * CarRadius + Vector3.up * .7f;
        c.t.rotation = Quaternion.LookRotation(Dir(c.angle + 90));
    }

    void Violate(int points, string why, bool fail = false) {
        message = why; until = Time.time + 5;
        Game.I.Penalty(points, why, fail);
    }
    void Sustain(int i, bool bad, int points, string why, bool fail = false, float delay = 1.5f) {
        if (!bad) { timer[i] = 0; return; }
        if (timer[i] < 0) return; // đã trừ, chờ xe sửa lại
        timer[i] += Time.deltaTime;
        if (timer[i] > delay) { Violate(points, why, fail); timer[i] = -1; }
    }

    int lane, hwLane, segment = -1; // làn đang đi và đoạn đường đang xét
    static readonly Vector3[] ring = { new Vector3(0, 0, 0), new Vector3(400, 0, 0), new Vector3(400, 0, 0), new Vector3(400, 0, 600),
                                       new Vector3(0, 0, 600), new Vector3(400, 0, 600), new Vector3(0, 0, 0), new Vector3(0, 0, 600) };
    static readonly Vector3[] junctions = { new Vector3(0, 0, 200), new Vector3(0, 0, 365), new Vector3(400, 0, 40), new Vector3(400, 0, 590) };

    // Đổi làn (vạch trắng đứt) phải bật xi nhan đúng bên. old/now: 1 = làn trái, 2 = làn phải
    int Change(int old, float u, float line, CarEffects lights, int points, string fine) {
        int now = u < line - .4f ? 1 : u > line + .4f ? 2 : old;
        if (old != 0 && now != old && !(now > old ? lights.right : lights.left))
            Violate(points, "Chuyển làn không xi nhan " + (now > old ? "phải" : "trái") + " " + fine);
        return now;
    }

    // Vòng đường chính: vạch vàng đôi ở giữa, trắng đứt ở 3,5 m, trắng liền ở 7 m (làn xe máy)
    void RingRules(Vector3 pos, Vector3 forward, bool moving, bool high, CarEffects lights) {
        bool touch = false, wrong = false, moto = false; int found = -1; float u = 0;
        foreach (var j in junctions) if ((pos - j).magnitude < 16) { segment = -1; lane = 0; return; } // chỗ rẽ
        for (int i = 0; i < 4 && !high; i++) {
            var a = ring[i * 2]; var ab = ring[i * 2 + 1] - a; float len = ab.magnitude; var d = ab / len;
            float along = Vector3.Dot(pos - a, d), lat = Vector3.Dot(pos - a, Vector3.Cross(Vector3.up, d)), heading = Vector3.Dot(forward, d);
            if (along < 14 || along > len - 14 || Mathf.Abs(lat) > 9.5f || Mathf.Abs(heading) < .7f) continue;
            found = i; u = lat * Mathf.Sign(heading); // u > 0: bên phải tim đường theo chiều đang đi
        }
        if (found != segment) { segment = found; lane = 0; }
        if (found >= 0 && moving) {
            wrong = u < 0; moto = u > 7;
            touch = !wrong && !moto && (u < 1 || u > 6.1f);
            lane = Change(lane, u, 3.5f, lights, 5, "(phạt 600.000VND - 800.000VND)");
        }
        Sustain(4, touch, 5, "Đè vạch liền (phạt 400.000VND - 600.000VND)", false, .7f);
        Sustain(5, wrong, 10, "Vượt vạch vàng đôi, đi sang chiều ngược lại (phạt 4.000.000VND - 6.000.000VND, trừ 2 điểm GPLX)", false, .5f);
        Sustain(6, moto, 10, "Ô tô đi vào làn xe máy (phạt 4.000.000VND - 6.000.000VND, trừ 2 điểm GPLX)");
    }

    // Rẽ tại ngã ba, ngã tư phải xi nhan đúng bên. Đi theo đường cong thì không tính
    static readonly Vector3[] turns = { new Vector3(0, 0, 200), new Vector3(0, 0, 365), new Vector3(100, 0, 365), new Vector3(400, 0, 40), new Vector3(400, 0, 590) };
    float entryYaw; bool sawLeft, sawRight, turned;
    void TurnRules(Vector3 pos, float yaw, bool high, CarEffects lights) {
        bool inside = false;
        foreach (var j in turns) if (!high && (pos - j).magnitude < 22) inside = true;
        if (!inside) { entryYaw = yaw; sawLeft = lights.left; sawRight = lights.right; turned = false; return; }
        float delta = Mathf.DeltaAngle(entryYaw, yaw); // dương: rẽ phải, âm: rẽ trái
        if (Mathf.Abs(delta) < 25) { sawLeft |= lights.left; sawRight |= lights.right; }
        else { sawLeft |= lights.left && delta < 0; sawRight |= lights.right && delta > 0; }
        if (turned || Mathf.Abs(delta) < 55) return;
        turned = true;
        if (!(delta > 0 ? sawRight : sawLeft))
            Violate(5, "Rẽ " + (delta > 0 ? "phải" : "trái") + " không xi nhan (phạt 800.000VND - 1.000.000VND)");
    }

    void Update() {
        var g = Game.I; if (g == null || g.menu || Time.timeScale == 0) return;
        var p = g.player; var pos = p.transform.position; pos.y = 0;
        var vel = p.rb.velocity; vel.y = 0;
        bool moving = vel.magnitude > 1.5f, high = p.transform.position.y > 2;
        var move = vel.normalized;
        var lights = p.GetComponent<CarEffects>();

        foreach (var c in cars) { // xe trong vòng xuyến, dừng nếu xe người chơi chắn ngay trước
            var to = pos - c.t.position; to.y = 0;
            if (to.magnitude < 7 && Vector3.Dot(to.normalized, c.t.forward) > .7f) continue;
            c.angle = Mathf.Repeat(c.angle + CarSpeed / CarRadius * Mathf.Rad2Deg * Time.deltaTime, 360);
            Place(c);
        }

        bool ringWrong = false;
        for (int i = 0; i < centers.Length; i++) {
            var r = pos - centers[i]; float d = r.magnitude;
            if (d < Ring && d > 9 && moving && r.x * move.z - r.z * move.x < -.5f * d) ringWrong = true;
            if (lastDist[i] >= Ring && lastDist[i] < 999 && d < Ring) { // vào vòng xuyến
                foreach (var c in cars) {
                    float gap = Mathf.Repeat(Angle(r) - c.angle, 360); // xe đang đến từ bên trái
                    if (c.c == centers[i] && gap > 3 && gap * Mathf.Deg2Rad * CarRadius < CarSpeed * 3) {
                        Violate(10, "Không nhường xe đến từ bên trái tại vòng xuyến (phạt 4.000.000VND - 6.000.000VND)"); break;
                    }
                }
            }
            if (lastDist[i] < Ring && d >= Ring && !lights.right) Violate(5, "Ra khỏi vòng xuyến không xi nhan phải");
            lastDist[i] = d;
        }
        Sustain(0, ringWrong, 20, "Đi ngược chiều vòng xuyến (phạt 18.000.000VND - 20.000.000VND, trừ 4 điểm GPLX)", true);

        // Cao tốc trên cao: nửa phía đông đi hướng bắc, nửa phía tây đi hướng nam
        float side = pos.x - Highway.X, y = p.transform.position.y;
        bool highway = y > 6 && Mathf.Abs(side) < Highway.Half && Mathf.Abs(side) > 1 && pos.z > Highway.ZMin + 50 && pos.z < Highway.ZMax - 50;
        Sustain(1, highway && moving && side * move.z < -.7f * Mathf.Abs(side), 50, "Đi ngược chiều trên cao tốc (phạt 30.000.000VND - 40.000.000VND, trừ 10 điểm GPLX)", true);
        // Qua mép cầu chính: nhập làn cần xi nhan trái, tách làn cần xi nhan phải
        bool onMain = y > 6 && Mathf.Abs(side) < Highway.Half;
        if (y > 6 && Mathf.Abs(side) < 14) {
            if (onMain && wasOutside && !lights.left) Violate(5, "Nhập làn cao tốc không xi nhan trái");
            if (!onMain && wasMain && !lights.right) Violate(5, "Ra khỏi cao tốc không xi nhan phải");
        }
        wasOutside = y > 6 && !onMain; wasMain = onMain;

        RingRules(pos, p.transform.forward, moving, high, lights);
        TurnRules(pos, p.transform.eulerAngles.y, high, lights);
        // Cao tốc: vạch trắng đứt chia 2 làn mỗi chiều
        if (highway && moving) hwLane = Change(hwLane, side * Mathf.Sign(move.z), 4.1f, lights, 10, "trên cao tốc (phạt 4.000.000VND - 6.000.000VND, trừ 2 điểm GPLX)");
        else if (!highway) hwLane = 0;

        bool oneWay = false, wrongLane = false;
        foreach (var road in WorldBuilder.extraRoads) {
            var ab = road.b - road.a; float len = ab.magnitude; if (road.half > 5 || len < 1) continue;
            var dir = ab / len; var rel = pos - road.a;
            float along = Vector3.Dot(rel, dir), lat = Vector3.Cross(dir, rel).y;
            if (high || along < 10 || along > len - 10 || Mathf.Abs(lat) > road.half) continue;
            float heading = Vector3.Dot(move, dir);
            if (road.half < 3.2f) { // đường nhánh một chiều, hướng từ a đến b
                if (moving && heading < -.7f) oneWay = true;
            } else if (moving && Mathf.Abs(heading) > .8f && lat * Mathf.Sign(heading) < -.6f) wrongLane = true; // lat âm = bên trái
        }

        // Lối lên / xuống cao tốc là đường một chiều
        bool wrongRamp = false;
        foreach (var d in Highway.decks) {
            var ab = d.b - d.a; ab.y = 0; var rel = pos - d.a; rel.y = 0;
            float t = Vector3.Dot(rel, ab) / ab.sqrMagnitude;
            if (!onMain && t > .05f && t < .95f && (rel - ab * t).magnitude < 3.5f && Mathf.Abs(y - .6f - Mathf.Lerp(d.a.y, d.b.y, t)) < 2
                && moving && Vector3.Dot(move, ab.normalized) < -.7f) wrongRamp = true;
        }
        Sustain(2, wrongRamp || oneWay, 20, "Đi ngược chiều đường một chiều (phạt 18.000.000VND - 20.000.000VND, trừ 4 điểm GPLX)", true);
        Sustain(3, wrongLane, 5, "Đi bên trái vạch vàng quá lâu, phải đi bên phải (phạt 4.000.000VND - 6.000.000VND)", false, 8); // vạch vàng đứt: được vượt tạm
    }

    void OnGUI() {
        if (Game.I.menu || Time.timeScale == 0 || Time.time > until) return;
        GUI.color = Color.red;
        float w = Mathf.Min(1100, Screen.width - 20);
        var style = new GUIStyle(GUI.skin.box) { wordWrap = true, fontSize = 20 };
        GUI.Box(new Rect((Screen.width - w) / 2, 62, w, 56), message, style);
        GUI.color = Color.white;
    }
}