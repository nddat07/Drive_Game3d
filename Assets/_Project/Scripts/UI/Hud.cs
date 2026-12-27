using UnityEngine;
using UnityEngine.InputSystem;
public partial class Hud : MonoBehaviour {
    int level, over; string message = ""; readonly float[] prev = new float[16]; public float gap = 999, closing;
    void Update() {
        var k = Keyboard.current;
        if (!Game.I.menu && k != null && k.escapeKey.wasPressedThisFrame) { Time.timeScale = Time.timeScale > 0 ? 0 : 1; if (Time.timeScale == 0) Game.I.Save(); }
        var g = Game.I; var p = g.player; var t = p.transform; float v = p.rb.velocity.magnitude, kmh = v * 3.6f;
        int light = WorldBuilder.Light();
        foreach (var l in WorldBuilder.lamps) l.material.color = light == 0 ? Color.green : light == 1 ? Color.yellow : Color.red;
        gap = 999; float lead = 0;
        foreach (var a in g.agents) {
            var q = t.InverseTransformPoint(a.transform.position);
            float d = q.z - 2.25f - a.size.z / 2;
            if (q.z > 0 && Mathf.Abs(q.x) < 1.2f + a.size.x / 2 && d < gap) { gap = d; lead = Vector3.Dot(a.velocity, t.forward); }
        }
        level = 0; message = "";
        void Warn(int l, string m) { if (l > level) { level = l; message = m; } }
        float safe = kmh < 60 ? 20 : kmh < 61 ? 35 : kmh <= 80 ? 55 : 70;
        if (kmh > 5) Warn(gap < safe / 4 ? 2 : gap < safe / 2 ? 1 : 0, $"Quá gần: {gap:0} m");
        closing = Mathf.Max(0, v - lead);
        float ttc = v - lead > .1f && gap < 100 ? gap / (v - lead) : 999;
        Warn(ttc <= g.cfg.redTtc ? 2 : ttc <= g.cfg.yellowTtc ? 1 : 0, $"Nguy cơ va chạm: {ttc:0.0}s");
        int limit = WorldBuilder.Zone(t.position).limit;
        int now = kmh > limit + 10 ? 2 : kmh > limit + 1 ? 1 : 0;
        Warn(now, "Vượt tốc độ!");
        if (now > over) g.Penalty(over == 0 && now == 2 ? 10 : 5, "Vượt tốc độ");
        if (now == 0 || now > over) over = now;
        for (int i = 0; i < WorldBuilder.stops.Count; i++) {
            var st = WorldBuilder.stops[i]; var off = t.position + t.forward * 2.25f - st.pos;
            float d = Vector3.Dot(off, st.dir); float side = Vector3.Dot(off, Vector3.Cross(Vector3.up, st.dir)); bool inLane = side > -1.8f && side < 7.4f; // cả 3 làn
            if (inLane && light == 2) {
                if (prev[i] < 0 && d >= 0) g.Penalty(25, "Vượt đèn đỏ", true);
                else if (d < 0 && v > 2 && -d < v * 3) Warn(1, "Đèn đỏ phía trước");
            }
            prev[i] = d;
        }
        if (v > 1) Warn(g.aiLevel, "AI: nguy cơ va chạm");
        Sound(v);
    }
    void OnGUI() {
        var g = Game.I; var p = g.player; var z = WorldBuilder.Zone(p.transform.position);
        GUI.skin.label.fontSize = GUI.skin.box.fontSize = GUI.skin.button.fontSize = 20;
        if (g.menu) { Menu(); return; }
        var gear = p.gear < 0 ? "R" : p.gear == 0 ? "N" : p.gear.ToString();
        GUI.Box(new Rect(Screen.width - 270, Screen.height - 160, 260, 150),
            $"{p.rb.velocity.magnitude * 3.6f:0} km/h  |  Số {gear}\nGiới hạn: {z.limit}\n{z.name}\nĐiểm: {g.score}\nx={p.transform.position.x:0}  z={p.transform.position.z:0}");
        if (level > 0 && g.mode != Mode.Challenge) { GUI.color = level == 2 ? Color.red : Color.yellow; GUI.Box(new Rect(Screen.width / 2 - 200, 20, 400, 36), message); GUI.color = Color.white; }
        GUI.Label(new Rect(10, 10, 800, 30), "WASD lái | Shift côn + E/Q số | V góc nhìn | Esc kết quả");
        if (Time.timeScale > 0) return;
        RouteMap();
        GUI.Box(new Rect(40, 60, Screen.width * .45f, Screen.height - 120),
            $"KẾT QUẢ: {g.score}/100 - {(g.score >= 70 && !g.failed ? "ĐẠT" : "KHÔNG ĐẠT")}\n\n" + string.Join("\n", g.log.GetRange(Mathf.Max(0, g.log.Count - 18), Mathf.Min(18, g.log.Count))));
    }
}