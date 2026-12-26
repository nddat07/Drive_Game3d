using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
public class AiClient : MonoBehaviour {
    [System.Serializable] class Res { public int warningLevel; }
    IEnumerator Start() {
        var hud = GetComponent<Hud>();
        while (true) {
            var json = string.Format(CultureInfo.InvariantCulture, "{{\"schemaVersion\":1,\"gap\":{0},\"closing\":{1}}}", hud.gap, hud.closing);
            using (var r = new UnityWebRequest("http://127.0.0.1:8765/risk", "POST")) {
                r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)); r.downloadHandler = new DownloadHandlerBuffer(); r.timeout = 1;
                yield return r.SendWebRequest();
                // lỗi hoặc không có server: chỉ dùng TTC viết bằng C#
                Game.I.aiLevel = r.result == UnityWebRequest.Result.Success ? JsonUtility.FromJson<Res>(r.downloadHandler.text).warningLevel : 0;
            }
            yield return new WaitForSecondsRealtime(.1f);
        }
    }
}
