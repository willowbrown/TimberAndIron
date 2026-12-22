using UnityEngine;

namespace AxeThrowing
{
    public enum ThrowOutcome { Stick, Bounce, Miss }

    /// <summary>Everything about one throw, worked out at the moment of release.</summary>
    public struct ThrowPlan
    {
        public Vector3 Start;
        public Vector3 Velocity;
        public float SpinDegreesPerSecond;
        public float FlightTime;          // seconds until the axe reaches the board
        public float ImpactAngle;         // total rotation at the board, degrees
        public float AngleError;          // -180..180, 0 = blade square to the wood
        public Vector2 HitPoint;          // board-plane x / height of the blade edge
        public ThrowOutcome Outcome;
        public int Points;
        public bool KillShot;

        public Vector3 PositionAt(float t)
        {
            return Start + Velocity * t + 0.5f * t * t * new Vector3(0f, -ThrowMath.Gravity, 0f);
        }
    }

    /// <summary>Pure throwing and scoring rules. Tune the game here.</summary>
    public static class ThrowMath
    {
        public const float Gravity = 9.81f;
        public const float MinSpeed = 6f;
        public const float MaxSpeed = 16f;
        public const float StickTolerance = 35f;

        public const float BoardCentreHeight = 1.5f;
        public const float BoardHalfSize = 0.65f;

        public static readonly float[] RingRadii = { 0.08f, 0.18f, 0.29f, 0.40f, 0.52f };
        public static readonly int[] RingPoints = { 6, 4, 3, 2, 1 };

        public const float KillShotRadius = 0.055f;
        public const int KillShotPoints = 8;
        public static readonly Vector2[] KillShots =
        {
            new Vector2(-0.40f, BoardCentreHeight + 0.40f),
            new Vector2(0.40f, BoardCentreHeight + 0.40f)
        };

        /// <summary>Where the axe leaves the hand.</summary>
        public static readonly Vector3 ReleasePoint = new Vector3(0.22f, 1.55f, 0.55f);

        /// <summary>Cutting edge of the blade, relative to the axe's spin centre.</summary>
        public static readonly Vector3 EdgeOffset = new Vector3(0f, 0.2f, 0.15f);

        /// <summary>The speed that gives exactly one clean rotation from this distance.</summary>
        public static float IdealSpeed(float distance)
        {
            return 9f + (distance - 4f) * 1.4f;
        }

        public static float SpeedForCharge(float charge)
        {
            return Mathf.Lerp(MinSpeed, MaxSpeed, Mathf.Clamp01(charge));
        }

        public static float ChargeForSpeed(float speed)
        {
            return Mathf.InverseLerp(MinSpeed, MaxSpeed, speed);
        }

        /// <summary>The range of meter charge that will stick from this distance.</summary>
        public static Vector2 StickWindow(float distance)
        {
            float ideal = IdealSpeed(distance);
            float slow = ideal * 360f / (360f + StickTolerance);
            float fast = ideal * 360f / (360f - StickTolerance);
            return new Vector2(ChargeForSpeed(slow), ChargeForSpeed(fast));
        }

        /// <param name="aim">Board-plane point the player is aiming at (x, height).</param>
        /// <param name="distance">Z position of the board face.</param>
        /// <param name="charge">Power meter value, 0..1.</param>
        public static ThrowPlan Plan(Vector2 aim, float distance, float charge)
        {
            float ideal = IdealSpeed(distance);
            float speed = SpeedForCharge(charge);

            // Solve the arc so that an ideal-speed throw lands exactly on the aim point.
            float travel = distance - EdgeOffset.z - ReleasePoint.z;
            float idealTime = travel / ideal;
            var idealVelocity = new Vector3(
                (aim.x - ReleasePoint.x) / idealTime,
                (aim.y - EdgeOffset.y - ReleasePoint.y + 0.5f * Gravity * idealTime * idealTime) / idealTime,
                ideal);

            // Weaker or stronger throws keep the same direction, so they land low or high.
            var plan = new ThrowPlan
            {
                Start = ReleasePoint,
                Velocity = idealVelocity * (speed / ideal),
                SpinDegreesPerSecond = 360f / idealTime
            };
            plan.FlightTime = travel / plan.Velocity.z;
            plan.ImpactAngle = plan.SpinDegreesPerSecond * plan.FlightTime;
            plan.AngleError = Mathf.DeltaAngle(0f, plan.ImpactAngle);

            Vector3 centre = plan.PositionAt(plan.FlightTime);
            plan.HitPoint = new Vector2(centre.x, centre.y + EdgeOffset.y);

            bool onBoard = Mathf.Abs(plan.HitPoint.x) <= BoardHalfSize &&
                           Mathf.Abs(plan.HitPoint.y - BoardCentreHeight) <= BoardHalfSize;
            if (!onBoard)
            {
                plan.Outcome = ThrowOutcome.Miss;
            }
            else if (plan.ImpactAngle > 180f && Mathf.Abs(plan.AngleError) <= StickTolerance)
            {
                plan.Outcome = ThrowOutcome.Stick;
                plan.Points = Score(plan.HitPoint, out plan.KillShot);
            }
            else
            {
                plan.Outcome = ThrowOutcome.Bounce;
            }
            return plan;
        }

        public static int Score(Vector2 hit, out bool killShot)
        {
            foreach (Vector2 dot in KillShots)
            {
                if (Vector2.Distance(hit, dot) <= KillShotRadius)
                {
                    killShot = true;
                    return KillShotPoints;
                }
            }
            killShot = false;
            float r = Vector2.Distance(hit, new Vector2(0f, BoardCentreHeight));
            for (int i = 0; i < RingRadii.Length; i++)
            {
                if (r <= RingRadii[i]) return RingPoints[i];
            }
            return 0;
        }
    }
}
