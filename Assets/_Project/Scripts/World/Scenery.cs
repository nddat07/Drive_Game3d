using System.Collections.Generic;
using UnityEngine;

public static class Scenery {
    static Dictionary<Color, Material> mats;

    static Material Mat(Color c) {
        if (!mats.TryGetValue(c, out var m)) {
            var t = GameObject.CreatePrimitive(PrimitiveType.Cube);
            m = new Material(t.GetComponent<Renderer>().sharedMaterial) { color = c, enableInstancing = true };
            m.SetFloat("_Glossiness", .15f);
            Object.Destroy(t);
            mats[c] = m;
        }
        return m;
    }
    static GameObject P(PrimitiveType t, Vector3 pos, Vector3 size, Color c, bool solid = false) {
        var g = GameObject.CreatePrimitive(t);
        g.transform.position = pos; g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        if (!solid) Object.Destroy(g.GetComponent<Collider>()); else g.name = "Building";
        return g;
    }
    static GameObject Cube(float x, float y, float z, float sx, float sy, float sz, Color c, bool solid = false)
        => P(PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, solid);

    static readonly Color wood = new Color(.4f, .25f, .12f), white = new Color(.93f, .93f, .9f),
        red = new Color(.75f, .15f, .1f), path = new Color(.75f, .68f, .55f), grass = new Color(.2f, .6f, .15f);

    // Lấy ngẫu nhiên một prefab trong Resources/<folder>, co theo chiều cao rồi đặt đáy tại y
    static bool Model(string folder, float x, float y, float z, float height) {
        var list = Resources.LoadAll<GameObject>(folder);
        if (list.Length == 0) return false;
        var m = Object.Instantiate(list[Random.Range(0, list.Length)]);
        foreach (var col in m.GetComponentsInChildren<Collider>()) Object.Destroy(col);
        if (m.GetComponentsInChildren<Renderer>().Length == 0) { Object.Destroy(m); return false; }
        m.transform.Rotate(0, Random.Range(0, 360), 0, Space.World);
        m.transform.localScale *= height / Measure(m).size.y;
        var b = Measure(m);
        m.transform.position += new Vector3(x - b.center.x, y - b.min.y, z - b.center.z);
        return true;
    }
    static Bounds Measure(GameObject m) {
        var rs = m.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
    static void Tree(float x, float z) {
        float s = Random.Range(.8f, 1.4f);
        if (Model("Trees", x, -.05f, z, 5 * s)) return; // cao khoảng 4-7 m
        var leaf = Random.value < .5f ? new Color(.13f, .45f, .16f) : new Color(.25f, .58f, .18f);
        P(PrimitiveType.Cylinder, new Vector3(x, s, z), new Vector3(.35f, s, .35f) , wood);
        P(PrimitiveType.Sphere, new Vector3(x, 2.6f * s, z), Vector3.one * 2.4f * s, leaf);
        P(PrimitiveType.Sphere, new Vector3(x + .5f * s, 3.5f * s, z), Vector3.one * 1.5f * s, leaf);
    }
    static void Tuft(float x, float z) {
        if (Model("Grass", x, -.03f, z, Random.Range(.4f, .8f))) return;
        for (int i = 0; i < 3; i++)
            Cube(x + Random.Range(-.4f, .4f), .25f, z + Random.Range(-.4f, .4f), .08f, Random.Range(.4f, .8f), .08f, grass);
    }

    public static void Build() {
        mats = new Dictionary<Color, Material>();
        Sun();
        Grass();
        Park(130, 150);
        Lake(250, 300);
        GasStation(30, 400);
        School(46, 470);
        for (int i = 0; i < 260; i++) {
            float x = Random.Range(70f, 375f), z = Random.Range(35f, 565f);
            if (Vector2.Distance(new Vector2(x, z), new Vector2(130, 150)) < 45) continue;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(250, 300)) < 65) continue;
            if (x < 385 && z > 372) continue; // chừa sân sa hình
            if (WorldBuilder.OnRoad(x, z, 3)) continue; // không trồng cây giữa đường
            Tree(x, z); Tuft(x + 2, z + 1);
        }
        for (int z = 20; z < 590; z += 14) {
            float x = Random.Range(412f, 440f);
            if (!WorldBuilder.OnRoad(x, z, 3)) Tree(x, z);
        }
    }

    static void Grass() {
        var shader = Resources.Load<Shader>("GrassGloss");
        if (!shader) return;
        var ground = GameObject.Find("Ground");
        if (ground) ground.GetComponent<Renderer>().sharedMaterial = new Material(shader);
        var tuft = Mat(grass); tuft.shader = shader; tuft.SetFloat("_Wind", .25f); // cỏ lay theo gió
    }
    static void Sun() {
        var sun = Object.FindObjectOfType<Light>();
        if (!sun) sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(32, 155, 0);
        sun.color = new Color(1f, .93f, .78f); sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft; sun.shadowStrength = .75f;
        RenderSettings.sun = sun;
        QualitySettings.shadowDistance = 150;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(.75f, .84f, .92f);
        RenderSettings.fogStartDistance = 150; RenderSettings.fogEndDistance = 600;
    }

    static void Park(float x, float z) {
        Cube(x, 0, z, 70, .02f, 4, path);
        Cube(x, 0, z, 4, .02f, 70, path);
        P(PrimitiveType.Cylinder, new Vector3(x, .4f, z), new Vector3(9, .4f, 9), white);
        P(PrimitiveType.Cylinder, new Vector3(x, .85f, z), new Vector3(8, .06f, 8), new Color(.3f, .65f, .9f));
        P(PrimitiveType.Cylinder, new Vector3(x, 1.8f, z), new Vector3(.8f, 1, .8f), white);
        foreach (var dx in new[] { -1f, 1f })
            foreach (var dz in new[] { -1f, 1f }) {
                Cube(x + dx * 10, .5f, z + dz * 4, 3, .2f, .8f, wood);
                for (int i = 0; i < 25; i++) {
                    var c = Random.value < .5f ? new Color(.95f, .3f, .45f) : new Color(1f, .8f, .1f);
                    P(PrimitiveType.Sphere, new Vector3(x + dx * Random.Range(5f, 14f), .25f, z + dz * Random.Range(7f, 16f)), Vector3.one * .45f, c);
                }
                Tree(x + dx * 24, z + dz * 24); Tree(x + dx * 24, z + dz * 10); Tree(x + dx * 10, z + dz * 24);
            }
    }

    static void Lake(float x, float z) {
        P(PrimitiveType.Cylinder, new Vector3(x, -.01f, z), new Vector3(100, .015f, 70), path);
        var list = Resources.LoadAll<GameObject>("Water");
        if (list.Length > 0) {
            var m = Object.Instantiate(list[0]); // co cho vừa hồ 92 x 62
            foreach (var col in m.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            var size = Measure(m).size;
            m.transform.localScale = Vector3.Scale(m.transform.localScale, new Vector3(92 / size.x, 1, 62 / size.z));
            var b = Measure(m);
            m.transform.position += new Vector3(x - b.center.x, .04f - b.max.y, z - b.center.z);
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.gameObject.AddComponent<Water>(); // làm sóng chuyển động
        } else {
            var water = P(PrimitiveType.Cylinder, new Vector3(x, .01f, z), new Vector3(92, .02f, 62), new Color(.1f, .45f, .7f));
            water.AddComponent<Water>();
        }
        for (int i = 0; i < 90; i++) {
            float a = i * Mathf.PI * 2 / 90;
            float cx = Mathf.Cos(a), sz = Mathf.Sin(a);
            Tuft(x + cx * 52, z + sz * 37);
            if (i % 9 == 0) Tree(x + cx * 60, z + sz * 45);
            if (i % 7 == 0 && !Model("Rocks", x + cx * 47, -.05f, z + sz * 32, Random.Range(.7f, 1.3f))) P(PrimitiveType.Sphere, new Vector3(x + cx * 47, .2f, z + sz * 32), new Vector3(1.8f, .9f, 1.4f), Color.gray);
        }
    }

    static void GasStation(float x, float z) {
        Cube(x - 4, 0, z, 30, .02f, 24, new Color(.4f, .4f, .42f));
        foreach (var dx in new[] { -5f, 5f })
            foreach (var dz in new[] { -7f, 7f }) Cube(x + dx, 2.5f, z + dz, .5f, 5, .5f, white, true);
        Cube(x, 5.2f, z, 13, .6f, 18, red);
        Cube(x, 4.85f, z, 12, .1f, 17, white);
        foreach (var dz in new[] { -4f, 4f }) {
            Cube(x, .9f, z + dz, 1, 1.8f, 1.6f, red, true);
            Cube(x, 1.4f, z + dz, 1.05f, .5f, 1, white);
        }
        Cube(x + 14, 2, z, 7, 4, 14, white, true);
        WorldBuilder.Text("CÂY XĂNG", new Vector3(x - 6.6f, 5.2f, z), .18f, Color.white, null, 90).transform.rotation = Quaternion.Euler(0, 90, 0);
    }

    static void School(float x, float z) {
        var yellow = new Color(.95f, .78f, .35f);
        Cube(x - 16, 0, z, 22, .02f, 40, path);
        Cube(x, 4.5f, z, 10, 9, 38, yellow, true);
        Cube(x, 9.5f, z, 12, 1, 40, red);
        for (float dz = -15; dz <= 15; dz += 5)
            foreach (var y in new[] { 2.5f, 6.5f })
                Cube(x - 5.05f, y, z + dz, .1f, 1.8f, 2.4f, new Color(.25f, .45f, .65f));
        Cube(x - 5.1f, 1.5f, z, .15f, 3, 3, wood);
        Cube(x - 16, 4, z + 14, .2f, 8, .2f, white);
        Cube(x - 16, 7.3f, z + 15.2f, .05f, 1.4f, 2.2f, red);
        WorldBuilder.Text("TRƯỜNG HỌC", new Vector3(x - 5.3f, 8.3f, z), .22f, red, null, 90);
        for (float dz = -18; dz <= 18; dz += 9) Tree(x - 27, z + dz);
    }
}

// Mặt nước gợn sóng lấp lánh
public class Water : MonoBehaviour {
    Material m;
    void Start() {
        var r = GetComponent<Renderer>();
        m = r.material;
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, true, true);
        for (int i = 0; i < 64; i++)
            for (int j = 0; j < 64; j++) {
                float a = Mathf.Sin((i + j) * Mathf.PI / 8) * .25f, b = Mathf.Sin((i - 2 * j) * Mathf.PI / 16) * .25f;
                tex.SetPixel(i, j, new Color(a + .5f, b + .5f, 1, 1));
            }
        tex.Apply();
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_BumpMap", tex);
        m.SetFloat("_Glossiness", .93f);
        m.SetFloat("_Metallic", .3f);
        m.mainTextureScale = new Vector2(8, 8);
    }
    void Update() { m.mainTextureOffset = new Vector2(Time.time * .03f, Time.time * .02f); }
}