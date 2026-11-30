using UnityEngine;

namespace LDK
{
    // Authoritative, fixed-step arcade ball simulation.  Gameplay and camera read this one
    // state; the renderer never feeds positions back into physics or awards distance.
    public sealed class LDKFlight
    {
        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool Done { get; private set; }
        public bool BoostUsed { get; private set; }
        public bool BoostArmed { get; private set; }
        public bool LandingWindow { get; private set; }
        public int BounceCount { get; private set; }
        public int CarryYards { get; private set; }
        public int DistanceYards { get; private set; }
        public int RollYards { get { return Mathf.Max(0, DistanceYards - CarryYards); } }
        public ShotPhase Phase { get; private set; }
        public TerrainSurface LastSurface { get; private set; }
        public float Seconds { get; private set; }
        public int World { get; private set; }
        public float LaunchSpeed { get; private set; }
        public float LaunchAngle { get; private set; }
        public float TargetCarryYards { get; private set; }
        public float Gravity { get; private set; }
        public float Altitude { get { return Mathf.Max(0f, Position.y - LDKTerrainMath.Height(Position.x, Position.z, World) - .32f); } }
        public bool Descending { get { return Velocity.y < -.15f && (Phase == ShotPhase.Airborne || Phase == ShotPhase.Bouncing); } }

        private readonly int bounceLevel;
        private readonly int rollLevel;
        private readonly float sideForce;
        private readonly float maxSeconds;
        private int previousYards;
        private bool landedOnce;

        public LDKFlight(float carryYards, float sideways, int world, int bounce, int roll, int spin = 1)
        {
            World = Mathf.Clamp(world, 0, LDKRules.WorldCount - 1);
            bounceLevel = Mathf.Clamp(bounce, 1, LDKRules.MaxUpgradeLevel);
            rollLevel = Mathf.Clamp(roll, 1, LDKRules.MaxUpgradeLevel);
            int spinLevel = Mathf.Clamp(spin, 1, LDKRules.MaxUpgradeLevel);
            TargetCarryYards = Mathf.Max(15f, carryYards);
            float rangeUnits = TargetCarryYards / LDKRules.YardsPerUnit;
            // Longer, more legible arcs than the previous 18-unit-gravity shot. Speed still
            // increases with upgrades, so longer shots fly FASTER, not artificially slowly.
            Gravity = Mathf.Max(3.0f, LDKRules.Gravity - .045f * (spinLevel - 1));
            LaunchAngle = Mathf.Clamp(43.0f + .42f * (spinLevel - 1) + .28f * (World % 3), 39f, 51f);
            float rad = LaunchAngle * Mathf.Deg2Rad;
            LaunchSpeed = Mathf.Sqrt(rangeUnits * Gravity / Mathf.Sin(2f * rad));
            sideForce = sideways;
            maxSeconds = Mathf.Clamp(19f + TargetCarryYards * .0085f, 20f, 45f);
            Position = new Vector3(0f, LDKTerrainMath.Height(0f, 0f, World) + .34f, 0f);
            Velocity = new Vector3(sideways * LaunchSpeed * .29f,
                LaunchSpeed * Mathf.Sin(rad), LaunchSpeed * Mathf.Cos(rad));
            LastSurface = TerrainSurface.Fairway;
            Phase = ShotPhase.Airborne;
        }

        public bool TryArmBounce()
        {
            if (!LandingWindow || BoostUsed || BoostArmed || Done) return false;
            BoostArmed = true;
            LandingWindow = false;
            return true;
        }

        public void Step(float dt)
        {
            if (Done) return;
            dt = Mathf.Clamp(dt, 0f, 1f / 30f);
            Seconds += dt;
            if (Phase == ShotPhase.Airborne || Phase == ShotPhase.Bouncing)
            {
                // Wind and direction originate in the meter calculation; no random changes
                // while a shot is in progress.
                Velocity += new Vector3(sideForce * .009f, -Gravity, 0f) * dt;
                Position += Velocity * dt;
                float terrainY = LDKTerrainMath.Height(Position.x, Position.z, World) + .32f;
                float clearance = Position.y - terrainY;
                // A generous, physics-linked interaction window on the DESCENT only.
                LandingWindow = !BoostUsed && !BoostArmed && Velocity.y < -.5f &&
                    clearance > 0f && clearance <= Mathf.Max(2.9f, -Velocity.y * .39f);
                if (clearance <= 0f && Velocity.y <= 0f)
                {
                    Position = new Vector3(Position.x, terrainY, Position.z);
                    LastSurface = LDKTerrainMath.Surface(Position.x, Position.z, World);
                    if (!landedOnce)
                    {
                        landedOnce = true;
                        CarryYards = Mathf.Max(0, Mathf.RoundToInt(Position.z * LDKRules.YardsPerUnit));
                    }
                    if (LastSurface == TerrainSurface.Water)
                    {
                        UpdateDistance();
                        Velocity = Vector3.zero;
                        Finish();
                        return;
                    }
                    BounceCount++;
                    float rebound = LDKTerrainMath.Restitution(LastSurface);
                    if (BoostArmed && !BoostUsed)
                    {
                        BoostUsed = true;
                        Velocity = new Vector3(Velocity.x * 1.05f,
                            Mathf.Max(3.9f, -Velocity.y * rebound + 2.5f + bounceLevel * .36f),
                            Velocity.z * (1.16f + bounceLevel * .013f));
                    }
                    else
                    {
                        Velocity = new Vector3(Velocity.x * .77f,
                            -Velocity.y * rebound, Velocity.z * .79f);
                    }
                    BoostArmed = false;
                    LandingWindow = false;
                    Phase = Velocity.y > 2.2f && BounceCount < 5 ? ShotPhase.Bouncing : ShotPhase.Rolling;
                    if (Phase == ShotPhase.Rolling) Velocity = new Vector3(Velocity.x, 0f, Velocity.z);
                }
            }
            else if (Phase == ShotPhase.Rolling)
            {
                LastSurface = LDKTerrainMath.Surface(Position.x, Position.z, World);
                if (LastSurface == TerrainSurface.Water)
                {
                    Velocity = Vector3.zero;
                    Finish();
                }
                else
                {
                    float drag = LDKTerrainMath.RollDrag(LastSurface) / (1f + .065f * (rollLevel - 1));
                    Vector3 planar = new Vector3(Velocity.x, 0f, Velocity.z);
                    float speed = Mathf.Max(0f, planar.magnitude - drag * dt);
                    planar = planar.sqrMagnitude > .0001f ? planar.normalized * speed : Vector3.zero;
                    Velocity = planar;
                    Position += Velocity * dt;
                    Position = new Vector3(Position.x,
                        LDKTerrainMath.Height(Position.x, Position.z, World) + .32f, Position.z);
                    if (speed < .75f) Finish();
                }
            }
            UpdateDistance();
            // Safety net for extreme collision paths. Does not reward time as distance.
            if (Seconds > maxSeconds || Position.z > 50000f) Finish();
        }

        public void HitObstacle(Vector3 normal)
        {
            if (Done || (Phase == ShotPhase.Rolling && Velocity.sqrMagnitude < 1f)) return;
            normal = normal.sqrMagnitude > .001f ? normal.normalized : Vector3.back;
            Vector3 reflected = Vector3.Reflect(Velocity, normal) * .43f;
            // Arcade forward bias keeps the round recoverable after obstacles.
            Velocity = new Vector3(reflected.x, Mathf.Max(1.5f, Mathf.Abs(reflected.y) * .55f),
                Mathf.Max(1.5f, Mathf.Abs(reflected.z) * .38f));
            if (Phase == ShotPhase.Rolling) Phase = ShotPhase.Bouncing;
        }

        private void UpdateDistance()
        {
            int traveled = Mathf.RoundToInt(Mathf.Max(0f, Position.z) * LDKRules.YardsPerUnit);
            previousYards = Mathf.Max(previousYards, traveled);
            DistanceYards = previousYards;
        }
        private void Finish()
        {
            Done = true;
            Phase = ShotPhase.Results;
            LandingWindow = false;
            BoostArmed = false;
        }
    }
}
