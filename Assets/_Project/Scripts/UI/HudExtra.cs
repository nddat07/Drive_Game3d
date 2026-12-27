using UnityEngine;

public partial class Hud {
    AudioSource engine, beeper; AudioClip beep; float nextBeep;
    static AudioClip Tone(float hz, float sec) {
        var d = new float[(int)(44100 * sec)];
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Sin(2 * Mathf.PI * hz * i / 44100) * .3f;
        var c = AudioClip.Create("tone", d.Length, 1, 44100, false); c.SetData(d, 0); return c;
    }
    void Sound(float v) {
        if (!engine) {
            engine = gameObject.AddComponent<AudioSource>(); engine.clip = Tone(110, 1); engine.loop = true; engine.volume = .3f; engine.Play();
            beeper = gameObject.AddComponent<AudioSource>(); beep = Tone(880, .12f);
        }
        engine.pitch = 1 + v / 15; engine.mute = Time.timeScale == 0;
        if (level > 0 && Time.timeScale > 0 && Time.time > nextBeep) { beeper.PlayOneShot(beep); nextBeep = Time.time + (level == 2 ? .25f : 3); }
    }
    void Menu() {
        float x = Screen.width / 2 - 170, y = Screen.height / 2 - 180;
        GUI.Box(new Rect(x - 20, y - 50, 380, 390), "MÔ PHỎNG LÁI XE 3D");
        string[] names = { "Lái tự do", "Luyện tập (có cảnh báo)", "Thử thách 5 phút" };
        for (int i = 0; i < 3; i++) if (GUI.Button(new Rect(x, y + i * 60, 340, 50), names[i])) Game.I.Begin((Mode)i);
        if (GUI.Button(new Rect(x, y + 180, 340, 50), "Luyện sa hình")) FindObjectOfType<SaHinh>().Begin();
        if (GUI.Button(new Rect(x, y + 250, 340, 50), "Thoát")) Application.Quit();
    }
    void RouteMap() {
        var r = new Rect(Screen.width * .5f, 60, 260, 390); GUI.Box(r, "Hành trình");
        foreach (var p in Game.I.trip.points) {
            GUI.color = p.kmh > p.limit ? Color.red : Color.cyan;
            GUI.DrawTexture(new Rect(r.x + 50 + (p.x + 325) * .17f, r.yMax - 15 - (p.z + 700) * .17f, 4, 4), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;
        if (GUI.Button(new Rect(r.x, r.yMax + 10, r.width, 40), "Về menu")) Game.I.ToMenu();
    }
}