using System.Collections.Generic;
using UnityEngine;

// Mở menu: camera zoom vào xe, linh vật "Bé Sao" hiện ra cùng bụi sao và âm thanh. Đóng menu: trở lại như cũ.
[DefaultExecutionOrder(100)] // chạy sau camera của PlayerCar
public class MascotFx : MonoBehaviour {
    class Dust { public Transform t; public Vector3 vel; public float life, max, size; }
    readonly List<Dust> dust = new List<Dust>();
    Transform pet, wingL, wingR; AudioSource audioSource; AudioClip openSound, closeSound; Material star;
    float blend, age, nextDust; bool shown, hidBody;

    [RuntimeInitializeOnLoadMethod]
    static void Boot() { DontDestroyOnLoad(new GameObject("MascotFx", typeof(MascotFx))); }

    void Awake() {
        audioSource = gameObject.AddComponent<AudioSource>(); audioSource.ignoreListenerPause = true;
        openSound = Chime(new[] { 523f, 659f, 784f, 1047f, 1319f }, .09f);
        closeSound = Chime(new[] { 784f, 523f }, .08f);
        var tex = new Texture2D(64, 64) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 64; x++)
            for (int y = 0; y < 64; y++) { // hình ngôi sao 4 cánh có quầng sáng
                float u = Mathf.Abs(x - 31.5f) / 32, v = Mathf.Abs(y - 31.5f) / 32;
                float a = Mathf.Clamp01(1 - (Mathf.Sqrt(u) + Mathf.Sqrt(v))) * 2 + Mathf.Clamp01(.35f - Mathf.Sqrt(u * u + v * v));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a)));
            }
        tex.Apply();
        star = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
        BuildPet();
    }

    // Tiếng chuông: các nốt nối nhau, ngân rồi tắt dần
    static AudioClip Chime(float[] notes, float gap) {
        var d = new float[(int)(44100 * (notes.Length * gap + .7f))];
        for (int n = 0; n < notes.Length; n++)
            for (int i = 0, start = (int)(n * gap * 44100); start + i < d.Length; i++) {
                float t = i / 44100f, w = 2 * Mathf.PI * notes[n] * t;
                d[start + i] += (Mathf.Sin(w) + .3f * Mathf.Sin(w * 2)) * Mathf.Exp(-t * 6) * Mathf.Min(1, t * 200) * .15f;
            }
        var c = AudioClip.Create("chime", d.Length, 1, 44100, false); c.SetData(d, 0); return c;
    }

    Transform Part(PrimitiveType type, Vector3 pos, Vector3 size, Color c, bool glow = false) {
        var g = GameObject.CreatePrimitive(type);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(pet, false); g.transform.localPosition = pos; g.transform.localScale = size;
        var r = g.GetComponent<Renderer>();
        if (glow) r.material = new Material(Shader.Find("Unlit/Color")) { color = c }; else r.material.color = c;
        return g.transform;
    }
    void BuildPet() {
        pet = new GameObject("BeSao").transform; pet.SetParent(transform, false);
        var blue = new Color(.25f, .55f, 1f); var cyan = new Color(.4f, 1f, .95f); var gold = new Color(1f, .8f, .2f);
        Part(PrimitiveType.Sphere, Vector3.zero, new Vector3(.62f, .56f, .56f), Color.white);          // thân
        Part(PrimitiveType.Sphere, new Vector3(0, .02f, .17f), new Vector3(.48f, .3f, .28f), new Color(.08f, .09f, .15f)); // kính mặt
        foreach (var x in new[] { -.1f, .1f }) Part(PrimitiveType.Sphere, new Vector3(x, .04f, .31f), new Vector3(.07f, .1f, .03f), cyan, true); // mắt
        wingL = Part(PrimitiveType.Sphere, new Vector3(-.4f, 0, -.05f), new Vector3(.28f, .07f, .18f), blue);
        wingR = Part(PrimitiveType.Sphere, new Vector3(.4f, 0, -.05f), new Vector3(.28f, .07f, .18f), blue);
        Part(PrimitiveType.Cylinder, new Vector3(0, .34f, 0), new Vector3(.03f, .08f, .03f), blue);      // ăng-ten
        Part(PrimitiveType.Cube, new Vector3(0, .47f, 0), Vector3.one * .1f, gold, true).localRotation = Quaternion.Euler(45, 0, 45);
        var l = pet.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = cyan; l.range = 4; l.intensity = 1.5f;
        pet.gameObject.SetActive(false);
    }

    void Spawn(Vector3 pos, Vector3 vel, float size) {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(g.GetComponent<Collider>()); g.transform.SetParent(transform, false); g.transform.position = pos;
        var r = g.GetComponent<Renderer>(); r.material = star;
        r.material.color = Color.Lerp(new Color(1f, .85f, .35f), new Color(.5f, .85f, 1f), Random.value);
        float life = Random.Range(.7f, 1.5f);
        dust.Add(new Dust { t = g.transform, vel = vel, life = life, max = life, size = size });
    }

    void LateUpdate() {
        var g = Game.I; var cam = Camera.main;
        if (!g || !g.player || !cam) return;
        bool show = Profile.Visible; float dt = Time.unscaledDeltaTime;
        var car = g.player.transform;
        blend = Mathf.MoveTowards(blend, show ? 1 : 0, dt * 2);

        if (blend > 0) { // góc nhìn gần, xe lệch sang phải vì bảng menu che bên trái
            var body = car.Find("Body");
            if (body && !body.gameObject.activeSelf) { body.gameObject.SetActive(true); hidBody = true; }
            var pos = car.position + car.rotation * Quaternion.Euler(0, 148, 0) * new Vector3(0, 0, -6) + Vector3.up * 1.2f;
            var look = car.position + Vector3.up * .5f;
            var rot = Quaternion.LookRotation(look - pos);
            float panel = Mathf.Clamp01(450 * Mathf.Min(Screen.width / 940f, Screen.height / 560f) / Screen.width);
            float shift = panel * 6 * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.aspect;
            rot = Quaternion.LookRotation(look - rot * Vector3.right * shift - pos);
            float k = Mathf.SmoothStep(0, 1, blend);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position, pos, k), Quaternion.Slerp(cam.transform.rotation, rot, k));
        } else if (hidBody) { var body = car.Find("Body"); if (body) body.gameObject.SetActive(false); hidBody = false; }

        var right = cam.transform.right;
        var home = car.position + Vector3.up * 1.7f + right * 1.5f;
        if (show != shown) {
            shown = show; age = 0;
            audioSource.PlayOneShot(show ? openSound : closeSound);
            pet.gameObject.SetActive(show);
            var at = show ? home : pet.position;
            for (int i = 0; i < 45; i++) Spawn(at, Random.onUnitSphere * Random.Range(.5f, 2.2f), Random.Range(.1f, .35f));
        }
        if (show) {
            age += dt;
            float t = Mathf.Clamp01((age - .25f) / .6f), pop = t + Mathf.Sin(t * Mathf.PI) * .35f; // phồng nhẹ khi xuất hiện
            pet.position = home + Vector3.up * Mathf.Sin(Time.unscaledTime * 2.5f) * .12f;
            pet.localScale = Vector3.one * pop;
            pet.rotation = Quaternion.LookRotation(cam.transform.position - pet.position) * Quaternion.Euler(0, (1 - t) * 360, Mathf.Sin(Time.unscaledTime * 1.7f) * 6);
            float flap = Mathf.Sin(Time.unscaledTime * 12) * 25;
            wingL.localRotation = Quaternion.Euler(0, 0, flap); wingR.localRotation = Quaternion.Euler(0, 0, -flap);
            if (Time.unscaledTime > nextDust) {
                nextDust = Time.unscaledTime + .07f;
                Spawn(pet.position + Random.insideUnitSphere * .7f, Vector3.up * Random.Range(.1f, .4f), Random.Range(.06f, .18f));
            }
        }
        for (int i = dust.Count - 1; i >= 0; i--) {
            var d = dust[i]; d.life -= dt;
            if (d.life <= 0) { Destroy(d.t.GetComponent<Renderer>().material); Destroy(d.t.gameObject); dust.RemoveAt(i); continue; }
            d.vel *= 1 - 1.5f * dt;
            d.t.position += d.vel * dt;
            d.t.rotation = cam.transform.rotation * Quaternion.Euler(0, 0, d.life * 120);
            d.t.localScale = Vector3.one * d.size * Mathf.Sin(Mathf.PI * d.life / d.max); // lóe lên rồi tắt
        }
    }
}
