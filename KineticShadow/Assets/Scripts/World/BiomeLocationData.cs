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
}
