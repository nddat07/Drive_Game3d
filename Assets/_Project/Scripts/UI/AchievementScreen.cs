using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Màn hình thành tựu (phần mở rộng của Profile). Dữ liệu: Assets/Resources/achievements.json
public partial class Profile {
    [System.Serializable] class Ach { public string id, group, title, desc, metric; public float target; public int reward; }
    [System.Serializable] class AchList { public List<Ach> items = new List<Ach>(); }
    AchList achs; string search = "", group = ""; Vector2 groupScroll, listScroll; bool admin;
    readonly Ach draft = new Ach { group = "Hành trình", title = "", desc = "" }; string draftTarget = "1", draftReward = "300";
    static readonly string[] metrics = { "km", "tocdo", "xu", "xe", "banbe", "sahinh" };
    static readonly string[] metricNames = { "Số km đã đi", "Tốc độ cao nhất (km/h)", "Số xu đang có", "Số xe sở hữu", "Số bạn bè", "Số lần đậu sa hình" };
    static string AchPath => Path.Combine(Application.dataPath, "Resources/achievements.json");

    void LoadAchievements() {
        string json = null;
        if (Application.isEditor && File.Exists(AchPath)) json = File.ReadAllText(AchPath);
        else { var t = Resources.Load<TextAsset>("achievements"); if (t) json = t.text; }
        if (json != null) achs = JsonUtility.FromJson<AchList>(json);
        if (achs == null || achs.items.Count == 0) {
            achs = new AchList();
            void A(string id, string g, string t, string d, string m, float v) => achs.items.Add(new Ach { id = id, group = g, title = t, desc = d, metric = m, target = v, reward = 300 });
            A("goal0", "Hành trình", "Lăn Bánh", "Đi được 1 km.", "km", 1);
            A("goal1", "Hành trình", "Đường Trường", "Đi được 10 km.", "km", 10);
            A("speed", "Hành trình", "Xé Gió", "Đạt tốc độ 100 km/h.", "tocdo", 100);
            A("goal2", "Sưu tầm", "Đại Gia", "Có 2.000 xu.", "xu", 2000);
            A("goal3", "Sưu tầm", "Gara Riêng", "Sở hữu 3 xe.", "xe", 3);
            A("exam", "Bằng lái", "Tay Lái Vững", "Đậu bài thi sa hình.", "sahinh", 1);
        }
    }
    void SaveAchievements() {
        Directory.CreateDirectory(Path.GetDirectoryName(AchPath));
        File.WriteAllText(AchPath, JsonUtility.ToJson(achs, true));
    }

    float Value(string m) => m == "km" ? km : m == "xu" ? coins : m == "xe" ? owned.Count : m == "banbe" ? friends.Count
        : m == "tocdo" ? PlayerPrefs.GetFloat("top") : PlayerPrefs.GetInt("sahinh");
    bool Claimed(Ach a) => PlayerPrefs.HasKey("ach_" + a.id) || a.id.StartsWith("goal") && PlayerPrefs.GetInt(a.id) == 1;
    bool CanClaim() => achs.items.Exists(a => !Claimed(a) && Value(a.metric) >= a.target);

    void AchievementScreen() {
        float s = Mathf.Min(Screen.width / 960f, Screen.height / 540f), W = Screen.width / s, H = Screen.height / s;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        Fill(new Rect(0, 0, W, H), new Color(.08f, .09f, .13f), 0);
        float x = (W - 960) / 2, y = (H - 540) / 2;
        var ink = new Color(.13f, .14f, .2f); var gray = new Color(.45f, .46f, .52f);

        Text(x + 24, y + 14, 260, 40, "★ Thành Tựu", 22, accent);
        Text(x + 520, y + 14, 340, 40, $"Hoàn thành {achs.items.FindAll(Claimed).Count}/{achs.items.Count} thành tựu", 17, Color.white, TextAnchor.MiddleRight);
        if (Button(new Rect(x + 896, y + 16, 40, 40), "←", false, 22)) { admin = false; note = ""; if (fromRoad) Toggle(); else page = 0; return; }
        if (Application.isEditor && Button(new Rect(x + 300, y + 18, 110, 34), "Admin", admin)) admin = !admin; // chỉ có khi chạy trong Unity

        // Cột trái: tìm kiếm và nhóm
        search = GUI.TextField(new Rect(x + 24, y + 66, 260, 28), search, 30);
        if (search == "") Text(x + 34, y + 66, 200, 28, "Tìm thành tựu...", 14, gray);
        var groups = new List<string> { "" };
        foreach (var a in achs.items) if (!groups.Contains(a.group)) groups.Add(a.group);
        groupScroll = GUI.BeginScrollView(new Rect(x + 24, y + 104, 276, 414), groupScroll, new Rect(0, 0, 255, groups.Count * 62));
        for (int i = 0; i < groups.Count; i++) {
            var g = groups[i]; var list = achs.items.FindAll(a => g == "" || a.group == g);
            var r = new Rect(0, i * 62, 255, 56);
            if (Button(r, "", group == g)) { group = g; listScroll = Vector2.zero; }
            var c = group == g ? Color.black : Color.white;
            Text(14, r.y + 5, 230, 26, g == "" ? "Tất cả" : g, 16, c);
            Text(14, r.y + 30, 230, 20, $"{(list.Count == 0 ? 0 : 100 * list.FindAll(Claimed).Count / list.Count)}%", 13, c);
            if (list.Exists(a => !Claimed(a) && Value(a.metric) >= a.target)) Fill(new Rect(238, r.y + 6, 10, 10), Color.red, 5);
        }
        GUI.EndScrollView();

        Fill(new Rect(x + 310, y + 66, 626, 452), new Color(.93f, .94f, .97f), 14);
        if (admin) { AdminForm(x + 330, y + 80); return; }

        // Danh sách: nhận được thì lên đầu, đã nhận xuống cuối
        var shown = achs.items.FindAll(a => (group == "" || a.group == group) && (a.title + " " + a.desc).ToLower().Contains(search.ToLower()));
        int Rank(Ach a) => Claimed(a) ? 2 : Value(a.metric) >= a.target ? 0 : 1;
        shown.Sort((a, b) => Rank(a) - Rank(b));
        listScroll = GUI.BeginScrollView(new Rect(x + 320, y + 76, 608, 432), listScroll, new Rect(0, 0, 586, shown.Count * 76));
        for (int i = 0; i < shown.Count; i++) {
            var a = shown[i]; float top = i * 76; int rank = Rank(a);
            Fill(new Rect(0, top, 586, 70), Color.white, 10);
            Fill(new Rect(12, top + 11, 48, 48), rank == 2 ? gray : accent, 24);
            Text(12, top + 10, 48, 48, "★", 24, Color.white, TextAnchor.MiddleCenter);
            Text(74, top + 8, 300, 26, a.title, 17, ink);
            Text(74, top + 34, 320, 34, a.desc, 13, gray);
            Fill(new Rect(404, top + 12, 56, 46), new Color(1f, .9f, .7f), 8);
            Text(404, top + 14, 56, 42, $"●\n{a.reward}", 13, ink, TextAnchor.MiddleCenter);
            if (rank == 0) {
                if (Button(new Rect(480, top + 18, 92, 34), "Nhận", true, 15)) {
                    coins += a.reward; PlayerPrefs.SetString("ach_" + a.id, System.DateTime.Now.ToString("dd/MM/yyyy")); Save();
                }
            } else Text(470, top + 14, 112, 42, rank == 2 ? "Đạt\n" + PlayerPrefs.GetString("ach_" + a.id) : $"{Mathf.Min(Value(a.metric), a.target):0.#}/{a.target:0.#}", 13, gray, TextAnchor.MiddleCenter);
        }
        GUI.EndScrollView();
    }

    void AdminForm(float x, float y) {
        var ink = new Color(.13f, .14f, .2f);
        Text(x, y, 400, 30, "Thêm thành tựu mới", 18, ink);
        void Label(int row, string s) => Text(x, y + 40 + row * 38, 130, 28, s, 14, ink);
        Label(0, "Tên"); draft.title = GUI.TextField(new Rect(x + 140, y + 40, 440, 28), draft.title, 40);
        Label(1, "Mô tả"); draft.desc = GUI.TextField(new Rect(x + 140, y + 78, 440, 28), draft.desc, 80);
        Label(2, "Nhóm"); draft.group = GUI.TextField(new Rect(x + 140, y + 116, 440, 28), draft.group, 30);
        Label(3, "Điều kiện");
        int m = Mathf.Max(0, System.Array.IndexOf(metrics, draft.metric)); draft.metric = metrics[m];
        if (Button(new Rect(x + 140, y + 154, 440, 30), metricNames[m] + "  (bấm để đổi)")) draft.metric = metrics[(m + 1) % metrics.Length];
        Label(4, "Mục tiêu"); draftTarget = GUI.TextField(new Rect(x + 140, y + 192, 140, 28), draftTarget, 8);
        Label(5, "Thưởng (xu)"); draftReward = GUI.TextField(new Rect(x + 140, y + 230, 140, 28), draftReward, 8);
        if (Button(new Rect(x + 140, y + 274, 160, 40), "Lưu thành tựu", true)) {
            if (draft.title.Trim() != "" && draft.group.Trim() != "" && float.TryParse(draftTarget, out var t) && t > 0 && int.TryParse(draftReward, out var reward) && reward >= 0) {
                achs.items.Add(new Ach { id = System.Guid.NewGuid().ToString("N"), group = draft.group.Trim(), title = draft.title.Trim(), desc = draft.desc, metric = draft.metric, target = t, reward = reward });
                SaveAchievements(); draft.title = draft.desc = ""; note = "Đã lưu";
            } else note = "Cần có tên, nhóm, mục tiêu lớn hơn 0 và số xu hợp lệ";
        }
        if (achs.items.Count > 0 && Button(new Rect(x + 310, y + 274, 270, 40), "Xoá: " + achs.items[achs.items.Count - 1].title)) {
            achs.items.RemoveAt(achs.items.Count - 1); SaveAchievements(); note = "Đã xoá thành tựu cuối";
        }
        Text(x, y + 326, 580, 30, note, 14, accent);
    }
}
