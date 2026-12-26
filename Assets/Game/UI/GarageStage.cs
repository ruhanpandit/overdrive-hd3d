using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.Game
{
    /// <summary>The garage behind the menus: one car on the floor and a slow, heavy camera move around it.</summary>
    public sealed class GarageStage : MonoBehaviour
    {
        public Transform spot; public Vector3 look = new Vector3(0, 0.55f, 0); public float distance = 6.2f, height = 1.35f; public Camera Cam { get; private set; } private CarView car; private string shown; private float angle = 32, time; private App app;
        public void Begin(App a)
        {
            app = a; if (Cam) return; foreach (Camera c in FindObjectsByType<Camera>()) c.gameObject.SetActive(false); var g = new GameObject("Garage camera"); g.tag = "MainCamera"; Cam = g.AddComponent<Camera>(); g.AddComponent<AudioListener>(); var h = g.AddComponent<HDAdditionalCameraData>(); h.volumeLayerMask = ~0; Cam.fieldOfView = 34; Cam.nearClipPlane = 0.1f; Cam.farClipPlane = 200; Frame();
        }
        public void Show(string id)
        {
            if (shown == id && car) return; if (car) Destroy(car.gameObject); shown = id; car = RaceRunner.Spawn(id); car.transform.SetPositionAndRotation(spot ? spot.position : Vector3.zero, spot ? spot.rotation : Quaternion.identity); car.Setup(null, 0, 0.03f, true, false); if (car.headlight) car.headlight.intensity *= 0.12f; car.Rest(18);
        }
        private void Update() { time += Time.unscaledDeltaTime; Frame(); }
        private void Frame()
        {
            if (!Cam) return; Transform t = spot ? spot : transform; float a = angle + Mathf.Sin(time * 0.07f) * 22; Vector3 aim = t.position + look; Vector3 p = aim + Quaternion.Euler(0, a, 0) * Vector3.forward * distance * (shown == "goliath" ? 1.34f : 1.24f); p.y = t.position.y + height + Mathf.Sin(time * 0.05f) * 0.2f; Vector3 dir = (aim - p).normalized; Vector3 side = Vector3.Cross(Vector3.up, dir);
            bool menu = app && app.Ui.Current != null; Cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(aim - side * (menu ? 1.3f : 0) - p));
        }
    }
}
