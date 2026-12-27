using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Sa hình hạng B, chấm theo Thông tư 12/2025/TT-BCA (mô phỏng rút gọn). Phím: T thi, B dây an toàn, Z/X xi nhan trái/phải, H đèn khẩn cấp
public class SaHinh : MonoBehaviour {
    class Line { public Vector3 a, b; }
    readonly List<Line> lines = new List<Line>();
    static readonly string[] names = { "Xuất phát", "Nhường người đi bộ", "Dừng và khởi hành ngang dốc", "Vệt bánh xe, đường vuông góc",
        "Ngã tư có đèn", "Đường vòng quanh co", "Ghép xe dọc", "Ghép xe ngang", "Đường sắt", "Thay đổi số", "Kết thúc" };
    bool running, belt, stopped, up, warned, failed;
    int step, score; float time, stepTime, touch, hold, back, light = -1, danger = -1, overSpeed;
    bool braked, flashed; string note = "";
    Renderer lamp;
    // trạng thái đèn lấy từ xe
    CarEffects Lights => Game.I.player.GetComponent<CarEffects>();
    bool left { get => Lights.left; set => Lights.left = value; }
    bool right { get => Lights.right; set => Lights.right = value; }
    bool hazard { get => Lights.hazard; set => Lights.hazard = value; }
    bool shortStop, gearUp, speedUp, late;
    int dangerStep;

    void Start() {
        Box(225, -.015f, 462, 306, .02f, 156, new Color(.27f, .27f, .29f));
        // Bài 1, 2, 3
        Mark(90, 400, "XUẤT PHÁT"); Mark(120, 400, "BÀI 2");
        for (int i = -3; i <= 3; i++) Box(123, .01f, 400 + i, 3, .01f, .5f, Color.white);
        Box(143, .005f, 400, 22, .01f, 6, new Color(.55f, .4f, .3f)); Mark(150, 400, "BÀI 3 - DỐC");
        // Bài 4: vệt bánh bên phải và đường vuông góc
        Box(183, .02f, 399.2f, 10, .01f, .6f, Color.yellow);
        Path(new Vector2(172, 397.2f), new Vector2(214.8f, 397.2f), new Vector2(214.8f, 415.2f), new Vector2(230, 415.2f));
        Path(new Vector2(172, 402.8f), new Vector2(209.2f, 402.8f), new Vector2(209.2f, 420.8f), new Vector2(230, 420.8f));
        // Bài 5
        Mark(260, 418, "BÀI 5"); Box(260, 2, 422, .2f, 4, .2f, Color.gray);
        lamp = Box(260, 4.3f, 422, .7f, .7f, .7f, Color.green);
        Box(268, .03f, 400, .2f, .01f, 6, Color.white); // vạch hết ngã tư
        // Bài 6: chữ S (hướng về -x)
        foreach (var side in new[] { -2.8f, 2.8f }) {
            var pts = new Vector2[21];
            for (int i = 0; i <= 20; i++) pts[i] = new Vector2(330 - i * 3, 450 + 4 * Mathf.Sin(i * Mathf.PI / 10) + side);
            Path(pts);
        }
        // Bài 7: ghép dọc, bài 8: ghép ngang
        Path(new Vector2(238.3f, 453.5f), new Vector2(238.3f, 459.8f), new Vector2(241.7f, 459.8f), new Vector2(241.7f, 453.5f));
        Path(new Vector2(186, 452.5f), new Vector2(186, 455.8f), new Vector2(194.5f, 455.8f), new Vector2(194.5f, 452.5f));
        // Bài 9, 10, 11
        foreach (var x in new[] { 136f, 137.5f }) Box(x, .03f, 450, .2f, .04f, 12, Color.gray);
        Mark(140, 450, "BÀI 9"); Mark(140, 510, "BÀI 10"); Mark(165, 510, "25 m"); Mark(190, 510, "HẾT"); Mark(260, 510, "KẾT THÚC");
    }

    Renderer Box(float x, float y, float z, float sx, float sy, float sz, Color c)
        => WorldBuilder.Box("SaHinh", new Vector3(x, y, z), new Vector3(sx, sy, sz), c, transform, false).GetComponent<Renderer>();
    void Mark(float x, float z, string s) {
        Box(x, .03f, z, .3f, .01f, 6, Color.white);
        WorldBuilder.Text(s, new Vector3(x, .1f, z - 4.5f), .1f, Color.white, transform).transform.rotation = Quaternion.Euler(90, 0, 0);
    }
    void Path(params Vector2[] p) {
        for (int i = 0; i + 1 < p.Length; i++) {
            Vector3 a = new Vector3(p[i].x, 0, p[i].y), b = new Vector3(p[i + 1].x, 0, p[i + 1].y);
            lines.Add(new Line { a = a, b = b });
            var r = Box((a.x + b.x) / 2, .03f, (a.z + b.z) / 2, .15f, .01f, Vector3.Distance(a, b), Color.yellow);
            r.transform.rotation = Quaternion.LookRotation(b - a);
        }
    }

    public void Stop() { running = failed = false; step = 0; danger = -1; note = ""; }
    public void Begin() {
        var p = Game.I.player;
        Game.I.menu = false; Time.timeScale = 1;
        p.rb.angularVelocity = Vector3.zero;
        shortStop = gearUp = speedUp = late = false; touch = hold = 0;
        dangerStep = new[] { 6, 8, 9 }[Random.Range(0, 3)]; // tình huống nguy hiểm ngẫu nhiên
        Game.I.mode = Mode.Free; // chấm điểm riêng, không để NPC tạo tình huống
        p.rb.velocity = Vector3.zero; p.gear = 1;
        p.transform.SetPositionAndRotation(new Vector3(84, .8f, 400), Quaternion.Euler(0, 90, 0));
        running = true; failed = false; belt = left = right = hazard = stopped = up = warned = false;
        step = 0; score = 100; time = stepTime = back = overSpeed = 0; light = danger = -1;
        note = "Thắt dây (B), bật xi nhan trái (Z), qua vạch trong 20 giây";
    }
    void Minus(int n, string why) { score -= n; note = $"-{n}: {why}"; }
    void Fail(string why) { failed = true; running = false; note = "TRƯỢT: " + why; }
    void Next() {
        step++; stepTime = hold = 0; stopped = up = warned = shortStop = late = false;
        if (step == dangerStep) { danger = 0; braked = flashed = false; }
        if (step < 11) note += $"  →  Bài {step + 1}: {names[step]}";
    }

    // Vạch dừng: đầu xe cách vạch 0-0,5 m. Trả về true khi đầu xe vượt qua vạch
    bool StopLine(float x, float z, float dir, float v) {
        var p = Game.I.player.transform;
        if (Mathf.Abs(p.position.z - z) > 5) return false;
        float gap = (x - (p.position.x + p.forward.x * 2.25f)) * dir;
        if (v < .2f && gap >= 0 && gap <= .5f) { if (!stopped) note = "Dừng đúng vạch"; stopped = true; }
        return gap < -.05f && gap > -3;
    }
    bool Parked(float x0, float x1, float z0, float z1, float v) {
        var t = Game.I.player.transform;
        foreach (var w in Corners(t))
            if (w.x < x0 || w.x > x1 || w.z < z0 || w.z > z1) { hold = 0; return false; }
        hold = v < .2f ? hold + Time.deltaTime : 0;
        return hold > 1;
    }
    static IEnumerable<Vector3> Corners(Transform t) {
        foreach (var x in new[] { -.9f, .9f })
            foreach (var z in new[] { -2.25f, 2.25f }) yield return t.position + t.right * x + t.forward * z;
    }
    static IEnumerable<Vector3> Wheels(Transform t) {
        foreach (var x in new[] { -.85f, .85f })
            foreach (var z in new[] { -1.35f, 1.35f }) yield return t.position + t.right * x + t.forward * z;
    }

    void Update() {
        var k = Keyboard.current; if (k == null || Profile.Visible) return; // đang mở menu thì bỏ qua phím
        if (k.tKey.wasPressedThisFrame) Begin();
        if (!running || Time.timeScale == 0) return;
        if (k.bKey.wasPressedThisFrame) belt = !belt;

        var p = Game.I.player; var pos = p.transform.position;
        float v = p.rb.velocity.magnitude, kmh = v * 3.6f, dt = Time.deltaTime, front = pos.x + p.transform.forward.x * 2.25f;
        time += dt; stepTime += dt;
        if (time > 1080 && (int)((time - 1080) / 3) != (int)((time - dt - 1080) / 3)) Minus(1, "Quá 18 phút");
        if (kmh > 24 && step != 9) { overSpeed += dt; if (overSpeed > 3) { Minus(1, "Quá 24 km/h"); overSpeed = 0; } }
        if ((step == 3 || step >= 5 && step <= 7 || step == 9) && stepTime > 120) { Minus(5, "Bài quá 2 phút"); stepTime = 0; }

        // Đè vạch
        bool on = false;
        foreach (var w in Wheels(p.transform))
            foreach (var l in lines) {
                var ab = l.b - l.a; var aw = new Vector3(w.x, 0, w.z) - l.a;
                if ((aw - ab * Mathf.Clamp01(Vector3.Dot(aw, ab) / ab.sqrMagnitude)).magnitude < .18f) on = true;
            }
        if (on) { if (touch == 0 || touch > 5) { Minus(5, "Bánh xe đè vạch"); touch = 0; } touch += dt; } else touch = 0;

        if (danger >= 0) { Danger(v, dt); return; }

        if (step == 0) {
            if (!up && front > 90) { up = true; if (!belt) Minus(5, "Không thắt dây an toàn"); if (!left) Minus(5, "Không xi nhan trái"); }
            if (!up && time > 20 && !late) { late = true; Minus(5, "Quá 20 giây chưa xuất phát"); }
            if (!up && time > 30) Fail("Quá 30 giây chưa xuất phát");
            if (up && front > 95) { if (left) Minus(5, "Chưa tắt xi nhan sau 5 m"); Next(); }
        } else if (step == 1) {
            if (StopLine(120, 400, 1, v)) { if (!stopped) Minus(5, "Dừng không đúng vạch"); Next(); }
        } else if (step == 2) {
            if (v < .2f && front > 133 && front < 149.5f) shortStop = true;
            if ((stopped || shortStop) && (hold += dt) > 30) Fail("Quá 30 giây chưa khởi hành");
            else if (StopLine(150, 400, 1, v)) {
                if (stopped) Next();
                else if (shortStop) { Minus(5, "Dừng chưa đến vạch"); Next(); }
                else Fail("Không dừng ở vạch hoặc dừng quá vạch");
            }
        } else if (step == 3) {
            foreach (var z in new[] { -1.35f, 1.35f }) { // bánh trước và sau bên phụ
                var w = pos + p.transform.forward * z + p.transform.right * .85f;
                if (w.x > 179 && w.x < 187) {
                    if (Mathf.Abs(w.z - 399.2f) > .45f) Fail("Bánh không qua vệt");
                    else if (z < 0) up = true;
                }
            }
            if (running && pos.x > 228 && pos.z > 414) { if (up) Next(); else Fail("Không qua vệt bánh xe"); }
        } else if (step == 4) {
            if (light < 0 && front > 240) light = 0;
            if (light >= 0) light += dt;
            bool red = light >= 0 && light < 10;
            lamp.material.color = red ? Color.red : Color.green;
            if (red && v < .2f && front > 253 && front < 259.5f) shortStop = true;
            if (!warned && StopLine(260, 418, 1, v)) {
                warned = true;
                if (red) Minus(10, "Vượt đèn đỏ");
                else if (shortStop && !stopped) Minus(5, "Dừng chưa đến vạch");
            }
            if (light > 30 && !late) { late = true; Minus(5, "Quá 20 giây từ khi đèn xanh"); }
            if (light > 40) Fail("Quá 30 giây từ khi đèn xanh");
            else if (warned && front > 268) Next();
        } else if (step == 5) {
            if (pos.x > 320 && Mathf.Abs(pos.z - 450) < 5) up = true; // phải vào từ đầu chữ S
            if (up && pos.x < 270 && Mathf.Abs(pos.z - 450) < 5) Next();
        } else if (step == 6) {
            if (Parked(238.3f, 241.7f, 453.5f, 459.8f, v)) { note = "Ghép dọc đạt"; Next(); }
            else if (pos.x < 215) Fail("Chưa ghép được xe dọc");
        } else if (step == 7) {
            if (Parked(186, 194.5f, 452.3f, 455.8f, v)) { note = "Ghép ngang đạt"; Next(); }
            else if (pos.x < 165) Fail("Chưa ghép được xe ngang");
        } else if (step == 8) {
            if (StopLine(140, 450, -1, v)) { if (!stopped) Minus(5, "Không dừng trước đường sắt"); Next(); }
        } else if (step == 9) {
            bool lane = Mathf.Abs(pos.z - 510) <= 5;
            if (lane && pos.x > 140 && pos.x < 165) { gearUp |= p.gear >= 2; speedUp |= kmh > 24; }
            if (lane && pos.x > 190) {
                if (!gearUp) Minus(5, "Không lên số 2");
                if (!speedUp) Minus(5, "Không đạt trên 24 km/h");
                if (p.gear != 1) Minus(5, "Không về số 1");
                if (kmh > 24) Minus(5, "Không giảm tốc độ");
                Next();
            }
        } else if (front > 260 && Mathf.Abs(pos.z - 510) < 5) {
            if (!right) Minus(5, "Không xi nhan phải");
            running = false; note = "Hoàn thành bài thi";
            if (score >= 80) PlayerPrefs.SetInt("sahinh", PlayerPrefs.GetInt("sahinh") + 1); // cho thành tựu
        }
        if (!failed && score < 80) Fail("Dưới 80 điểm");
    }

    // Tình huống nguy hiểm: phanh trong 3 giây, bật H trong 5 giây, tắt H rồi mới đi
    void Danger(float v, float dt) {
        if (danger == 0 && v < 1) return; // chờ xe chạy lại mới báo
        danger += dt;
        if (danger < 8) note = "⚠ NGUY HIỂM! Phanh ngay, bật đèn khẩn cấp (H)";
        if (v < .3f && danger < 3) braked = true;
        if (hazard && danger < 5) flashed = true;
        if (danger < 8) return;
        note = "Tắt đèn khẩn cấp (H) rồi đi tiếp";
        if (v > 1) {
            if (!braked) Minus(10, "Không phanh trong 3 giây");
            if (!flashed) Minus(10, "Không bật đèn khẩn cấp");
            if (hazard) Minus(10, "Chưa tắt đèn khẩn cấp");
            danger = -1;
        }
    }

    // Mô phỏng tụt dốc ở bài 3 (sân vẫn phẳng)
    void FixedUpdate() {
        if (!running || step != 2) return;
        var p = Game.I.player;
        if (p.transform.position.x > 133 && p.transform.position.x < 153 && p.brake < .1f && p.throttle < .1f) {
            float d = .7f * Time.fixedDeltaTime; back += d;
            p.rb.position -= p.transform.forward * d;
            if (back > .5f) Fail("Tụt dốc quá 500 mm");
        } else if (p.throttle > .1f) back = 0;
    }

    // Chữ trắng có viền: vẽ chữ màu viền lệch ra 8 hướng rồi vẽ chữ trắng đè lên
    static void Outlined(Rect r, string text, Color edge) {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        style.normal.textColor = style.hover.textColor = edge;
        for (int x = -2; x <= 2; x += 2)
            for (int y = -2; y <= 2; y += 2)
                if (x != 0 || y != 0) GUI.Label(new Rect(r.x + x, r.y + y, r.width, r.height), text, style);
        style.normal.textColor = style.hover.textColor = Color.white;
        GUI.Label(r, text, style);
    }

    void OnGUI() {
        if (Game.I.menu) return;
        if (Time.timeScale == 0) return;
        GUI.skin.label.fontSize = GUI.skin.box.fontSize = 18;
        if (step == 0 && !running && !failed) return; // không hiện gì khi chưa thi (vẫn nhấn T để thi)
        string lamps = hazard ? "KHẨN CẤP" : left ? "◄ trái" : right ? "phải ►" : "tắt";
        float top = Screen.height * .24f + 24; // nằm dưới bản đồ
        GUI.Box(new Rect(10, top, 430, 110), GUIContent.none);
        Outlined(new Rect(18, top + 4, 420, 104),
            $"SA HÌNH  |  Điểm {score}  |  {(int)time / 60:00}:{(int)time % 60:00}\nBài {Mathf.Min(step + 1, 11)}: {names[Mathf.Min(step, 10)]}\nDây: {(belt ? "đã thắt" : "chưa")}  |  Xi nhan: {lamps}\n{(!running && !failed ? "ĐẠT" : "")}", Color.black);
        bool penalty = note.StartsWith("-") || note.StartsWith("TRƯỢT"); // trừ điểm hoặc trượt: viền đỏ
        Outlined(new Rect(10, top + 114, 900, 60), note, penalty ? new Color(.85f, 0, 0) : Color.black);
    }
}