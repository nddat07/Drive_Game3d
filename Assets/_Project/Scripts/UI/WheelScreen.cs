using System.Collections.Generic;
using UnityEngine;

// Màn hình vòng quay siêu xe (phần mở rộng của Profile)
public partial class Profile {
    int view, info; bool fromRoad; float rollStart = -1;
    readonly List<string> results = new List<string>();
    GameObject stage, model; Camera previewCam; RenderTexture preview; int shownCar = -1;

    // Xe mẫu 3D quay chậm, chụp bằng camera riêng đặt tít trên cao
    void ShowPreview() {
        if (cars.Length == 0) return;
        if (!stage) {
            stage = new GameObject("WheelStage"); DontDestroyOnLoad(stage); stage.transform.position = new Vector3(0, 800, 0);
            preview = new RenderTexture(1024, 600, 24);
            previewCam = new GameObject("PreviewCam").AddComponent<Camera>(); previewCam.transform.SetParent(stage.transform, false);
            previewCam.targetTexture = preview; previewCam.fieldOfView = 30;
            previewCam.clearFlags = CameraClearFlags.SolidColor; previewCam.backgroundColor = new Color(0, 0, 0, 0);
            previewCam.gameObject.AddComponent<NoFog>();
            previewCam.transform.localPosition = new Vector3(0, 2.2f, -9); previewCam.transform.localRotation = Quaternion.Euler(10, 0, 0);
            shownCar = -1;
        }
        if (shownCar != view) {
            if (model) Destroy(model);
            model = new GameObject("Model"); model.transform.SetParent(stage.transform, false);
            var m = Instantiate(cars[view]);
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            var rs = m.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0) {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float k = 4.5f / Mathf.Max(b.size.x, b.size.z);
                m.transform.localScale *= k;
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                m.transform.position += model.transform.position - b.center;
            }
            m.transform.SetParent(model.transform, true);
            shownCar = view;
        }
        model.transform.rotation = Quaternion.Euler(0, 140 + Time.unscaledTime * 20, 0);
    }
    void HidePreview() { if (stage) { Destroy(stage); preview.Release(); stage = null; } }

    void Roll(int times) {
        if (cars.Length == 0) { note = "Chưa có xe trong Resources/Npc/Player"; return; }
        int tickets = Mathf.Min(spins, times), cost = (times - tickets) * SpinCost;
        if (coins < cost) { note = "Không đủ xu"; return; }
        spins -= tickets; coins -= cost;
        results.Clear(); bool gotNew = false;
        var history = Load("history");
        for (int i = 0; i < times; i++) {
            var n = cars[Random.Range(0, cars.Length)].name;
            var missing = System.Array.FindAll(cars, c => !owned.Contains(c.name));
            if (times == 10 && i == 9 && !gotNew && missing.Length > 0) n = missing[Random.Range(0, missing.Length)].name; // bảo hiểm
            if (owned.Contains(n)) { coins += Refund; results.Add(n + $"  (trùng, +{Refund} xu)"); }
            else { owned.Add(n); gotNew = true; results.Add("★ XE MỚI: " + n); }
            history.Insert(0, n);
        }
        PlayerPrefs.SetString("history", string.Join("|", history.GetRange(0, Mathf.Min(30, history.Count))));
        rollStart = Time.unscaledTime; info = 0; note = ""; Save();
    }

    void WheelScreen() {
        float s = Mathf.Min(Screen.width / 960f, Screen.height / 540f), W = Screen.width / s, H = Screen.height / s;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        Fill(new Rect(0, 0, W, H), new Color(.06f, .05f, .14f), 0);
        for (int i = 0; i < 90; i++) { // sao lấp lánh
            float a = .25f + .6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime + i));
            Fill(new Rect(i * 137.5f % W, i * 89.3f % H, 3, 3), new Color(.7f, .8f, 1f, a), 2);
        }
        float x = (W - 960) / 2, y = (H - 540) / 2;
        int n = cars.Length; view = n == 0 ? 0 : (view + n) % n;
        ShowPreview();

        Text(x + 24, y + 14, 300, 40, "◎ VÒNG QUAY SIÊU XE", 22, accent);
        if (Button(new Rect(x + 898, y + 16, 40, 40), "✕", false, 20)) {
            HidePreview(); info = 0; results.Clear(); rollStart = -1; note = "";
            if (fromRoad) Toggle(); else page = 0;
            return;
        }
        for (int i = 0; i < Mathf.Min(n, 4); i++) {
            int car = (view / 4 * 4 + i) % n;
            if (Button(new Rect(x + 330 + i * 134, y + 18, 126, 36), cars[car].name, car == view, 12)) view = car;
        }

        // Banner
        Fill(new Rect(x + 90, y + 76, 780, 366), new Color(.93f, .94f, .98f), 14);
        Fill(new Rect(x + 370, y + 84, 492, 350), new Color(.2f, .12f, .42f), 10);
        if (preview && n > 0) GUI.DrawTexture(new Rect(x + 370, y + 110, 492, 290), preview, ScaleMode.ScaleToFit, true);
        var ink = new Color(.12f, .1f, .25f);
        Text(x + 112, y + 94, 250, 80, "Đêm Hội\nTốc Độ", 30, ink);
        Text(x + 112, y + 190, 240, 120, $"• Tỉ lệ mỗi xe: {(n > 0 ? 100f / n : 0):0.#}%\n• Quay x10 chắc chắn có ít nhất 1 xe mới (nếu còn xe chưa có)\n• Xe trùng hoàn {Refund} xu", 15, ink);
        if (n > 0) {
            Fill(new Rect(x + 640, y + 376, 214, 50), new Color(0, 0, 0, .65f), 8);
            Text(x + 640, y + 376, 214, 30, cars[view].name, 18, Color.white, TextAnchor.MiddleCenter);
            Text(x + 640, y + 402, 214, 22, owned.Contains(cars[view].name) ? "✓ Đã sở hữu" : "Chưa sở hữu", 13, accent, TextAnchor.MiddleCenter);
        }
        if (Button(new Rect(x + 30, y + 236, 44, 44), "‹", false, 28)) view--;
        if (Button(new Rect(x + 886, y + 236, 44, 44), "›", false, 28)) view++;

        // Hàng nút dưới
        if (Button(new Rect(x + 30, y + 470, 110, 40), "Chi tiết", info == 1)) info = info == 1 ? 0 : 1;
        if (Button(new Rect(x + 150, y + 470, 110, 40), "Lịch sử", info == 2)) info = info == 2 ? 0 : 2;
        Text(x + 280, y + 470, 250, 40, $"● {coins:N0} xu     ◎ {spins} vé", 17, Color.white);
        if (Button(new Rect(x + 540, y + 462, 190, 56), $"Quay x1\n{(spins >= 1 ? "1 vé" : SpinCost + " xu")}", true, 17) && rollStart < 0) Roll(1);
        int use = Mathf.Min(spins, 10);
        if (Button(new Rect(x + 742, y + 462, 190, 56), $"Quay x10\n{(use > 0 ? use + " vé + " : "")}{(10 - use) * SpinCost} xu", true, 17) && rollStart < 0) Roll(10);
        if (note != "") Text(x + 280, y + 446, 400, 24, note, 15, accent);

        if (info > 0) {
            Fill(new Rect(x + 180, y + 90, 600, 340), bg, 14);
            var lines = new List<string>();
            if (info == 1) foreach (var c in cars) lines.Add($"{c.name}: {100f / n:0.##}%");
            else lines = Load("history");
            if (lines.Count > 14) lines = lines.GetRange(0, 14);
            Text(x + 204, y + 104, 550, 320, (info == 1 ? "TỈ LỆ\n" : "LỊCH SỬ (mới nhất ở trên)\n") + string.Join("\n", lines), 15, Color.white, TextAnchor.UpperLeft);
        }

        if (rollStart >= 0) { // hiệu ứng quay rồi hiện kết quả
            float t = Time.unscaledTime - rollStart;
            Fill(new Rect(0, 0, W, H), new Color(.03f, .02f, .08f, .93f), 0);
            var c = new Vector2(W / 2, H / 2);
            if (t < 1.6f) {
                for (int i = 0; i < 40; i++) {
                    float a = i * .7f + t * 7, r = (1.6f - t) * 200 * (.3f + i % 7 / 7f) + 10;
                    Fill(new Rect(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r, 10, 10), i % 2 == 0 ? accent : Color.cyan, 5);
                }
            } else {
                Text(c.x - 300, c.y - 190, 600, 40, "KẾT QUẢ", 30, accent, TextAnchor.MiddleCenter);
                Text(c.x - 300, c.y - 140, 600, 280, string.Join("\n", results), 17, Color.white, TextAnchor.UpperCenter);
                if (Button(new Rect(c.x - 80, c.y + 160, 160, 44), "Nhận", true, 18)) rollStart = -1;
            }
        }
    }
}
