using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
public class PlayerCar : MonoBehaviour {
    public Rigidbody rb; public int gear = 1; public float throttle, brake, steer, clutch;
    public bool Reacting => brake > .1f || Mathf.Abs(steer) > .1f;
    static readonly float[] top = { 20, 0, 30, 55, 85, 120, 170 }; // lùi, N, 1..5 (km/h)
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
        marker = WorldBuilder.Box("Marker", Vector3.zero, new Vector3(6, 1, 12), Color.magenta, null, false).transform;
        cam = Camera.main ? Camera.main : new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = .1f;
        map = new GameObject("MapCam").AddComponent<Camera>(); map.orthographic = true; map.depth = cam.depth + 1;
        cabin.SetActive(false);
    }
    static float Pedal(Joystick j, string path) { var a = j.TryGetChildControl<AxisControl>(path); return a == null ? 0 : Mathf.Clamp01((1 - a.ReadValue()) / 2); }
    void Update() {
        var k = Keyboard.current; var j = Joystick.current; if (k == null) return;
        throttle = k.wKey.isPressed ? 1 : 0; brake = k.sKey.isPressed || k.spaceKey.isPressed ? 1 : 0; clutch = k.leftShiftKey.isPressed ? 1 : 0;
        steer = Mathf.MoveTowards(steer, (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), Time.deltaTime * 2.5f);
        if (j != null) {
            var x = j.TryGetChildControl<AxisControl>(STEER); if (x != null && Mathf.Abs(x.ReadValue()) > .02f) steer = x.ReadValue();
            throttle = Mathf.Max(throttle, Pedal(j, GAS)); brake = Mathf.Max(brake, Pedal(j, BRAKE)); clutch = Mathf.Max(clutch, Pedal(j, CLUTCH));
        }
        if (clutch > .5f) {
            if (k.eKey.wasPressedThisFrame && gear < 5) gear++;
            if (k.qKey.wasPressedThisFrame && gear > -1 && (gear > 0 || rb.velocity.magnitude < 1)) gear--;
        }
        if (k.vKey.wasPressedThisFrame) { first = !first; cabin.SetActive(first); body.SetActive(!first); }
    }
    void FixedUpdate() {
        float dt = Time.fixedDeltaTime, v = Vector3.Dot(rb.velocity, transform.forward);
        if (gear != 0 && clutch < .5f && Mathf.Abs(v) * 3.6f < top[gear + 1]) v += (gear < 0 ? -1 : 1) * throttle * 3 * dt;
        v = Mathf.MoveTowards(v, 0, (brake * 8.5f + .15f + .0008f * v * v) * dt);
        float yaw = v / 2.6f * Mathf.Tan(steer * 32 * Mathf.Deg2Rad), max = 8 / Mathf.Max(Mathf.Abs(v), 1);
        rb.angularVelocity = Vector3.up * Mathf.Clamp(yaw, -max, max);
        rb.velocity = transform.forward * v + Vector3.up * rb.velocity.y;
    }
    void LateUpdate() {
        var t = transform;
        cam.transform.position = t.TransformPoint(first ? new Vector3(-.38f, .55f, .05f) : new Vector3(0, 3, -8));
        cam.transform.rotation = t.rotation * Quaternion.Euler(first ? 5 : 12, 0, 0);
        wheel.localRotation = Quaternion.Euler(0, 0, -steer * 180) * Quaternion.Euler(70, 0, 0);
        dash.text = $"{rb.velocity.magnitude * 3.6f:0} km/h";
        marker.SetPositionAndRotation(new Vector3(t.position.x, 60, t.position.z), t.rotation);
        bool full = Time.timeScale == 0;
        map.rect = full ? new Rect(.55f, .05f, .43f, .9f) : new Rect(.01f, .02f, .18f, .3f);
        map.orthographicSize = full ? 330 : 150;
        map.transform.position = full ? new Vector3(200, 200, 300) : new Vector3(t.position.x, 200, t.position.z);
        map.transform.rotation = Quaternion.Euler(90, full ? 0 : t.eulerAngles.y, 0);
    }
    void OnCollisionEnter(Collision c) {
        var a = c.gameObject.GetComponent<NpcAgent>();
        if ((a == null && c.gameObject.name != "Building" && c.gameObject.name != "Pole") || Time.time < hit) return;
        hit = Time.time + 3;
        bool living = a != null && a.kind >= NpcAgent.Kind.Pedestrian && a.kind <= NpcAgent.Kind.Cow;
        Game.I.Penalty(living ? 50 : 30, living ? "Va chạm người/động vật" : "Va chạm", true);
    }
}