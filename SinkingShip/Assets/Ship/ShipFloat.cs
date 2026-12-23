using UnityEngine;

/// Makes the ship ride the waves: it rises, dips its bow and rolls, slowly, like a heavy ship.
public class ShipFloat : MonoBehaviour
{
    public float halfLength = 134f, halfWidth = 14f;
    [Tooltip("Big ships barely move. Above 1 makes the rocking easier to see.")]
    public float rocking = 1.7f;
    public float rollBoost = 4.5f, dipBoost = 3f, riseBoost = 2f;   // real liners hardly move; this shows from the play camera
    public float slowness = 2.2f;           // seconds the ship lags behind the water

    [HideInInspector] public float calm = 1, addY, addPitch, addRoll;    // set while sinking
    [HideInInspector] public float least = -1e6f, restRoll, restPitch;    // ground under her: she cannot sink below it, and lies on it like this
    public float Stuck { get; private set; }                              // 0 afloat, 1 lying on the ground
    float y, pitch, roll, vy, vp, vr, heading, bigY, bigP, bigR, wy, wp, wr;
    static readonly int Inv = Shader.PropertyToID("_ShipFromWorld"), Shape = Shader.PropertyToID("_ShipShape"), Stern = Shader.PropertyToID("_SternFromWorld"); public System.Action<float, float, float> halves;      // when she is broken: places both parts. Waves: height, dip, roll

    public float Heading { get { return heading; } }

    /// A hard knock: she heels over and swings back. Degrees a second.
    public void Kick(float roll, float dip) { vr += roll; vp += dip; }

    public void Steer(float degrees) { heading += degrees; }

    void Awake() { heading = transform.eulerAngles.y; }
    void Start()
    {
        float a, b, d; Read(out y, out pitch, out roll, out a, out b, out d); pitch *= .3f; roll *= .3f; y *= .3f;   // start calm
    }

    /// Small waves are shown stronger than they are. The big ones of a typhoon are not: h2, p2 and r2 are their real size.
    void Read(out float h, out float p, out float r, out float h2, out float p2, out float r2)
    {
        float bs = 0, bl = 0, ba = 0; bool wild = Waves.Wild; float w1, w2;
        Vector3 c = transform.position; Quaternion q = Quaternion.Euler(0, heading, 0);
        float sum = 0, along = 0, across = 0, len = 0;
        for (int i = -3; i <= 3; i++)
        {
            float z = i / 3f * halfLength * .9f;
            Vector3 a = c + q * new Vector3(-halfWidth, 0, z), b = c + q * new Vector3(halfWidth, 0, z);
            float ha = Waves.Height(a.x, a.z, out w1), hb = Waves.Height(b.x, b.z, out w2); if (wild) { ha -= w1; hb -= w2; bs += w1 + w2; bl += (w1 + w2) * .5f * z; ba += w2 - w1; }
            sum += ha + hb; along += (ha + hb) * .5f * z; len += z * z; across += hb - ha;
        }
        h = sum / 14f * riseBoost;
        p = -Mathf.Atan(along / len) * Mathf.Rad2Deg * rocking * dipBoost;                       // bow up is a negative turn about X
        r = Mathf.Atan(across / 7f / (2 * halfWidth)) * Mathf.Rad2Deg * rocking * .8f * rollBoost;
        h2 = bs / 14f; p2 = -Mathf.Atan(bl / len) * Mathf.Rad2Deg * 1.35f; r2 = Mathf.Atan(ba / 7f / (2 * halfWidth)) * Mathf.Rad2Deg * 1.2f;
    }

    void LateUpdate()
    {
        Read(out float h, out float p, out float r, out float h2, out float p2, out float r2); float quick = Mathf.Lerp(.35f, 1, Mathf.InverseLerp(20, 134, halfLength));
        y = Mathf.SmoothDamp(y, h, ref vy, slowness * .6f);
        pitch = Mathf.SmoothDamp(pitch, p, ref vp, slowness * .7f);
        roll = Mathf.SmoothDamp(roll, r, ref vr, slowness * .7f);
        bigY = Mathf.SmoothDamp(bigY, h2, ref wy, .55f * quick); bigP = Mathf.SmoothDamp(bigP, Mathf.Clamp(p2, -30, 30), ref wp, 1.1f * quick); bigR = Mathf.SmoothDamp(bigR, Mathf.Clamp(r2, -48, 48), ref wr, 1.3f * quick);
        Place();
    }
    /// Nothing left of the big waves (Restart).
    public void Still() { bigY = bigP = bigR = wy = wp = wr = Stuck = 0; least = -1e6f; restRoll = restPitch = 0; vr = vp = 0; }

    public void Place()
    {
        float under = Mathf.Clamp01(1 + addY / 18), by = y * calm + bigY * under, bp = pitch * calm + bigP * under, br = Mathf.Clamp(roll * calm + bigR * under, -50, 50);      // deep down she does not feel them
        if (halves != null) { halves(y + bigY, pitch + bigP, Mathf.Clamp(roll + bigR, -50, 50)); Shader.SetGlobalVector(Shape, new Vector4(halfLength, halfWidth, 1, 0)); return; }
        Vector3 pos = transform.position; pos.y = by + addY; Stuck = pos.y < least + 2.5f ? Mathf.Clamp01((least + 2.5f - pos.y) / 2.5f) : 0; pos.y = Mathf.Max(pos.y, least); float s = Stuck * Stuck * (3 - 2 * Stuck);
        transform.SetPositionAndRotation(pos, Quaternion.Euler(Mathf.Lerp(bp + addPitch, restPitch, s), heading, Mathf.Lerp(br + addRoll, restRoll, s)));
        Shader.SetGlobalMatrix(Inv, transform.worldToLocalMatrix); Shader.SetGlobalMatrix(Stern, transform.worldToLocalMatrix);
        Shader.SetGlobalVector(Shape, new Vector4(halfLength, halfWidth, 1, 0));
    }

    void OnDisable() { Shader.SetGlobalVector(Shape, new Vector4(halfLength, halfWidth, 0, 0)); }
}
