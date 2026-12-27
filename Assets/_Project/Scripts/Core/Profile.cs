using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Menu chính kiêm hồ sơ người lái: nhấn Esc hoặc P. Xu trong game kiếm bằng cách lái xe, không dùng tiền thật.
public partial class Profile : MonoBehaviour {
    const int SpinCost = 300, Refund = 150;
    bool open, editing; int page, seen, faults, coins, spins; float oldScale, km, earned, saveAt;
    string driver, friendName = "", note = "";
    List<string> owned, friends; GameObject[] cars = new GameObject[0];
    static readonly Color bg = new Color(.07f, .08f, .1f, .97f), card = new Color(.14f, .16f, .2f), accent = new Color(1f, .5f, .08f), soft = new Color(.65f, .68f, .74f);
    static readonly string[] titles = { "Cửa hàng", "Bạn bè", "Thành tựu", "Xe của tôi", "Vòng quay", "Kết quả", "Sa hình", "Lái tự do", "Phím điều khiển", "Luyện tập", "Thử thách" };
    static readonly string[] icons = { "$", "♥", "★", "▲", "◎", "!", "P", "►", "?", "✓", "⚑" };
    static Profile me;
    public static bool Visible => me && Game.I && (Game.I.menu || me.open);

    [RuntimeInitializeOnLoadMethod]
    static void Boot() { DontDestroyOnLoad(new GameObject("Profile", typeof(Profile))); }

    static List<string> Load(string key) => new List<string>(PlayerPrefs.GetString(key).Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries));
    void Awake() {
        me = this;
        driver = PlayerPrefs.GetString("name", "Tài xế mới");
        km = PlayerPrefs.GetFloat("km"); faults = PlayerPrefs.GetInt("faults");
        coins = PlayerPrefs.GetInt("coins", 600); spins = PlayerPrefs.GetInt("spins", 1);
        owned = Load("owned"); friends = Load("friends");
        cars = Resources.LoadAll<GameObject>("Npc/Player");
        LoadAchievements();
        if (owned.Count == 0 && cars.Length > 0) owned.Add(cars[0].name);
        Save();
    }
    void Save() {
        PlayerPrefs.SetString("name", driver); PlayerPrefs.SetFloat("km", km); PlayerPrefs.SetInt("faults", faults);
        PlayerPrefs.SetInt("coins", coins); PlayerPrefs.SetInt("spins", spins);
        PlayerPrefs.SetString("owned", string.Join("|", owned)); PlayerPrefs.SetString("friends", string.Join("|", friends));
        PlayerPrefs.Save();
    }
    void OnApplicationQuit() => Save();

    void Toggle() {
        open = !open; editing = false; note = "";
        if (open) { oldScale = Time.timeScale; Time.timeScale = 0; page = 0; Game.I.Save(); } else { Time.timeScale = oldScale; Save(); }
    }

    void Update() {
        var g = Game.I; if (!g || !g.player) return;
        var k = Keyboard.current;
        if (k != null && g.menu && k.escapeKey.wasPressedThisFrame) { // ở menu lúc mới vào game
            if (page > 0) { page = 0; note = ""; }           // đang mở trang con thì lùi về bảng chính
            else { open = false; Game.I.Begin(Mode.Free); }  // ở bảng chính thì vào game
        }
        else if (k != null && !g.menu && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame && !editing && !(open && (page == 2 || page == 3)))) Toggle();
        if (!g.menu && !open && Time.timeScale == 0) { open = true; oldScale = 0; page = 6; } // hết giờ thử thách
        float d = g.player.rb.velocity.magnitude * Time.deltaTime; km += d / 1000; earned += d;
        if (earned >= 10) { earned -= 10; coins++; } // 10 m = 1 xu
        PlayerPrefs.SetFloat("top", Mathf.Max(PlayerPrefs.GetFloat("top"), g.player.rb.velocity.magnitude * 3.6f));
        if (g.log.Count > seen) faults += g.log.Count - seen;
        seen = g.log.Count;
        if (!Visible || page != 5) HidePreview();
        if (Time.unscaledTime > saveAt) { saveAt = Time.unscaledTime + 10; Save(); }
    }

    static void Fill(Rect r, Color c, float round = 10) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, round);
    static void Text(float x, float y, float w, float h, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft) {
        var st = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = a, wordWrap = true, fontStyle = size > 20 ? FontStyle.Bold : FontStyle.Normal };
        st.normal.textColor = st.hover.textColor = c;
        GUI.Label(new Rect(x, y, w, h), s, st);
    }
    static bool Button(Rect r, string s, bool on = false, int size = 16) {
        bool hover = r.Contains(Event.current.mousePosition);
        Fill(r, on ? accent : hover ? new Color(.27f, .31f, .39f) : card);
        Text(r.x, r.y, r.width, r.height, s, size, on ? Color.black : Color.white, TextAnchor.MiddleCenter);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void OnGUI() {
        if (!Visible) { Shortcuts(); return; }
        bool inMenu = Game.I.menu;
        GUI.depth = -10;
        if (page == 1) { ShopScreen(); if (Event.current.type == EventType.MouseDown) Event.current.Use(); return; }
        if (page == 3) { AchievementScreen(); if (Event.current.type == EventType.MouseDown) Event.current.Use(); return; }
        if (page == 5) { WheelScreen(); if (Event.current.type == EventType.MouseDown) Event.current.Use(); return; }
        float s = Mathf.Min(Screen.width / 940f, Screen.height / 560f), w = Screen.width / s, h = Screen.height / s;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, .12f), 0); // tối nhẹ để thấy xe và linh vật
        Fill(new Rect(0, 0, 450, h), bg, 0);
        Fill(new Rect(0, 0, 60, h), new Color(.04f, .05f, .06f), 0);
        if (!inMenu && Button(new Rect(8, h - 56, 44, 44), "≡", false, 24)) { open = false; page = 0; Game.I.ToMenu(); }

        // Thẻ tài xế
        int xp = (int)(km * 100), level = 1 + xp / 200;
        Fill(new Rect(76, 14, 358, 150), card, 16);
        Fill(new Rect(76, 14, 358, 6), accent, 3);
        Fill(new Rect(92, 34, 68, 68), AvatarColor, 34);
        Text(92, 34, 68, 68, driver.Length > 0 ? driver.Substring(0, 1).ToUpper() : "?", 32, Color.black, TextAnchor.MiddleCenter);
        if (editing) driver = GUI.TextField(new Rect(174, 36, 180, 28), driver, 16); else Text(174, 32, 190, 34, driver, 24, Color.white);
        if (Button(new Rect(370, 34, 52, 28), editing ? "Lưu" : "Sửa", false, 13)) { editing = !editing; Save(); }
        Text(174, 66, 250, 24, $"Hạng B  •  Cấp {level}  •  {km:0.0} km", 15, soft);
        Fill(new Rect(174, 94, 248, 8), bg, 4);
        Fill(new Rect(174, 94, Mathf.Max(8, 248 * (xp % 200) / 200f), 8), accent, 4);
        Text(92, 118, 180, 30, $"● {coins:N0} xu", 18, accent);
        Text(260, 118, 170, 30, $"◎ {spins} lượt quay", 16, Color.white);

        // Lưới nút
        for (int i = 0; i < titles.Length; i++) {
            var r = new Rect(76 + i % 3 * 122, 176 + i / 3 * 92, 114, 84);
            bool on = page == i + 1;
            if (Button(r, "", on)) {
                if (i == 6) { open = false; FindObjectOfType<SaHinh>().Begin(); return; }
                if (i == 7 || i == 9 || i == 10) { open = false; Game.I.Begin(i == 7 ? Mode.Free : i == 9 ? Mode.Practice : Mode.Challenge); return; }
                page = i + 1; note = ""; fromRoad = false;
            }
            Text(r.x, r.y + 4, r.width, 46, icons[i], 32, on ? Color.black : accent, TextAnchor.MiddleCenter);
            Text(r.x, r.y + 52, r.width, 28, titles[i], 14, on ? Color.black : Color.white, TextAnchor.MiddleCenter);
        }
        if (page > 0) Page(w);
        if (!Visible) return;
        var mouse = Event.current.mousePosition; // bấm vào khoảng trống bên ngoài bảng thì đóng
        if (Event.current.type == EventType.MouseDown && mouse.x > 450 && !(page > 0 && new Rect(466, 14, w - 482, 470).Contains(mouse))) {
            if (inMenu) { open = false; Game.I.Begin(Mode.Free); } else Toggle();
        }
        if (Event.current.type == EventType.MouseDown) Event.current.Use(); // không bấm xuyên xuống giao diện phía sau
    }

    // Nút tắt ở góc trên bên phải khi đang lái; dấu ! đỏ = có thứ đang chờ
    void Shortcuts() {
        if (!Game.I || Time.timeScale == 0) return;
        float s = Screen.height / 560f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        bool claim = CanClaim();
        int[] pages = { 5, 3, 1 }; bool[] alert = { spins > 0, claim, false };
        for (int i = 0; i < 3; i++) {
            var r = new Rect(Screen.width / s - 174 + i * 56, 10, 44, 44);
            Fill(r, r.Contains(Event.current.mousePosition) ? accent : new Color(.07f, .08f, .1f, .85f), 22);
            Text(r.x, r.y - 1, 44, 44, icons[pages[i] - 1], 24, Color.white, TextAnchor.MiddleCenter);
            Text(r.x - 10, r.y + 44, 64, 18, titles[pages[i] - 1], 11, Color.white, TextAnchor.MiddleCenter);
            if (alert[i]) {
                Fill(new Rect(r.xMax - 12, r.y - 3, 16, 16), Color.red, 8);
                Text(r.xMax - 12, r.y - 4, 16, 17, "!", 12, Color.white, TextAnchor.MiddleCenter);
            }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Toggle(); page = pages[i]; fromRoad = true; }
        }
    }

    void Page(float w) {
        float x = 466, pw = w - x - 16;
        Fill(new Rect(x, 14, pw, 470), bg, 16);
        Text(x + 20, 24, pw - 40, 36, titles[page - 1], 24, accent);
        float y = 72;
        if (page == 2) {
            friendName = GUI.TextField(new Rect(x + 20, y, pw - 130, 30), friendName, 16);
            if (Button(new Rect(x + pw - 100, y, 80, 30), "Thêm") && friendName.Trim() != "") { friends.Add(friendName.Trim().Replace("|", "")); friendName = ""; Save(); }
            for (int i = 0; i < Mathf.Min(8, friends.Count); i++) {
                Text(x + 20, y + 44 + i * 36, pw - 130, 30, friends[i], 17, Color.white);
                if (Button(new Rect(x + pw - 100, y + 44 + i * 36, 80, 28), "Xoá")) { friends.RemoveAt(i); Save(); break; }
            }
            Text(x + 20, 440, pw - 40, 30, "Danh sách lưu trên máy này (chưa kết nối mạng).", 13, soft);
        } else if (page == 4) {
            int i = 0;
            foreach (var n in owned) {
                bool use = PlayerPrefs.GetString("car", owned[0]) == n;
                if (Button(new Rect(x + 20, y + i++ * 48, pw - 40, 42), use ? n + "  ✓ đang chọn" : n, use)) { PlayerPrefs.SetString("car", n); note = "Xe mới sẽ xuất hiện khi bạn bấm Play lại"; }
                if (i == 7) break;
            }
            if (i == 0) Text(x + 20, y, pw - 40, 60, "Chưa có prefab xe trong Resources/Npc/Player", 15, soft);
        } else if (page == 6) {
            var log = Game.I.log; int from = Mathf.Max(0, log.Count - 10);
            var g = Game.I;
            Text(x + 20, y, pw - 40, 30, $"{g.score}/100  -  {(g.score >= 70 && !g.failed ? "ĐẠT" : "KHÔNG ĐẠT")}  (tổng lỗi: {faults})", 18, Color.white);
            Text(x + 20, y + 36, pw - 150, 330, string.Join("\n", log.GetRange(from, log.Count - from)), 13, Color.white, TextAnchor.UpperLeft);
            foreach (var q in g.trip.points) // hành trình, đỏ là quá tốc độ
                Fill(new Rect(x + pw - 110 + (q.x + 320) * .09f, 420 - (q.z + 700) * .13f, 3, 3), q.kmh > q.limit ? Color.red : Color.cyan, 0);
        } else if (page == 9) {
            Text(x + 20, y, pw - 40, 360, "W/S: ga, phanh\nA/D: lái\nShift + E/Q: sang số\nZ/X: xi nhan\nH: đèn khẩn cấp\nJ: đèn cos\nV: góc nhìn\nM: bản đồ\nT: thi sa hình\nB: dây an toàn\nEsc / P: menu", 17, Color.white, TextAnchor.UpperLeft);
        }
        if (note != "") Text(x + 20, 406, pw - 40, 32, note, 15, accent);
    }
}