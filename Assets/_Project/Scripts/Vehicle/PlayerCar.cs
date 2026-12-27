using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
public class PlayerCar : MonoBehaviour {
    public Rigidbody rb; public int gear = 1; public float throttle, brake, steer, clutch;
    public bool Reacting => brake > .1f || Mathf.Abs(steer) > .1f;
    static readonly float[] top = { 20, 0, 30, 55, 85, 120, 170 }; // lùi, N, 1..5 (km/h)
    static readonly float[] engineBrake = { 2.5f, 0, 3f, 2.2f, 1.5f, 1f, .6f }; // độ ghì của từng số (m/s²): lùi, N, 1..5
    static readonly float[] accel = { 1.8f, 0, 3.2f, 2.7f, 2.2f, 1.8f, 1.4f }; // sức kéo mỗi số (m/s²): lùi, N, 1..5
    const float GasRise = 1.2f;    // độ lún chân ga bằng phím: nhỏ hơn thì vào ga chậm hơn
    const float SteerSpeed = .7f;  // đánh hết lái mất khoảng 1,4 giây
    const float SteerReturn = 1f;  // trả lái về giữa
    const float WheelTurn = 540;   // vô lăng quay 1,5 vòng mỗi bên
    float keyGas;
    RenderTexture mapTex; bool bigMap;
    Transform interiorWheel; // vô lăng của nội thất Lambo
    static readonly Vector3 wheelAxis = new Vector3(0, -.226f, .974f); // trục cột lái
    float orbit, tilt = 12; // góc camera ngoài xe
    Camera cam, map; bool first; GameObject body, cabin; Transform wheel, marker; TextMesh dash; float hit;
    // Trục G29: kiểm tra lại bằng Window > Analysis > Input Debugger
    const string STEER = "stick/x", GAS = "z", BRAKE = "rz", CLUTCH = "stick/y";
    public static PlayerCar Create(Vector3 pos) {
        var g = new GameObject("Player"); g.transform.position = pos;
        var c = g.AddComponent<PlayerCar>(); c.Build(); return c;
    }
    GameObject Part(Transform p, Vector3 pos, Vector3 size, Color c, PrimitiveType t = PrimitiveType.Cube) => WorldBuilder.Box("Part", pos, size, c, p, false, t);
    void Build() {
        rb = gameObject.AddComponent<Rigidbody>(); rb.mass = 1200; rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        var col = gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(1.8f, 1.2f, 4.5f);
        col.material = new PhysicMaterial { dynamicFriction = 0, staticFriction = 0, frictionCombine = PhysicMaterialCombine.Minimum };
        body = new GameObject("Body"); body.transform.SetParent(transform, false);
        Part(body.transform, Vector3.zero, new Vector3(1.8f, .7f, 4.5f), Color.red);
        Part(body.transform, new Vector3(0, .6f, -.3f), new Vector3(1.7f, .5f, 2.2f), Color.red);
        if (NpcAgent.AddModel("Player", body.transform, 4.5f, false, -.6f))
            foreach (Transform c in body.transform) if (c.name == "Part") c.GetComponent<Renderer>().enabled = false;
        cabin = new GameObject("Cabin"); cabin.transform.SetParent(transform, false); var t = cabin.transform;
        Part(t, new Vector3(0, .1f, 1), new Vector3(1.7f, .25f, .4f), Color.black);
        Part(t, new Vector3(0, -.2f, 1.6f), new Vector3(1.7f, .05f, 1.2f), Color.red);
        foreach (var x in new[] { -.85f, .85f }) Part(t, new Vector3(x, .6f, .8f), new Vector3(.08f, .9f, .08f), Color.black);
        wheel = Part(t, new Vector3(-.38f, .2f, .68f), new Vector3(.36f, .02f, .36f), Color.gray, PrimitiveType.Cylinder).transform;
        for (int i = 0; i < 3; i++) Part(t, new Vector3(-.55f + i * .17f, -.3f, .8f), new Vector3(.09f, .16f, .04f), Color.gray); // côn, phanh, ga
        Part(t, new Vector3(0, -.05f, .5f), new Vector3(.06f, .14f, .06f), Color.gray, PrimitiveType.Cylinder);
        dash = WorldBuilder.Text("0", new Vector3(-.1f, .28f, .85f), .012f, Color.green, t);
        LoadInterior(t);
        marker = WorldBuilder.Box("Marker", Vector3.zero, new Vector3(6, 1, 12), Color.magenta, null, false).transform;
        cam = Camera.main ? Camera.main : new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = .1f;
        map = new GameObject("MapCam").AddComponent<Camera>(); map.orthographic = true; map.depth = cam.depth + 1;
        mapTex = new RenderTexture(1024, 1024, 24); map.targetTexture = mapTex;
        map.clearFlags = CameraClearFlags.SolidColor; map.backgroundColor = new Color(.25f, .5f, .2f);
        map.gameObject.AddComponent<NoFog>();
        cabin.SetActive(false);
        gameObject.AddComponent<CarEffects>(); // bánh quay, đèn phanh
    }
    // Nội thất: đặt file tại Assets/Resources/Interior/Interior.fbx (không có thì giữ cabin khối hộp)
    void LoadInterior(Transform t) {
        var prefab = Resources.Load<GameObject>("Interior/Interior");
        if (!prefab) return;
        var m = Instantiate(prefab, t, false);
        var rs = m.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) { Destroy(m); return; }
        foreach (var r in t.GetComponentsInChildren<Renderer>()) // ẩn cabin khối hộp, giữ đồng hồ tốc độ
            if (r.name == "Part") r.enabled = false;
        foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (var r in m.GetComponentsInChildren<Renderer>()) Paint(r);
        dash.GetComponent<Renderer>().enabled = false; // tốc độ đã có ở khung góc phải
        m.transform.localPosition = new Vector3(-.05f, -.28f, .1f); // căn theo ghế lái: trái/phải, cao/thấp, trước/sau
        SetupWheel(t, m);
        SetupMirror(t, m);
    }
    // Gom các mảnh SteeringWheel vào một trục quay đặt giữa vô lăng
    void SetupWheel(Transform t, GameObject m) {
        // vô lăng nằm ở file riêng SteeringWheel.obj
        var prefab = Resources.Load<GameObject>("Interior/SteeringWheel");
        if (!prefab) { Debug.LogWarning("Thiếu Resources/Interior/SteeringWheel.obj"); return; }
        var wheelModel = Instantiate(prefab, m.transform, false);
        var parts = new System.Collections.Generic.List<Renderer>(wheelModel.GetComponentsInChildren<Renderer>());
        if (parts.Count == 0) return;
        var b = parts[0].bounds; float best = 0;
        foreach (var r in parts) {
            Paint(r);
            if (r.bounds.size.sqrMagnitude > best) { best = r.bounds.size.sqrMagnitude; b = r.bounds; } // mảnh lớn nhất: vành vô lăng
        }
        interiorWheel = new GameObject("WheelPivot").transform;
        interiorWheel.SetParent(t, false);
        interiorWheel.position = b.center;
        foreach (var r in parts) r.transform.SetParent(interiorWheel, true);
    }
    // Gương trong: camera nhìn ra sau, ảnh lật trái phải như gương thật
    void SetupMirror(Transform t, GameObject m) {
        var center = new Vector3(-.06f, .525f, .5f);
        foreach (var r in m.GetComponentsInChildren<Renderer>())
            if (r.name.Contains("Rear_mirror")) { center = t.InverseTransformPoint(r.bounds.center); center.z = t.InverseTransformPoint(r.bounds.min).z - .005f; }
        var tex = new RenderTexture(512, 160, 24);
        var back = new GameObject("MirrorCam").AddComponent<Camera>(); // nằm trong Cabin nên chỉ chạy khi nhìn từ trong xe
        back.transform.SetParent(t, false);
        back.transform.localPosition = new Vector3(0, 1, -2.6f);
        back.transform.localRotation = Quaternion.Euler(3, 180, 0);
        back.fieldOfView = 22; back.nearClipPlane = .3f; back.depth = -10; back.targetTexture = tex;
        var glass = GameObject.CreatePrimitive(PrimitiveType.Quad); glass.name = "MirrorGlass";
        Destroy(glass.GetComponent<Collider>());
        glass.transform.SetParent(t, false);
        glass.transform.localPosition = center;
        glass.transform.localRotation = Quaternion.LookRotation(center - new Vector3(-.38f, .55f, .05f)); // xoay về mắt người lái
        glass.transform.localScale = new Vector3(.15f, .047f, 1);
        var shader = Shader.Find("Unlit/Texture");
        var mat = shader ? new Material(shader) : glass.GetComponent<Renderer>().material;
        mat.mainTexture = tex;
        mat.mainTextureScale = new Vector2(-1, 1); mat.mainTextureOffset = new Vector2(1, 0);
        glass.GetComponent<Renderer>().material = mat;
    }
    // Tự gán màu và texture theo tên bộ phận, không phụ thuộc Unity đọc file .mtl
    static void Paint(Renderer r) {
        var mats = r.materials;
        for (int i = 0; i < mats.Length; i++) {
            var m = mats[i];
            string id = r.name + " " + m.name, tex = null;
            var c = Color.white;
            float gloss = .2f;
            if (id.Contains("Darker_Metal")) c = Gray(.12f);
            else if (id.Contains("Dark_Metal")) c = Gray(.25f);
            else if (id.Contains("Floor_Grid")) c = Gray(.14f);
            else if (id.Contains("Glossy_Black")) { c = Gray(.02f); gloss = .7f; }
            else if (id.Contains("Mirror")) { c = Gray(.6f); gloss = .9f; }
            else if (id.Contains("Display")) tex = "tex_13";
            else if (id.Contains("Sticker")) tex = "tex_14";
            else if (id.Contains("_Mesh_") || m.name.StartsWith("Mesh")) tex = "tex_10";
            else tex = "tex_9"; // da, táp-lô, vô lăng, logo ghế
            var t = tex == null ? null : Resources.Load<Texture2D>("Interior/" + tex);
            if (tex != null && !t) { Debug.LogWarning("Thiếu ảnh Resources/Interior/" + tex); c = Gray(.15f); }
            m.color = c; m.mainTexture = t;
            m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", 0);
            if (tex == "tex_10") m.mainTextureScale = new Vector2(.79f, 2.71f);
            if (tex == "tex_13" && t) { // màn hình đồng hồ tự phát sáng
                m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", Color.white);
            }
        }
        r.materials = mats;
    }
    static Color Gray(float v) => new Color(v, v, v);
    static float Pedal(Joystick j, string path) { var a = j.TryGetChildControl<AxisControl>(path); return a == null ? 0 : Mathf.Clamp01((1 - a.ReadValue()) / 2); }
    void Update() {
        var k = Keyboard.current; var j = Joystick.current; if (k == null) return;
        keyGas = Mathf.MoveTowards(keyGas, k.wKey.isPressed ? 1 : 0, Time.deltaTime * (k.wKey.isPressed ? GasRise : 5)); // nhả ga thì về nhanh
        throttle = keyGas; brake = k.sKey.isPressed || k.spaceKey.isPressed ? 1 : 0; clutch = k.leftShiftKey.isPressed ? 1 : 0;
        float turn = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
        steer = Mathf.MoveTowards(steer, turn, Time.deltaTime * (turn == 0 ? SteerReturn : SteerSpeed));
        if (j != null) {
            var x = j.TryGetChildControl<AxisControl>(STEER); if (x != null && Mathf.Abs(x.ReadValue()) > .02f) steer = x.ReadValue();
            throttle = Mathf.Max(throttle, Pedal(j, GAS)); brake = Mathf.Max(brake, Pedal(j, BRAKE)); clutch = Mathf.Max(clutch, Pedal(j, CLUTCH));
        }
        if (k.mKey.wasPressedThisFrame) bigMap = !bigMap;
        if (clutch > .5f) {
            if (k.eKey.wasPressedThisFrame && gear < 5) gear++;
            if (k.qKey.wasPressedThisFrame && gear > -1 && (gear > 0 || rb.velocity.magnitude < 1)) gear--;
        }
        if (k.vKey.wasPressedThisFrame) { first = !first; cabin.SetActive(first); body.SetActive(!first); }
    }
    void FixedUpdate() {
        float dt = Time.fixedDeltaTime, v = Vector3.Dot(rb.velocity, transform.forward);
        if (gear != 0 && clutch < .5f && Mathf.Abs(v) * 3.6f < top[gear + 1]) v += (gear < 0 ? -1 : 1) * throttle * accel[gear + 1] * dt;
        // Hộp số ghì lại: đang cài số, không đạp côn. Nhả ga càng nhiều, số càng thấp thì ghì càng mạnh
        if (gear != 0 && clutch < .5f) {
            float max0 = top[gear + 1], kmh = Mathf.Abs(v) * 3.6f;
            float drag = engineBrake[gear + 1] * Mathf.Clamp(kmh / max0, .2f, 1) * (1 - Mathf.Clamp01(throttle));
            if (kmh > max0 + 1) drag += 4; // về số thấp khi đang chạy nhanh: ghì mạnh
            v = Mathf.MoveTowards(v, 0, drag * dt);
        }
        v = Mathf.MoveTowards(v, 0, (brake * 8.5f + .15f + .0008f * v * v) * dt);
        float yaw = v / 2.6f * Mathf.Tan(steer * 32 * Mathf.Deg2Rad), max = 8 / Mathf.Max(Mathf.Abs(v), 1);
        rb.angularVelocity = Vector3.up * Mathf.Clamp(yaw, -max, max);
        // Lên / xuống cầu vượt: giữ xe theo độ cao mặt cầu và nghiêng thân xe
        float vy = rb.velocity.y, h = WorldBuilder.HeightAt(rb.position);
        if (h > .01f) vy = Mathf.Clamp((h + .6f - rb.position.y) / dt, -8, 8);
        float slope = (WorldBuilder.HeightAt(rb.position + transform.forward * 1.5f) - WorldBuilder.HeightAt(rb.position - transform.forward * 1.5f)) / 3;
        var tilt3 = Quaternion.Euler(-Mathf.Atan(slope) * Mathf.Rad2Deg, 0, 0);
        body.transform.localRotation = cabin.transform.localRotation = tilt3;
        rb.velocity = transform.forward * v + Vector3.up * vy;
    }
    void LateUpdate() {
        var t = transform;
        var ms = Mouse.current;
        if (!first && ms != null && ms.rightButton.isPressed) { // giữ chuột phải để xoay
            var move = ms.delta.ReadValue(); orbit += move.x * .25f; tilt = Mathf.Clamp(tilt - move.y * .15f, 5, 60);
        }
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) { orbit = 0; tilt = 12; }
        if (first) {
            cam.transform.position = cabin.transform.TransformPoint(new Vector3(-.38f, .55f, .05f));
            cam.transform.rotation = cabin.transform.rotation * Quaternion.Euler(5, 0, 0);
        } else {
            var rot = Quaternion.Euler(tilt, t.eulerAngles.y + orbit, 0);
            cam.transform.position = t.position + Vector3.up + rot * new Vector3(0, 0, -8.5f);
            cam.transform.rotation = rot;
        }
        wheel.localRotation = Quaternion.Euler(0, 0, -steer * WheelTurn) * Quaternion.Euler(70, 0, 0);
        if (interiorWheel) interiorWheel.localRotation = Quaternion.AngleAxis(-steer * WheelTurn, wheelAxis);
        dash.text = $"{rb.velocity.magnitude * 3.6f:0} km/h";
        marker.SetPositionAndRotation(new Vector3(t.position.x, 60, t.position.z), t.rotation);
        bool full = bigMap || Time.timeScale == 0;
        map.orthographicSize = full ? 1020 : 130;
        map.transform.position = full ? new Vector3(200, 200, 300) : new Vector3(t.position.x, 200, t.position.z);
        map.transform.rotation = Quaternion.Euler(90, full ? 0 : t.eulerAngles.y, 0);
        marker.localScale = full ? new Vector3(14, 1, 24) : new Vector3(6, 1, 12);
    }
    void OnGUI() {
        if (Profile.Visible) return; // đang mở menu thì ẩn bản đồ
        Rect r;
        if (Time.timeScale == 0) { float d = Mathf.Min(Screen.width * .4f, Screen.height * .85f); float x = Mathf.Max(Screen.width - d - 20, Screen.width * .5f + 270); // không đè lên nút "Về menu"
            d = Mathf.Min(d, Screen.width - x - 10); r = new Rect(x, (Screen.height - d) / 2, d, d); }
        else if (bigMap) { float d = Screen.height * .85f; r = new Rect((Screen.width - d) / 2, (Screen.height - d) / 2, d, d); }
        else { float d = Screen.height * .24f; r = new Rect(20, 14, d, d); } // góc trên bên trái
        float half = r.width / 2;
        GUI.DrawTexture(r, mapTex, ScaleMode.StretchToFill, true, 0, Color.white, 0, half); // cắt tròn
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Color.white, 3, half); // viền
        if (!bigMap && Time.timeScale > 0) { // chữ N xoay theo hướng xe, chấm ở giữa là xe
            float a = -transform.eulerAngles.y * Mathf.Deg2Rad;
            var n = r.center + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * (half - 14);
            var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18, fontStyle = FontStyle.Bold };
            st.normal.textColor = st.hover.textColor = Color.white;
            GUI.DrawTexture(new Rect(n.x - 11, n.y - 11, 22, 22), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0, 0, 0, .65f), 0, 11);
            GUI.Label(new Rect(n.x - 12, n.y - 13, 24, 26), "N", st);
            GUI.DrawTexture(new Rect(r.center.x - 6, r.center.y - 6, 12, 12), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1f, .5f, .08f), 0, 6);
        }
        if (Time.timeScale > 0 && GUI.Button(r, GUIContent.none, GUIStyle.none)) bigMap = !bigMap; // lúc tạm dừng bản đồ không bắt chuột
    }
    void OnCollisionEnter(Collision c) {
        var a = c.gameObject.GetComponent<NpcAgent>();
        if ((a == null && c.gameObject.name != "Building" && c.gameObject.name != "Pole") || Time.time < hit) return;
        hit = Time.time + 3;
        bool living = a != null && a.kind >= NpcAgent.Kind.Pedestrian && a.kind <= NpcAgent.Kind.Cow;
        Game.I.Penalty(living ? 50 : 30, living ? "Va chạm người/động vật" : "Va chạm", true);
    }
}

// Tắt sương khi vẽ bản đồ
public class NoFog : MonoBehaviour {
    bool fog;
    void OnPreRender() { fog = RenderSettings.fog; RenderSettings.fog = false; }
    void OnPostRender() { RenderSettings.fog = fog; }
}