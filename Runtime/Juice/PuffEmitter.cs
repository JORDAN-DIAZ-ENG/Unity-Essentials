using UnityEngine;

namespace Essential.Juice
{
    /// <summary>
    /// Soft puffs of dust (or smoke, or splash) on demand: <c>emitter.Puff(position, strength)</c>.
    /// Builds its own particle system, so it works with no art set up; assign a material
    /// to restyle it. One emitter serves any number of puffs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PuffEmitter : MonoBehaviour
    {
        private const string FallbackShaderName = "Universal Render Pipeline/Particles/Unlit";

        [SerializeField, Tooltip("Particle material. Leave empty for a plain soft material made at runtime.")]
        private Material _material;

        [SerializeField] private Color _color = new(0.78f, 0.74f, 0.68f, 0.55f);

        [SerializeField, Min(1), Tooltip("Particles in a full-strength puff.")]
        private int _particlesAtFullStrength = 14;

        [SerializeField, Min(0f)] private float _sizeAtFullStrengthMeters = 0.28f;
        [SerializeField, Min(0f)] private float _speedAtFullStrengthMetersPerSecond = 1.1f;
        [SerializeField, Min(0.05f)] private float _lifetimeSeconds = 0.6f;

        private ParticleSystem _particles;

        private void Awake() => _particles = BuildParticleSystem();

        /// <summary>A puff at a point, spreading along the ground.</summary>
        /// <param name="strength">0 to 1 and beyond: scales how many particles, how big and how fast.</param>
        public void Puff(Vector3 position, float strength)
        {
            if (strength <= 0f) return;

            int count = Mathf.Max(1, Mathf.RoundToInt(_particlesAtFullStrength * Mathf.Clamp(strength, 0f, 2f)));
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < count; i++)
            {
                Vector2 spread = Random.insideUnitCircle.normalized * Random.Range(0.5f, 1f);
                emit.position = position + new Vector3(spread.x, 0.02f, spread.y) * 0.05f;
                emit.velocity = new Vector3(spread.x, Random.Range(0.15f, 0.45f), spread.y) * (_speedAtFullStrengthMetersPerSecond * Mathf.Sqrt(strength));
                emit.startSize = _sizeAtFullStrengthMeters * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(strength)) * Random.Range(0.7f, 1.2f);
                emit.startLifetime = _lifetimeSeconds * Random.Range(0.75f, 1.15f);
                emit.startColor = _color;
                _particles.Emit(emit, 1);
            }
        }

        private ParticleSystem BuildParticleSystem()
        {
            var host = new GameObject("Puffs");
            host.transform.SetParent(transform, worldPositionStays: false);
            var particles = host.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 512;
            main.gravityModifier = -0.05f;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            // Slow down, grow, and fade out over each puff's life.
            ParticleSystem.LimitVelocityOverLifetimeModule drag = particles.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 3f;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f));
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _material != null ? _material : MakeSoftMaterial();
            particles.Play();
            return particles;
        }

        private static Material MakeSoftMaterial()
        {
            Shader shader = Shader.Find(FallbackShaderName);
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var material = new Material(shader) { name = "Puff (runtime)" };
            // URP particle shaders: transparent, alpha blended.
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);

            Texture2D soft = SoftDiscTexture();
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", soft);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", soft);
            return material;
        }

        /// <summary>A white disc fading out to transparent at its edge.</summary>
        private static Texture2D SoftDiscTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false) { name = "Soft disc (runtime)", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / center;
                float alpha = Mathf.Clamp01(1f - distance);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * alpha * 255f));
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
