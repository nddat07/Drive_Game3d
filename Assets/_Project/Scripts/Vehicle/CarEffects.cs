using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CarEffects : MonoBehaviour {
    class Wheel { public Transform pivot; public float radius, spin; public bool front; }
    readonly List<Wheel> wheels = new List<Wheel>();
    readonly List<GameObject> lights = new List<GameObject>();
    PlayerCar car;
    // Z/X: xi nhan trái/phải, H: đèn khẩn cấp, J: đèn cos
    public bool left, right, hazard, lowBeam;
    readonly List<System.Action<bool>> leftSignals = new List<System.Action<bool>>(), rightSignals = new List<System.Action<bool>>(), beams = new List<System.Action<bool>>();
    static bool Blink => Mathf.Repeat(Time.time, .8f) < .4f;

    void Start() {
        car = GetComponent<PlayerCar>();
        var body = transform.Find("Body");
        FindWheels(body);
        SetupLamps(body);
    }

    // Dùng chính các cụm đèn của mô hình Lambo (Lambogini.fbx). Không tìm thấy thì dùng khối hộp.
    void SetupLamps(Transform body) {
        var amber = new Color(1f, .55f, 0); var white = new Color(1f, .97f, .85f);
        // xi nhan: vạch LED trước, vạch LED đuôi, đèn hông
        foreach (var id in new[] { "084", "152", "317", "332", "082", "137" }) {
            var r = Find(body, "ChassisLight." + id);
            if (!r) continue;
            AddSignal(body, r, amber);
            if (id == "317" || id == "332") AddRearBar(body, r, amber);
        }
        if (leftSignals.Count == 0)
            foreach (var z in new[] { -2.28f, 2.28f })
                foreach (var x in new[] { -.82f, .82f })
                    AddSignal(body, Lens(body, new Vector3(x, .05f, z), new Vector3(.2f, .12f, .06f), amber), amber);

        // đèn phanh: đặt ngay trên vạch xi nhan đuôi để không che nhau
        foreach (var id in new[] { "317", "332" }) {
            var r = Find(body, "ChassisLight." + id);
            if (r) AddLight(body, body.InverseTransformPoint(r.bounds.center) + new Vector3(0, .09f, 0));
        }
        if (lights.Count == 0)
            foreach (var x in new[] { -.65f, .65f }) AddLight(body, new Vector3(x, .05f, -2.27f));

        // đèn cos: bốn bóng pha
        var heads = new List<Renderer>();
        foreach (var id in new[] { "649", "546" }) {
            var r = Find(body, "ChassisLight." + id);
            if (r) heads.Add(r);
        }
        if (heads.Count == 0)
            foreach (var x in new[] { -.55f, .55f }) heads.Add(Lens(body, new Vector3(x, 0, 2.28f), new Vector3(.3f, .1f, .05f), white));
        foreach (var r in heads) beams.Add(Glow(r, white));

        var front = transform.InverseTransformPoint(heads[0].bounds.center);
        foreach (var x in new[] { -.65f, .65f }) {
            // nguồn sáng gắn vào xe (không gắn vào Body) để vẫn chiếu khi nhìn từ trong xe
            var g = new GameObject("LowBeam"); g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(x, front.y, 2.35f);
            g.transform.localRotation = Quaternion.Euler(8, 0, 0); // cos: chúc xuống
            var l = g.AddComponent<Light>();
            l.type = LightType.Spot; l.spotAngle = 55; l.range = 30; l.intensity = 3; l.color = new Color(1f, .95f, .8f);
            l.renderMode = LightRenderMode.ForcePixel;
            beams.Add(g.SetActive);
        }
        foreach (var list in new[] { leftSignals, rightSignals, beams })
            foreach (var set in list) set(false);
    }

    static Renderer Find(Transform body, string name) {
        foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            if (r.name == name) return r;
        return null;
    }

    static Material Emit(Color c) {
        var shader = Shader.Find("Unlit/Color"); // sáng rực, không bị bóng che
        return new Material(shader ? shader : Shader.Find("Standard")) { color = c };
    }

    // Đổi vật liệu của bộ phận sang màu phát sáng, tắt thì trả lại vật liệu gốc
    static System.Action<bool> Glow(Renderer r, Color c) {
        var off = r.sharedMaterials;
        var on = new Material[off.Length];
        var m = Emit(c);
        for (int i = 0; i < on.Length; i++) on[i] = m;
        return lit => r.sharedMaterials = lit ? on : off;
    }

    void AddSignal(Transform body, Renderer r, Color c) {
        var glow = Glow(r, c);
        var g = new GameObject("SignalGlow"); g.transform.SetParent(body, false);
        g.transform.position = r.bounds.center;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.range = 1; l.intensity = 2;
        var list = body.InverseTransformPoint(r.bounds.center).x < 0 ? leftSignals : rightSignals;
        list.Add(lit => { glow(lit); g.SetActive(lit); });
    }

    // Vạch LED đuôi nằm thụt sau kính đèn: thêm thanh vàng nhô ra ngoài để thấy rõ như đèn trước
    void AddRearBar(Transform body, Renderer strip, Color c) {
        var b = strip.bounds;
        var p = body.InverseTransformPoint(b.center);
        float back = p.z - b.size.z / 2 - .07f; // nếu còn bị che thì tăng .07
        var bar = Lens(body, new Vector3(p.x, p.y, back), new Vector3(b.size.x, .045f, .02f), c).gameObject;
        (p.x < 0 ? leftSignals : rightSignals).Add(bar.SetActive);
    }

    Renderer Lens(Transform body, Vector3 pos, Vector3 size, Color c)
        => WorldBuilder.Box("Lens", pos, size, c, body, false).GetComponent<Renderer>();

    // Gom mọi bộ phận có chữ "wheel" theo 4 góc xe, mỗi góc một trục quay
    void FindWheels(Transform body) {
        var groups = new Dictionary<int, List<Renderer>>();
        foreach (var r in body.GetComponentsInChildren<Renderer>()) {
            var n = r.name.ToLower();
            if (!n.Contains("wheel") || n.Contains("steering")) continue;
            var p = body.InverseTransformPoint(r.bounds.center);
            int key = (p.x > 0 ? 1 : 0) + (p.z > 0 ? 2 : 0);
            if (!groups.ContainsKey(key)) groups[key] = new List<Renderer>();
            groups[key].Add(r);
        }
        foreach (var g in groups) {
            var b = g.Value[0].bounds;
            foreach (var r in g.Value) b.Encapsulate(r.bounds);
            var pivot = new GameObject("WheelPivot").transform;
            pivot.SetParent(body, false);
            pivot.position = b.center;
            foreach (var r in g.Value) r.transform.SetParent(pivot, true);
            wheels.Add(new Wheel { pivot = pivot, radius = Mathf.Max(.1f, b.extents.y), front = g.Key >= 2 });
        }
    }

    void AddLight(Transform body, Vector3 pos) {
        var g = WorldBuilder.Box("Brake", pos, new Vector3(.4f, .08f, .05f), Color.red, body, false);
        var shader = Shader.Find("Unlit/Color"); // sáng rực, không bị bóng che
        if (shader) g.GetComponent<Renderer>().material = new Material(shader) { color = new Color(1f, .05f, .05f) };
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = Color.red; l.range = 4; l.intensity = 3;
        g.SetActive(false);
        lights.Add(g);
    }

    void Update() {
        var k = Keyboard.current;
        if (k != null && !Game.I.menu && Time.timeScale > 0) {
            if (k.zKey.wasPressedThisFrame) { left = !left; right = false; }
            if (k.xKey.wasPressedThisFrame) { right = !right; left = false; }
            if (k.hKey.wasPressedThisFrame) hazard = !hazard;
            if (k.jKey.wasPressedThisFrame) lowBeam = !lowBeam;
        }
        foreach (var set in leftSignals) set((left || hazard) && Blink);
        foreach (var set in rightSignals) set((right || hazard) && Blink);
        foreach (var set in beams) set(lowBeam);
        float v = Vector3.Dot(car.rb.velocity, transform.forward);
        foreach (var w in wheels) {
            w.spin = Mathf.Repeat(w.spin + v / w.radius * Mathf.Rad2Deg * Time.deltaTime, 360);
            w.pivot.localRotation = Quaternion.Euler(0, w.front ? car.steer * 32 : 0, 0) * Quaternion.Euler(w.spin, 0, 0);
        }
        bool on = car.brake > .1f && Mathf.Repeat(Time.time, .3f) < .18f; // nháy khi phanh
        foreach (var l in lights) l.SetActive(on);
    }

    // Đèn báo trên màn hình, nhìn được cả khi ngồi trong xe
    void OnGUI() {
        if (Game.I.menu || Time.timeScale == 0) return;
        float x = Screen.width - 270, y = Screen.height - 195;
        GUI.color = (left || hazard) && Blink ? Color.green : Color.gray;
        GUI.Box(new Rect(x, y, 60, 30), "◄");
        GUI.color = lowBeam ? Color.green : Color.gray;
        GUI.Box(new Rect(x + 70, y, 120, 30), "COS (J)");
        GUI.color = (right || hazard) && Blink ? Color.green : Color.gray;
        GUI.Box(new Rect(x + 200, y, 60, 30), "►");
        GUI.color = Color.white;
    }
}