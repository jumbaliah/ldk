using UnityEngine;

namespace LDK
{
    public static class LDKTerrainMath
    {
        public static float Height(float x, float z, int world)
        {
            // Stable across streaming, reloads and frame rates. Terrain is continuous between chunks.
            float amplitude = world == 2 || world == 7 ? 1.20f : world == 3 || world == 6 ? 1.55f : .75f;
            // Landscape builds gradually into larger rolling hills beyond the opening fairway.
            // Uses a smooth distance factor so mesh generation and ball physics always agree.
            float sceneryScale=1f+.42f*Mathf.SmoothStep(0f,1f,Mathf.Clamp01((z-105f)/370f));
            return amplitude * sceneryScale * (.32f * Mathf.Sin(z * .052f + world * .72f)
                  + .23f * Mathf.Sin(z * .015f + x * .10f)
                  + .11f * Mathf.Cos(x * .145f + world));
        }
        public static TerrainSurface Surface(float x, float z, int world)
        {
            float abs = Mathf.Abs(x);
            // A deliberately visible water feature on one side of the fairway. Its
            // boundaries are identical for the physics and the terrain mesh.
            if (x > 18f && x < 43f && Mathf.Repeat(z + 8f, 320f) > 138f &&
                Mathf.Repeat(z + 8f, 320f) < 209f) return TerrainSurface.Water;
            if (abs > 15f) return TerrainSurface.Rough;
            if (abs > 10.6f && abs < 13.3f) return TerrainSurface.CartPath;
            if (world == 2 || world == 7) return TerrainSurface.Hardpan;
            if (abs > 4.5f && abs < 9.2f && Mathf.Repeat(z + 13f, 125f) < 18f)
                return TerrainSurface.Sand;
            return abs <= 10.6f ? TerrainSurface.Fairway : TerrainSurface.Rough;
        }
        public static float RollDrag(TerrainSurface surface)
        {
            switch (surface)
            {
                case TerrainSurface.CartPath: return 1.15f;
                case TerrainSurface.Water: return 100f;
                case TerrainSurface.Sand: return 11f;
                case TerrainSurface.Rough: return 5.8f;
                case TerrainSurface.Hardpan: return 1.65f;
                default: return 2.7f;
            }
        }
        public static float Restitution(TerrainSurface surface)
        {
            switch (surface)
            {
                case TerrainSurface.CartPath: return .55f;
                case TerrainSurface.Water: return 0f;
                case TerrainSurface.Sand: return .10f;
                case TerrainSurface.Rough: return .24f;
                case TerrainSurface.Hardpan: return .49f;
                default: return .34f;
            }
        }
        public static float Hash01(int a, int b, int seed)
        {
            unchecked
            {
                uint v = (uint)(a * 374761393 + b * 668265263 + seed * 1442695041);
                v = (v ^ (v >> 13)) * 1274126177u;
                v ^= v >> 16;
                return (v & 0x00ffffffu) / 16777215f;
            }
        }
    }
}
