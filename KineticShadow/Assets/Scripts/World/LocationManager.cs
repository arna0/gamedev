using System;
using UnityEngine;

namespace KineticShadow.World
{
    public enum BiomeSectorId
    {
        Sector01_Slums,
        Sector02_CorporateSpires,
        Sector03_UndergroundNexus
    }

    /// <summary>
    /// ScriptableObject defining a visual & physical biome for KINETIC SHADOW.
    /// Configures 2D gravity scaling, monochromatic background gradient, and fog density.
    /// </summary>
    [CreateAssetMenu(fileName = "NewBiomeLocation", menuName = "Kinetic Shadow/Biome Location Data")]
    public sealed class BiomeLocationData : ScriptableObject
    {
        [Header("Identity")]
        public BiomeSectorId sectorId = BiomeSectorId.Sector01_Slums;
        public string displayName = "SECTOR 01: SLUMS";

        [Header("Physics")]
        [Tooltip("Multiplier applied to base Physics2D.gravity (e.g., 1.0 Slums, 0.82 Spires, 1.22 Underground).")]
        [Range(0.25f, 2.5f)]
        public float gravityModifier = 1.0f;

        [Header("Atmosphere & Monochrome Palette")]
        public Gradient backgroundGradient = new Gradient();

        [Range(0f, 0.2f)]
        public float fogDensity = 0.045f;

        public Color fogColor = new Color(0.14f, 0.16f, 0.19f, 1f);
        public Color accentColor = new Color(0f, 0.941f, 1f, 1f);

        public static BiomeLocationData CreateRuntimePreset(
            BiomeSectorId id,
            string title,
            float gravityMod,
            Color topColor,
            Color midColor,
            Color bottomColor,
            float fog,
            Color fogTint,
            Color accent)
        {
            BiomeLocationData data = CreateInstance<BiomeLocationData>();
            data.name = title;
            data.sectorId = id;
            data.displayName = title;
            data.gravityModifier = gravityMod;
            data.fogDensity = fog;
            data.fogColor = fogTint;
            data.accentColor = accent;

            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(topColor, 0f),
                    new GradientColorKey(midColor, 0.55f),
                    new GradientColorKey(bottomColor, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                }
            );
            data.backgroundGradient = grad;
            return data;
        }
    }

    /// <summary>
    /// Manages active BiomeLocationData ScriptableObjects across the three sectors:
    /// Sector 01: Slums, Sector 02: Corporate Spires, Sector 03: Underground Nexus.
    /// Applies real Physics2D gravity modifiers, camera backdrop gradients, and URP fog globals.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LocationManager : MonoBehaviour
    {
        private static readonly int ShaderTopColorId = Shader.PropertyToID("_BiomeTopColor");
        private static readonly int ShaderMidColorId = Shader.PropertyToID("_BiomeMidColor");
        private static readonly int ShaderBottomColorId = Shader.PropertyToID("_BiomeBottomColor");
        private static readonly int ShaderFogDensityId = Shader.PropertyToID("_BiomeFogDensity");
        private static readonly int ShaderAccentColorId = Shader.PropertyToID("_BiomeAccentColor");

        [Header("Configured Biomes (ScriptableObjects)")]
        [Tooltip("Assign BiomeLocationData assets in Inspector. Defaults for all 3 sectors are auto-generated at runtime if left empty.")]
        [SerializeField] private BiomeLocationData[] locations;

        [SerializeField] private int startingLocationIndex = 0;

        [Header("Physics & Rendering")]
        [SerializeField] private Vector2 baseGravity = new Vector2(0f, -9.81f);
        [SerializeField] private Camera targetCamera;

        private BiomeLocationData currentLocation;
        private int currentIndex = -1;
        private Vector2 originalProjectGravity;
        private bool generatedRuntimePresets;

        public BiomeLocationData CurrentLocation => currentLocation;
        public int CurrentLocationIndex => currentIndex;
        public BiomeLocationData[] Locations => locations;

        public event Action<BiomeLocationData> OnLocationChanged;

        private void Awake()
        {
            originalProjectGravity = Physics2D.gravity;
            EnsureDefaultPresetsIfEmpty();
            ApplyLocation(Mathf.Clamp(startingLocationIndex, 0, locations.Length - 1));
        }

        private void OnDestroy()
        {
            Physics2D.gravity = originalProjectGravity;

            if (generatedRuntimePresets && locations != null)
            {
                for (int i = 0; i < locations.Length; i++)
                {
                    if (locations[i] != null)
                    {
                        Destroy(locations[i]);
                    }
                }
            }
        }

        public void ApplyLocation(BiomeSectorId sectorId)
        {
            if (locations == null)
            {
                return;
            }

            for (int i = 0; i < locations.Length; i++)
            {
                if (locations[i] != null && locations[i].sectorId == sectorId)
                {
                    ApplyLocation(i);
                    return;
                }
            }
        }

        public void ApplyLocation(int index)
        {
            if (locations == null || index < 0 || index >= locations.Length || locations[index] == null)
            {
                return;
            }

            currentIndex = index;
            currentLocation = locations[index];

            // 1. Apply biome gravity modifier directly to Unity's 2D physics world
            Physics2D.gravity = baseGravity * currentLocation.gravityModifier;

            // 2. Apply background gradient colors & fog density to Camera / RenderSettings / URP shaders
            Color topColor = currentLocation.backgroundGradient.Evaluate(0f);
            Color midColor = currentLocation.backgroundGradient.Evaluate(0.55f);
            Color bottomColor = currentLocation.backgroundGradient.Evaluate(1f);

            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = midColor;
            }

            RenderSettings.fog = currentLocation.fogDensity > 0.0001f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = currentLocation.fogDensity;
            RenderSettings.fogColor = currentLocation.fogColor;

            Shader.SetGlobalColor(ShaderTopColorId, topColor);
            Shader.SetGlobalColor(ShaderMidColorId, midColor);
            Shader.SetGlobalColor(ShaderBottomColorId, bottomColor);
            Shader.SetGlobalFloat(ShaderFogDensityId, currentLocation.fogDensity);
            Shader.SetGlobalColor(ShaderAccentColorId, currentLocation.accentColor);

            OnLocationChanged?.Invoke(currentLocation);
        }

        private void EnsureDefaultPresetsIfEmpty()
        {
            if (locations != null && locations.Length > 0)
            {
                return;
            }

            generatedRuntimePresets = true;
            locations = new[]
            {
                BiomeLocationData.CreateRuntimePreset(
                    BiomeSectorId.Sector01_Slums,
                    "SECTOR 01: SLUMS",
                    1.0f,
                    new Color(0.84f, 0.85f, 0.86f, 1f),
                    new Color(0.36f, 0.38f, 0.40f, 1f),
                    new Color(0.05f, 0.06f, 0.07f, 1f),
                    0.055f,
                    new Color(0.22f, 0.24f, 0.26f, 1f),
                    new Color(0f, 0.941f, 1f, 1f)
                ),
                BiomeLocationData.CreateRuntimePreset(
                    BiomeSectorId.Sector02_CorporateSpires,
                    "SECTOR 02: CORPORATE SPIRES",
                    0.82f,
                    new Color(0.92f, 0.94f, 0.97f, 1f),
                    new Color(0.45f, 0.50f, 0.56f, 1f),
                    new Color(0.06f, 0.08f, 0.11f, 1f),
                    0.032f,
                    new Color(0.30f, 0.34f, 0.40f, 1f),
                    new Color(1f, 0.165f, 0.235f, 1f)
                ),
                BiomeLocationData.CreateRuntimePreset(
                    BiomeSectorId.Sector03_UndergroundNexus,
                    "SECTOR 03: UNDERGROUND NEXUS",
                    1.22f,
                    new Color(0.55f, 0.58f, 0.62f, 1f),
                    new Color(0.18f, 0.21f, 0.24f, 1f),
                    new Color(0.02f, 0.03f, 0.04f, 1f),
                    0.085f,
                    new Color(0.08f, 0.10f, 0.12f, 1f),
                    new Color(0f, 0.941f, 1f, 1f)
                )
            };
        }
    }
}
