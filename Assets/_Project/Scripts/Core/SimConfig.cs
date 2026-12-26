using System;
using UnityEngine;
public class SimConfig : ScriptableObject {
    public float yellowTtc = 3, redTtc = 1.5f, challengeSeconds = 300;
    [Serializable] public class Scenario { public string code; public NpcAgent.Kind kind; public Vector3 start, dir; }
    static Scenario S(string c, NpcAgent.Kind k, float x, float z, float dx) => new Scenario { code = c, kind = k, start = new Vector3(x, 0, z), dir = new Vector3(dx, 0, 0) };
    public Scenario[] scenarios = {
        S("NT-01", NpcAgent.Kind.Buffalo, -8, 110, 1), S("NT-02", NpcAgent.Kind.SideCar, 14, 150, -1), S("GL-01", NpcAgent.Kind.SideMoto, -14, 200, 1),
        S("GL-02", NpcAgent.Kind.Pedestrian, 8, 204, -1), S("NT-03", NpcAgent.Kind.Cow, 8, 260, -1), S("CT-01", NpcAgent.Kind.Cow, 408, 200, -1) };
}
