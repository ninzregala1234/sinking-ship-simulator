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
    float y, pitch, roll, vy, vp, vr, heading;
    static readonly int Inv = Shader.PropertyToID("_ShipFromWorld"), Shape = Shader.PropertyToID("_ShipShape"), Stern = Shader.PropertyToID("_SternFromWorld"); public System.Action<float, float, float> halves;      // when she is broken: places both parts. Waves: height, dip, roll

    public float Heading { get { return heading; } }

    /// A hard knock: she heels over and swings back. Degrees a second.
    public void Kick(float roll, float dip) { vr += roll; vp += dip; }

    public void Steer(float degrees) { heading += degrees; }

    void Awake() { heading = transform.eulerAngles.y; }
    void Start()
    {
        Read(out y, out pitch, out roll); pitch *= .3f; roll *= .3f; y *= .3f;   // start calm
    }

    void Read(out float h, out float p, out float r)
    {
        Vector3 c = transform.position; Quaternion q = Quaternion.Euler(0, heading, 0);
        float sum = 0, along = 0, across = 0, len = 0;
        for (int i = -3; i <= 3; i++)
        {
            float z = i / 3f * halfLength * .9f;
            Vector3 a = c + q * new Vector3(-halfWidth, 0, z), b = c + q * new Vector3(halfWidth, 0, z);
            float ha = Waves.Height(a.x, a.z), hb = Waves.Height(b.x, b.z);
            sum += ha + hb; along += (ha + hb) * .5f * z; len += z * z; across += hb - ha;
        }
        h = sum / 14f * riseBoost;
        p = -Mathf.Atan(along / len) * Mathf.Rad2Deg * rocking * dipBoost;                       // bow up is a negative turn about X
        r = Mathf.Atan(across / 7f / (2 * halfWidth)) * Mathf.Rad2Deg * rocking * .8f * rollBoost;
    }

    void LateUpdate()
    {
        Read(out float h, out float p, out float r);
        y = Mathf.SmoothDamp(y, h, ref vy, slowness * .6f);
        pitch = Mathf.SmoothDamp(pitch, p, ref vp, slowness * .7f);
        roll = Mathf.SmoothDamp(roll, r, ref vr, slowness * .7f);
        Place();
    }

    public void Place()
    {
        if (halves != null) { halves(y, pitch, roll); Shader.SetGlobalVector(Shape, new Vector4(halfLength, halfWidth, 1, 0)); return; }
        Vector3 pos = transform.position; pos.y = y * calm + addY;
        transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch * calm + addPitch, heading, roll * calm + addRoll));
        Shader.SetGlobalMatrix(Inv, transform.worldToLocalMatrix); Shader.SetGlobalMatrix(Stern, transform.worldToLocalMatrix);
        Shader.SetGlobalVector(Shape, new Vector4(halfLength, halfWidth, 1, 0));
    }

    void OnDisable() { Shader.SetGlobalVector(Shape, new Vector4(halfLength, halfWidth, 0, 0)); }
}
