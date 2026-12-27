using UnityEngine;

// Vòng đường chính: mỗi chiều 2 làn ô tô (3,5 m) + 1 làn xe máy (2 m), kèm biển chia làn
public static class RoadLanes {
    static void Mark(Vector3 center, Vector3 along, float length, Color c, float width = .15f)
        => WorldBuilder.Box("Line", center + Vector3.up * .025f, new Vector3(width, .01f, length), c, null, false).transform.rotation = Quaternion.LookRotation(along);

    static void Lines(Vector3 a, Vector3 b) {
        var d = (b - a).normalized; var r = Vector3.Cross(Vector3.up, d);
        float len = Vector3.Distance(a, b) - 24; var mid = (a + b) / 2;
        foreach (var s in new[] { -1f, 1f }) {
            Mark(mid + r * s * .15f, d, len, Color.yellow);      // vạch đôi giữa đường
            Mark(mid + r * s * 7f, d, len, Color.white, .25f);   // ngăn ô tô - xe máy
            Mark(mid + r * s * 9.2f, d, len, Color.white);       // mép đường
            for (float t = 15; t < len + 6; t += 9) Mark(a + d * t + r * s * 3.5f, d, 3, Color.white);
        }
    }

    // Giá long môn có biển cho từng làn, cả hai chiều
    static void Gantry(Vector3 c, Vector3 along) {
        var side = Vector3.Cross(Vector3.up, along);
        foreach (var s in new[] { -10f, 10f }) WorldBuilder.Box("Pole", c + side * s + Vector3.up * 2.9f, new Vector3(.3f, 5.8f, .3f), Color.gray);
        WorldBuilder.Box("Beam", c + Vector3.up * 5.8f, new Vector3(.25f, .25f, 20), Color.gray, null, false).transform.rotation = Quaternion.LookRotation(side);
        foreach (var d in new[] { along, -along }) {
            var q = Quaternion.LookRotation(d);
            float[] offset = { 1.75f, 5.25f, 8.1f };
            for (int i = 0; i < 3; i++) {
                var p = c + q * Vector3.right * offset[i] + Vector3.up * 5.1f - d * .2f;
                WorldBuilder.Box("Plate", p, new Vector3(i < 2 ? 3f : 2f, 1.1f, .08f), new Color(.05f, .3f, .75f), null, false).transform.rotation = q;
                WorldBuilder.Text(i < 2 ? "Ô TÔ\n↓" : "XE MÁY\n↓", p - d * .08f, .065f, Color.white, null, q.eulerAngles.y);
            }
        }
    }

    public static void Build() {
        Vector3 a = new Vector3(0, 0, 0), b = new Vector3(400, 0, 0), c = new Vector3(400, 0, 600), d = new Vector3(0, 0, 600);
        Lines(a, b); Lines(b, c); Lines(d, c); Lines(a, d);
        foreach (var x in new[] { 60f, 320f }) { Gantry(new Vector3(x, 0, 0), Vector3.right); Gantry(new Vector3(x, 0, 600), Vector3.right); }
        foreach (var z in new[] { 60f, 270f, 520f }) { Gantry(new Vector3(0, 0, z), Vector3.forward); Gantry(new Vector3(400, 0, z), Vector3.forward); }
    }
}
