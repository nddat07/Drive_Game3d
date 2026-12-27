using System;
using System.Collections.Generic;
using UnityEngine;

// Màn hình cửa hàng (phần mở rộng của Profile). Chỉ dùng xu kiếm trong game.
public partial class Profile {
    int cat, shopTab; Vector2 shopScroll;
    readonly Dictionary<string, RenderTexture> thumbs = new Dictionary<string, RenderTexture>();
    static readonly string[] frameNames = { "Cam Hoàng Hôn", "Xanh Đại Dương", "Tím Cực Quang", "Hồng Neon", "Xanh Lá Đua", "Vàng Quán Quân" };
    static readonly Color[] frameColors = { new Color(1f, .5f, .08f), new Color(.2f, .6f, 1f), new Color(.65f, .4f, 1f), new Color(1f, .35f, .65f), new Color(.3f, .85f, .4f), new Color(1f, .82f, .2f) };
    Color AvatarColor => frameColors[Mathf.Clamp(PlayerPrefs.GetInt("frame"), 0, frameColors.Length - 1)];
    static string Today => DateTime.Now.ToString("yyyyMMdd");

    // Ảnh xe: chụp model một lần rồi giữ lại
    void RenderThumbs() {
        foreach (var prefab in cars) {
            if (thumbs.ContainsKey(prefab.name)) continue;
            var rt = new RenderTexture(360, 260, 24);
            var cam = new GameObject("ThumbCam").AddComponent<Camera>(); cam.enabled = false; cam.gameObject.AddComponent<NoFog>();
            cam.targetTexture = rt; cam.fieldOfView = 30; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
            var m = Instantiate(prefab);
            var rs = m.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0) {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                m.transform.position += new Vector3(0, 900, 0) - b.center;
                float size = Mathf.Max(b.size.x, b.size.z);
                cam.transform.position = new Vector3(size * .9f, 900 + size * .55f, size * 1.25f);
                cam.transform.LookAt(new Vector3(0, 900, 0));
                cam.Render();
            }
            cam.targetTexture = null; DestroyImmediate(m); DestroyImmediate(cam.gameObject);
            thumbs[prefab.name] = rt;
        }
    }

    bool Pay(int price) {
        if (coins < price) { note = "Không đủ xu"; return false; }
        coins -= price; return true;
    }

    // Một ô hàng; trả về true khi bấm mua
    bool Item(int i, Color top, string name, string sub, string price, Texture image, string icon) {
        var r = new Rect(i % 4 * 170, i / 4 * 200, 158, 188);
        bool hover = r.Contains(Event.current.mousePosition);
        Fill(r, hover ? Color.white : new Color(.8f, .82f, .9f), 12);
        Fill(new Rect(r.x + 3, r.y + 3, 152, 146), top, 10);
        if (image) GUI.DrawTexture(new Rect(r.x + 8, r.y + 6, 142, 92), image, ScaleMode.ScaleToFit, true);
        else Text(r.x, r.y + 10, 158, 80, icon, 56, Color.white, TextAnchor.MiddleCenter);
        Text(r.x + 6, r.y + 98, 146, 28, name, 14, Color.white, TextAnchor.MiddleCenter);
        Text(r.x + 6, r.y + 124, 146, 22, sub, 11, new Color(.92f, .92f, 1f), TextAnchor.MiddleCenter);
        Text(r.x, r.y + 152, 158, 32, price, 15, new Color(.12f, .13f, .2f), TextAnchor.MiddleCenter);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void ShopScreen() {
        RenderThumbs();
        float s = Mathf.Min(Screen.width / 960f, Screen.height / 540f), W = Screen.width / s, H = Screen.height / s;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        Fill(new Rect(0, 0, W, H), new Color(.09f, .11f, .17f), 0);
        float x = (W - 960) / 2, y = (H - 540) / 2;
        var gold = new Color(.75f, .5f, .2f); var purple = new Color(.42f, .32f, .68f); var teal = new Color(.12f, .48f, .55f);

        Fill(new Rect(x + 24, y + 14, 200, 512), card, 14);
        Text(x + 42, y + 24, 180, 40, "Cửa Hàng", 26, accent);
        string[] cats = { "$  Vật phẩm đề cử", "◎  Vé quay", "▲  Siêu xe", "★  Khung hồ sơ" };
        for (int i = 0; i < 4; i++) if (Button(new Rect(x + 34, y + 82 + i * 54, 180, 44), cats[i], cat == i, 15)) { cat = i; shopScroll = Vector2.zero; note = ""; }

        var left = DateTime.Today.AddDays(1) - DateTime.Now;
        Text(x + 240, y + 18, 280, 32, $"Làm mới sau: {left.Hours} giờ {left.Minutes} phút", 14, soft);
        Fill(new Rect(x + 560, y + 18, 150, 32), card, 16); Text(x + 560, y + 18, 150, 32, $"● {coins:N0} xu", 16, accent, TextAnchor.MiddleCenter);
        Fill(new Rect(x + 720, y + 18, 120, 32), card, 16); Text(x + 720, y + 18, 120, 32, $"◎ {spins} vé", 16, Color.white, TextAnchor.MiddleCenter);
        if (Button(new Rect(x + 896, y + 14, 40, 40), "✕", false, 20)) { note = ""; if (fromRoad) Toggle(); else page = 0; return; }

        string[] tabs = { "Tất cả", "Chưa sở hữu" };
        for (int i = 0; i < 2; i++) if (Button(new Rect(x + 240 + i * 160, y + 62, 150, 34), tabs[i], shopTab == i)) shopTab = i;

        shopScroll = GUI.BeginScrollView(new Rect(x + 240, y + 108, 696, 390), shopScroll, new Rect(0, 0, 672, 200 * Mathf.Max(2, (cars.Length + frameNames.Length + 7) / 4 + 1)));
        int n = 0;
        if (cat == 0) { // quà mỗi ngày
            bool taken = PlayerPrefs.GetString("gift") == Today;
            if (Item(n++, teal, "Quà hằng ngày", taken ? "Đã nhận hôm nay" : "1 vé quay", taken ? "✓" : "Miễn phí", null, "♥") && !taken) {
                spins++; PlayerPrefs.SetString("gift", Today); note = "Nhận được 1 vé"; Save();
            }
        }
        if (cat <= 1) {
            int[] amount = { 1, 5, 10 }, price = { SpinCost, 1300, 2400 };
            for (int i = 0; i < 3; i++)
                if (Item(n++, gold, $"Vé quay x{amount[i]}", i == 0 ? "Quay 1 siêu xe" : "Rẻ hơn mua lẻ", $"● {price[i]:N0}", null, "◎") && Pay(price[i])) {
                    spins += amount[i]; note = $"Đã mua {amount[i]} vé"; Save();
                }
        }
        if (cat == 0 || cat == 2) foreach (var c in cars) {
            bool has = owned.Contains(c.name);
            if (has && shopTab == 1) continue;
            thumbs.TryGetValue(c.name, out var pic);
            if (Item(n++, purple, c.name, has ? "Đã sở hữu" : "Số lượng: 1", has ? "✓" : "● 2.000", pic, "▲") && !has && Pay(2000)) {
                owned.Add(c.name); note = "Đã mua xe " + c.name; Save();
            }
        }
        if (cat == 0 || cat == 3) for (int i = 0; i < frameNames.Length; i++) {
            bool has = i == 0 || PlayerPrefs.GetInt("hasframe" + i) == 1, use = PlayerPrefs.GetInt("frame") == i;
            if (has && shopTab == 1) continue;
            if (Item(n++, frameColors[i] * .8f + new Color(0, 0, 0, .2f), frameNames[i], use ? "Đang dùng" : has ? "Bấm để dùng" : "Màu ảnh đại diện", has ? "✓" : "● 500", null, "●")) {
                if (has || Pay(500)) { PlayerPrefs.SetInt("hasframe" + i, 1); PlayerPrefs.SetInt("frame", i); note = "Đã đổi khung"; Save(); }
            }
        }
        if (n == 0) Text(0, 0, 600, 40, "Không còn món nào trong mục này", 16, soft);
        GUI.EndScrollView();
        Text(x + 240, y + 502, 696, 28, note, 15, accent);
    }
}
