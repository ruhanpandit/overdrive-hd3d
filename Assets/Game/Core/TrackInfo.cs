using UnityEngine;

namespace Overdrive.Game
{
    /// <summary>What a track scene tells the game about itself.</summary>
    public sealed class TrackInfo : MonoBehaviour
    {
        public string id;
        [Range(0, 1)] public float wetness, rain;
        public bool night;
        /// <summary>Exposure in EV100 the scene was lit for.</summary>
        public float exposure = 8;
        public Light[] shadowLamps;
        /// <summary>Road surface for sound and dust: 0 asphalt, 1 dusty, 2 snowy.</summary>
        public int surface;
        /// <summary>Stretches under a roof, as sample ranges, for reverb and rain.</summary>
        public Vector2Int[] covered;

        private void OnEnable() { Apply(); }
        public void Apply() { Shader.SetGlobalVector("_OD_Weather", new Vector4(wetness, rain, Time.time, 0)); }
        private void Update() { Apply(); }
    }
}
