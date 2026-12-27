using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
public enum Mode { Free, Practice, Challenge }
public class Game : MonoBehaviour {
    [Serializable] public class Point { public float t, x, z, heading, kmh; public int limit; }
    [Serializable] public class Trip { public string mode; public int score; public List<Point> points = new List<Point>(); public List<string> events; }
    public static Game I; public PlayerCar player; public SimConfig cfg; public Mode mode; public bool menu = true; public int aiLevel;
    public readonly Trip trip = new Trip();
    public readonly List<NpcAgent> agents = new List<NpcAgent>();
    public readonly List<string> log = new List<string>();
    public int score = 100; public bool failed; float hazard = -1, nextPoint, started; string file;
    [RuntimeInitializeOnLoadMethod] static void Boot() { Create(); SceneManager.sceneLoaded += (s, m) => Create(); }
    static void Create() => new GameObject("Game").AddComponent<Game>();
    void Awake() {
        I = this; Time.fixedDeltaTime = 0.01f;
        cfg = Resources.Load<SimConfig>("SO_SimConfig"); if (!cfg) cfg = ScriptableObject.CreateInstance<SimConfig>();
        WorldBuilder.Build();
        player = PlayerCar.Create(new Vector3(1.8f, 0.8f, 20));
        for (int i = 0; i < 20; i++) {
            var k = (NpcAgent.Kind)(i % 4);
            float lane = k == NpcAgent.Kind.Motorbike ? 6.2f : i / 4 % 3 == 1 ? 3.45f : 0; // xe máy đi làn ngoài cùng
            NpcAgent.Vehicle(k, i / 4 % 2, 70 + i * 97f, lane);
        }
        for (int i = 0; i < 12; i++)
            NpcAgent.Walker((NpcAgent.Kind)(4 + i % 3), new Vector3(40 + (i / 2) * 60, 0, i % 2 == 0 ? 11 : 589), i % 2 == 0 ? Vector3.back : Vector3.forward);
        foreach (var c in cfg.scenarios) NpcAgent.Walker(c.kind, c.start, c.dir);
        gameObject.AddComponent<Hud>(); gameObject.AddComponent<AiClient>();
        file = Path.Combine(Application.persistentDataPath, $"trip_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        Time.timeScale = 0;
    }
    public void Begin(Mode m) {
        if (m == Mode.Free) Respawn(); // chỉ "Lái tự do" mới đưa xe về chỗ xuất phát
        var sa = FindObjectOfType<SaHinh>(); if (sa) sa.Stop();
        // lượt mới: tính lại điểm, giờ và hành trình
        score = 100; failed = false; hazard = -1; nextPoint = 0; started = Time.time;
        log.Clear(); trip.points.Clear();
        file = Path.Combine(Application.persistentDataPath, $"trip_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        mode = m; menu = false; Time.timeScale = 1;
    }
    public void ToMenu() { Save(); menu = true; Time.timeScale = 0; } // không tải lại màn, xe giữ nguyên chỗ
    void Respawn() {
        player.rb.velocity = player.rb.angularVelocity = Vector3.zero;
        player.transform.SetPositionAndRotation(new Vector3(1.8f, 0.8f, 20), Quaternion.identity);
        player.gear = 1; player.steer = 0;
    }
    public void Penalty(int p, string why, bool fail = false) {
        if (mode == Mode.Free) return;
        score = Mathf.Max(0, score - p); failed |= fail; log.Add($"{(Time.time - started):0}s: {why} (-{p})");
    }
    public void Hazard() { if (hazard < 0) hazard = Time.time; }
    public void Save() { trip.mode = mode.ToString(); trip.score = score; trip.events = log; File.WriteAllText(file, JsonUtility.ToJson(trip)); }
    void OnApplicationQuit() { if (!menu) Save(); }
    void Update() {
        if (menu || Time.timeScale == 0) return;
        if (mode == Mode.Challenge && (Time.time - started) > cfg.challengeSeconds) { Time.timeScale = 0; Save(); }
        float v = player.rb.velocity.magnitude; var t = player.transform;
        if (v > .5f && Time.time >= nextPoint) {
            nextPoint = Time.time + .5f;
            trip.points.Add(new Point { t = (Time.time - started), x = t.position.x, z = t.position.z, heading = t.eulerAngles.y, kmh = v * 3.6f, limit = WorldBuilder.Zone(t.position).limit });
        }
        if (hazard < 0) return;
        float r = Time.time - hazard;
        if (player.Reacting) { Penalty(r > 1.5f ? 10 : r > 1 ? 5 : 0, $"Phản ứng {r:0.0}s"); hazard = -1; }
        else if (r > 4) { Penalty(10, "Không phản ứng"); hazard = -1; }
    }
}