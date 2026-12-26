using Overdrive.Sim;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.Game
{
    public enum CameraMode { Chase, Far, Bonnet, Cockpit }

    /// <summary>Follows the player's car with some weight, like an operator who is a moment behind.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Cam; public CameraMode Mode; public float Shake = 1; public float Trauma;
        private float yaw, height, slope, pull, fov = 58, time, headX, headZ, headPitch, tilt; private bool fresh = true; private Location where;

        private MeshRenderer lens; private Light[] cabin;
        /// <summary>Drops on the lens in the rain, and a little light inside the car for the cockpit view.</summary>
        public void Fit(CarView car, TrackInfo info)
        {
            if (info.rain > 0 && Resources.Load<Material>("Fx/LensRain") is Material m)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = "Lens"; g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(0, 0, 0.2f); lens = g.GetComponent<MeshRenderer>(); lens.sharedMaterial = m; lens.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            float k = Mathf.Pow(2, info.exposure - 2) * (info.exposure > 7 ? 6f : 1.4f); Light L(Vector3 at, Color c, float cd) { var g = new GameObject("Cabin light"); g.transform.SetParent(car.body, false); g.transform.localPosition = at; var h = g.AddHDLight(LightType.Point); Light l = g.GetComponent<Light>(); l.lightUnit = UnityEngine.Rendering.LightUnit.Candela; l.intensity = cd * k; l.range = 1.5f; l.color = c; l.useColorTemperature = false; l.shapeRadius = 0.12f; h.affectsVolumetric = false; h.EnableShadows(false); l.enabled = false; return l; }
            cabin = new[] { L(car.eye + new Vector3(0.36f, 0.02f, 0.25f), new Color(1, 0.86f, 0.7f), 1.7f), L(car.eye + new Vector3(0.3f, -0.36f, 0.42f), new Color(0.75f, 0.87f, 1), 0.2f) };
        }
        private void LateUpdate()
        {
            if (cabin != null) foreach (Light l in cabin) if (l) l.enabled = Mode == CameraMode.Cockpit;
            if (!lens) return; lens.enabled = Mode != CameraMode.Cockpit; float h = 2 * 0.2f * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.02f; lens.transform.localScale = new Vector3(h * Cam.aspect, h, 1);
        }

        public void Snap() { fresh = true; Trauma = 0; }
        public void Bump(float a) => Trauma = Mathf.Min(1, Trauma + a);

        public void Follow(CarView car, RaceCar r, Track track, float dt, bool lookBack)
        {
            time += dt; Transform c = car.transform; float vf = (float)r.Car.Vf, vr = (float)r.Car.Vr, speed = Mathf.Sqrt(vf * vf + vr * vr), carYaw = c.eulerAngles.y; float Ease(float k) => fresh ? 1 : 1 - Mathf.Exp(-k * dt);
            Trauma = Mathf.Max(0, Trauma - dt * 1.8f); float buzz = Mathf.Max(0, (speed - 50) / 40) * 0.010f + (r.Car.Boosting ? 0.010f : 0), shake = (buzz + Trauma * Trauma * 0.24f) * Shake;
            float N(float f, float p) => (Mathf.PerlinNoise(time * f, p) - 0.5f) * 2;
            if (Mode >= CameraMode.Bonnet)
            {
                // Inside, the head moves against the seat; on the bonnet the camera is bolted down.
                bool inside = Mode == CameraMode.Cockpit; headX = Mathf.Lerp(headX, Mathf.Clamp(-car.LateralG * 0.018f, -0.05f, 0.05f), Ease(6)); headZ = Mathf.Lerp(headZ, Mathf.Clamp(-car.LongG * 0.018f, -0.05f, 0.06f), Ease(6)); headPitch = Mathf.Lerp(headPitch, Mathf.Clamp(-car.LongG * 0.7f, -1.5f, 2.2f), Ease(5));
                Transform b = car.body; Vector3 local = inside ? car.eye + new Vector3(headX, 0, headZ) : car.bonnet; transform.position = c.TransformPoint(local) + b.localPosition.y * Vector3.up * 0.5f + c.right * (N(19, 1) * shake * 0.35f) + c.up * (N(23, 5) * shake * 0.5f);
                float glance = inside ? Mathf.Clamp(Mathf.Atan2(vr, Mathf.Max(8, vf)) * Mathf.Rad2Deg * 0.5f + (float)r.Input.Steer * 4, -14, 14) : 0; yaw = Mathf.LerpAngle(yaw, glance, Ease(5));
                transform.rotation = c.rotation * Quaternion.Euler(b.localEulerAngles.x > 180 ? (b.localEulerAngles.x - 360) * 0.5f : b.localEulerAngles.x * 0.5f, 0, 0) * Quaternion.Euler((inside ? 3.0f : 2.2f) + headPitch * (inside ? 0.6f : 0.2f), yaw + (lookBack ? 180 : 0), (inside ? -0.35f : 0) * car.LateralG);
                float want = inside ? 56 : 58 + 8 * Mathf.Clamp01(speed / 80); fov = Mathf.Lerp(fov, want, Ease(5)); Cam.nearClipPlane = 0.06f; Cam.fieldOfView = fov; fresh = false; if (lookBack && inside) transform.position = c.TransformPoint(new Vector3(0, 1.35f, -2.6f)); yaw = fresh ? carYaw : yaw; return;
            }
            float back = Mode == CameraMode.Far ? 9.0f : 5.9f, up = Mode == CameraMode.Far ? 3.0f : 1.72f, aimUp = Mode == CameraMode.Far ? 0.85f : 0.92f;
            float slide = vf > 4 ? Mathf.Atan2(vr, vf) * Mathf.Rad2Deg : 0; yaw += Mathf.DeltaAngle(yaw, carYaw + slide * 0.75f) * Ease(7.2f); float rise = Mathf.DeltaAngle(0, -c.eulerAngles.x) * Mathf.Deg2Rad;
            height += (c.position.y - height) * Ease(14); slope += (rise - slope) * Ease(6); pull += ((r.Car.Boosting ? 1.1f : 0) + Mathf.Min(1, speed / 90) * 0.6f - Mathf.Clamp(-car.LongG, 0, 3) * 0.16f - pull) * Ease(3.2f);
            fov += (52 + 15 * Mathf.Pow(Mathf.Min(1, speed / 80), 1.4f) - fov) * Ease(4.5f); tilt = Mathf.Lerp(tilt, Mathf.Clamp(-car.LateralG * 0.45f, -1.4f, 1.4f), Ease(3));
            float flip = lookBack ? -1 : 1; Vector3 dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward * flip; Vector3 p = c.position - dir * (back + pull);
            // Stay between the barriers.
            where = track.Locate(-p.x, p.z, r.Car.I); track.At(where.U, out Sample s); float limit = (float)SimSpace.Half(s) - 0.55f, over = Mathf.Abs((float)where.D) - limit; if (over > 0) p -= SimSpace.Right(s) * (Mathf.Sign((float)where.D) * over);
            p.y = Mathf.Max(height - slope * flip * back + up, (float)s.Y + 0.6f); Vector3 side = Vector3.Cross(Vector3.up, dir); p += side * (N(17, 0) * shake) + Vector3.up * (N(21, 2) * shake); Vector3 look = new Vector3(c.position.x, height + slope * flip * 6 + aimUp, c.position.z) + dir * 6;
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(look - p) * Quaternion.Euler(0, 0, tilt + N(13, 4) * shake * 4)); Cam.nearClipPlane = 0.12f; Cam.fieldOfView = fov; fresh = false;
        }
    }
}
