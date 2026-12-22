using System.Collections.Generic;
using UnityEngine;

namespace AxeThrowing
{
    /// <summary>Match flow, input, axe animation and HUD. The one component in the scene.</summary>
    public class Game : MonoBehaviour
    {
        public enum State { Title, Aiming, Charging, Flying, Result, Over }

        public const int ThrowsPerMatch = 10;
        const string BestKey = "AxeThrowing.Best";

        public State Phase { get; private set; }
        public int Total { get; private set; }
        public int ThrowNumber { get; private set; }
        public ThrowPlan LastThrow { get; private set; }
        public float Distance { get; private set; }

        Camera view;
        Transform target;
        AudioSource audioSource;
        AudioClip thunk, clank, whoosh, chime;

        GameObject held;                       // the axe in hand or in the air
        readonly List<GameObject> spent = new List<GameObject>();
        readonly List<Chip> chips = new List<Chip>();
        readonly List<int?> scores = new List<int?>();

        Vector2 aim;
        float charge, chargeTime, flightClock, resultClock, shake;
        Vector3 tumbleVelocity, tumbleSpin;
        bool tumbling, showGuide = true, newBest;
        string banner = "", hint = "";
        int streak;

        static bool Touch => Application.isMobilePlatform;

        // Touch screens: these buttons sit on the 720-high canvas, bottom left.
        static readonly Rect GuideButton = new Rect(20f, 630f, 170f, 70f);
        static readonly Rect CancelButton = new Rect(20f, 540f, 170f, 70f);

        // The part of the screen clear of notches and camera holes, and the canvas scale.
        static Rect Safe => Screen.safeArea;
        static float UiScale => Safe.height / 720f;

        static Vector2 ToCanvas(Vector3 screen)
        {
            return new Vector2((screen.x - Safe.x) / UiScale, (Safe.yMax - screen.y) / UiScale);
        }

        class Chip
        {
            public Transform Body;
            public Vector3 Velocity;
            public float Life;
        }

        static float DistanceForThrow(int number)
        {
            return number <= 3 ? 4f : number <= 7 ? 5f : 6.5f;
        }

        void Awake()
        {
            Application.targetFrameRate = Touch ? 60 : 120;
            if (Touch) Screen.sleepTimeout = SleepTimeout.NeverSleep;
            view = Camera.main;
            Arena.Build(view);
            target = Arena.BuildTarget();
            audioSource = gameObject.AddComponent<AudioSource>();
            thunk = Sounds.Thunk();
            clank = Sounds.Clank();
            whoosh = Sounds.Whoosh();
            chime = Sounds.Cheer();
            SetDistance(4f);
            Phase = State.Title;
        }

        void SetDistance(float distance)
        {
            Distance = distance;
            target.position = new Vector3(0f, 0f, distance);
        }

        public void StartMatch()
        {
            ClearAxes();
            scores.Clear();
            for (int i = 0; i < ThrowsPerMatch; i++) scores.Add(null);
            Total = 0;
            streak = 0;
            ThrowNumber = 1;
            newBest = false;
            NextThrow();
        }

        void ClearAxes()
        {
            if (held != null) Destroy(held);
            foreach (GameObject axe in spent) Destroy(axe);
            spent.Clear();
        }

        void NextThrow()
        {
            float distance = DistanceForThrow(ThrowNumber);
            if (!Mathf.Approximately(distance, Distance)) ClearAxes(); // the stand is moving
            SetDistance(distance);
            // Keep the last few axes in the board without letting it get crowded.
            while (spent.Count > 2)
            {
                Destroy(spent[0]);
                spent.RemoveAt(0);
            }
            held = Art.Axe();
            aim = new Vector2(0f, ThrowMath.BoardCentreHeight);
            charge = 0f;
            chargeTime = 0f;
            tumbling = false;
            banner = "";
            hint = "";
            Phase = State.Aiming;
        }

        /// <summary>Release the axe toward a board-plane point with the given power.</summary>
        public void Release(Vector2 aimPoint, float power)
        {
            if (Phase != State.Aiming && Phase != State.Charging) return;
            LastThrow = ThrowMath.Plan(aimPoint, Distance, power);
            flightClock = 0f;
            Phase = State.Flying;
            audioSource.PlayOneShot(whoosh);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateChips(dt);

            if (Input.GetKeyDown(KeyCode.H)) showGuide = !showGuide;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Phase == State.Title) Application.Quit();
                else if (Phase == State.Charging) Phase = State.Aiming;
                else
                {
                    ClearAxes();
                    Phase = State.Title;
                }
                return;
            }

            switch (Phase)
            {
                case State.Title:
                case State.Over:
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) StartMatch();
                    break;

                case State.Aiming:
                    // A finger only aims while it is on the screen.
                    bool pressed = Input.GetMouseButtonDown(0) &&
                        !(Touch && GuideButton.Contains(ToCanvas(Input.mousePosition)));
                    if (!Touch || pressed) UpdateAim();
                    charge = 0f;
                    PoseHeldAxe();
                    if (pressed)
                    {
                        chargeTime = 0f;
                        Phase = State.Charging;
                    }
                    break;

                case State.Charging:
                    UpdateAim();
                    chargeTime += dt;
                    charge = Mathf.PingPong(chargeTime / 1.25f, 1f); // fills, then drains
                    PoseHeldAxe();
                    if (Input.GetMouseButtonDown(1)) Phase = State.Aiming;
                    else if (Input.GetMouseButtonUp(0))
                    {
                        // Lifting the finger on the cancel button puts the axe back.
                        if (Touch && CancelButton.Contains(ToCanvas(Input.mousePosition))) Phase = State.Aiming;
                        else Release(aim + Sway(), charge);
                    }
                    break;

                case State.Flying:
                    UpdateFlight(dt);
                    break;

                case State.Result:
                    resultClock += dt;
                    if (tumbling) UpdateTumble(dt);
                    bool skip = resultClock > 0.4f &&
                        (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space));
                    if (resultClock > 2.6f || skip) Advance();
                    break;
            }
        }

        void LateUpdate()
        {
            shake = Mathf.Max(0f, shake - Time.deltaTime * 4f);
            view.transform.position = new Vector3(0f, 1.75f, -0.45f) + Random.insideUnitSphere * (shake * 0.025f);
        }

        void UpdateAim()
        {
            Vector3 pointer = Input.mousePosition;
            if (Touch) pointer.y += Screen.height * 0.18f; // keep the crosshair above the finger
            Ray ray = view.ScreenPointToRay(pointer);
            var board = new Plane(Vector3.back, new Vector3(0f, 0f, Distance));
            if (board.Raycast(ray, out float along))
            {
                Vector3 p = ray.GetPoint(along);
                aim = new Vector2(Mathf.Clamp(p.x, -1f, 1f), Mathf.Clamp(p.y, 0.5f, 2.5f));
            }
        }

        // Hands are never perfectly still, and holding the axe back longer makes it worse.
        Vector2 Sway()
        {
            float amount = 0.012f + 0.045f * Mathf.Clamp01((chargeTime - 1.2f) / 3f);
            float t = Time.time * 1.7f;
            return new Vector2(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f) *
                   (amount * 2f);
        }

        void PoseHeldAxe()
        {
            float back = Phase == State.Charging ? charge : 0f;
            held.transform.position = ThrowMath.ReleasePoint +
                new Vector3(0.2f, -0.12f + back * 0.14f, -back * 0.16f);
            held.transform.rotation = Quaternion.Euler(-10f - back * 45f, -8f, -6f);
        }

        void UpdateFlight(float dt)
        {
            ThrowPlan plan = LastThrow;
            flightClock += dt;

            if (plan.Outcome == ThrowOutcome.Miss)
            {
                held.transform.position = plan.PositionAt(flightClock);
                held.transform.rotation = Quaternion.Euler(plan.SpinDegreesPerSecond * flightClock, 0f, 0f);
                Vector3 p = held.transform.position;
                if (p.y < 0.12f || p.z > 8.6f || Mathf.Abs(p.x) > 2.9f)
                {
                    bool high = p.y > 0.12f;
                    StartTumble(new Vector3(0f, 0.5f, -0.6f));
                    Finish("MISS", high ? "Over the top. Use less power." : "Short of the board. Use more power.");
                }
                return;
            }

            float t = Mathf.Min(flightClock, plan.FlightTime);
            held.transform.position = plan.PositionAt(t);
            held.transform.rotation = Quaternion.Euler(plan.SpinDegreesPerSecond * t, 0f, 0f);
            if (flightClock < plan.FlightTime) return;

            var contact = new Vector3(plan.HitPoint.x, plan.HitPoint.y, Distance);
            if (plan.Outcome == ThrowOutcome.Stick)
            {
                // Seat the blade edge just inside the wood at the angle it arrived.
                held.transform.position = contact + new Vector3(0f, 0f, 0.025f) -
                    held.transform.rotation * ThrowMath.EdgeOffset;
                audioSource.PlayOneShot(thunk);
                shake = 1f;
                SpawnChips(contact, 14);

                if (plan.KillShot) Finish("KILL SHOT!  +" + plan.Points, "");
                else if (plan.Points == 6) Finish("BULLSEYE!  +6", "");
                else if (plan.Points > 0) Finish("+" + plan.Points, "");
                else Finish("STUCK, NO SCORE", "It stuck outside the rings.");
                if (plan.KillShot || plan.Points == 6) audioSource.PlayOneShot(chime);
            }
            else
            {
                audioSource.PlayOneShot(clank);
                shake = 0.5f;
                SpawnChips(contact, 4);
                held.transform.position -= new Vector3(0f, 0f, 0.05f);
                StartTumble(new Vector3(plan.Velocity.x * 0.1f, 1.2f, -1.8f));
                string why = plan.ImpactAngle < 180f || plan.AngleError < 0f
                    ? "Under-rotated: too much power."
                    : "Over-rotated: not enough power.";
                Finish("BOUNCE", why);
            }
        }

        void StartTumble(Vector3 velocity)
        {
            tumbling = true;
            tumbleVelocity = velocity;
            tumbleSpin = new Vector3(Random.Range(-500f, -250f), Random.Range(-90f, 90f), Random.Range(-90f, 90f));
        }

        void UpdateTumble(float dt)
        {
            tumbleVelocity.y -= ThrowMath.Gravity * dt;
            held.transform.position += tumbleVelocity * dt;
            held.transform.Rotate(tumbleSpin * dt, Space.World);
            if (held.transform.position.y < 0.04f)
            {
                Vector3 p = held.transform.position;
                held.transform.position = new Vector3(p.x, 0.04f, p.z);
                held.transform.rotation = Quaternion.Euler(0f, held.transform.eulerAngles.y, 90f); // lie flat
                tumbling = false;
                audioSource.PlayOneShot(clank, 0.3f);
            }
        }

        void Finish(string title, string detail)
        {
            int points = LastThrow.Outcome == ThrowOutcome.Stick ? LastThrow.Points : 0;
            scores[ThrowNumber - 1] = points;
            Total += points;
            streak = points > 0 ? streak + 1 : 0;
            banner = title;
            hint = detail.Length == 0 && streak >= 3 ? streak + " in a row!" : detail;
            resultClock = 0f;
            Phase = State.Result;
        }

        void Advance()
        {
            spent.Add(held);
            held = null;
            if (ThrowNumber >= ThrowsPerMatch)
            {
                newBest = Total > PlayerPrefs.GetInt(BestKey, 0);
                if (newBest)
                {
                    PlayerPrefs.SetInt(BestKey, Total);
                    PlayerPrefs.Save();
                }
                Phase = State.Over;
                return;
            }
            ThrowNumber++;
            NextThrow();
        }

        void SpawnChips(Vector3 at, int count)
        {
            Material material = Art.Mat(new Color(0.78f, 0.6f, 0.36f));
            var root = new GameObject("Chips").transform;
            for (int i = 0; i < count; i++)
            {
                Vector3 size = new Vector3(0.008f, 0.008f, Random.Range(0.02f, 0.05f));
                Transform body = Art.Part(PrimitiveType.Cube, "Chip", root, at, size, material).transform;
                body.rotation = Random.rotation;
                chips.Add(new Chip
                {
                    Body = body,
                    Life = Random.Range(0.4f, 0.9f),
                    Velocity = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.3f, 1.6f), Random.Range(-1.6f, -0.3f))
                });
            }
            Destroy(root.gameObject, 2f);
            Destroy(material, 2f);
        }

        void UpdateChips(float dt)
        {
            for (int i = chips.Count - 1; i >= 0; i--)
            {
                Chip c = chips[i];
                c.Life -= dt;
                if (c.Body == null || c.Life <= 0f)
                {
                    if (c.Body != null) Destroy(c.Body.gameObject);
                    chips.RemoveAt(i);
                    continue;
                }
                c.Velocity.y -= ThrowMath.Gravity * dt;
                c.Body.position += c.Velocity * dt;
            }
        }

        // ---------------- HUD ----------------

        GUIStyle text;

        void Label(Rect rect, string value, int size, Color colour,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            text.fontSize = size;
            text.alignment = anchor;
            text.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), value, text);
            text.normal.textColor = colour;
            GUI.Label(rect, value, text);
        }

        static void Box(Rect rect, Color colour)
        {
            Color old = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (text == null) text = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = true };

            // Lay everything out on a 720-pixel-high canvas, whatever the window size.
            float scale = UiScale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Safe.x, Screen.height - Safe.yMax, 0f), Quaternion.identity,
                new Vector3(scale, scale, 1f));
            float width = Safe.width / scale;
            GUI.skin.button.fontSize = 24;
            float mid = width / 2f;
            var gold = new Color(1f, 0.8f, 0.25f);
            var pale = new Color(0.92f, 0.88f, 0.8f);
            int best = PlayerPrefs.GetInt(BestKey, 0);

            if (Phase == State.Title)
            {
                Box(new Rect(mid - 330f, 110f, 660f, 470f), new Color(0f, 0f, 0f, 0.78f));
                Label(new Rect(mid - 330f, 130f, 660f, 90f), "TIMBER & IRON", 62, gold);
                Label(new Rect(mid - 330f, 210f, 660f, 40f), "Axe Throwing", 26, pale);
                Label(new Rect(mid - 290f, 265f, 580f, 190f),
                    (Touch
                        ? "Touch and hold to wind up; slide to aim\nThe crosshair sits above your finger\n" +
                          "Let go in the green zone so the blade lands first\nSlide to CANCEL to put the axe back\n"
                        : "Move the mouse to aim\nHold the left button to wind up, release to throw\n" +
                          "Release in the green zone so the blade lands first\nRight click cancels  -  H hides the green zone\n") +
                    ThrowsPerMatch + " throws, three distances, blue dots are worth " + ThrowMath.KillShotPoints,
                    21, pale);
                Label(new Rect(mid - 330f, 462f, 660f, 30f), "Best score: " + best, 22, gold);
                if (GUI.Button(new Rect(mid - 130f, 500f, 260f, 66f), Touch ? "THROW" : "THROW  (Space)")) StartMatch();
                return;
            }

            // Score panel
            Box(new Rect(16f, 16f, 220f, 96f), new Color(0f, 0f, 0f, 0.65f));
            Label(new Rect(30f, 20f, 200f, 46f), "Score  " + Total, 34, gold, TextAnchor.MiddleLeft);
            Label(new Rect(30f, 68f, 200f, 34f), "Best  " + best, 20, pale, TextAnchor.MiddleLeft);

            Box(new Rect(width - 236f, 16f, 220f, 96f), new Color(0f, 0f, 0f, 0.65f));
            Label(new Rect(width - 226f, 20f, 200f, 46f), "Throw " + ThrowNumber + " / " + ThrowsPerMatch,
                26, pale, TextAnchor.MiddleRight);
            Label(new Rect(width - 226f, 68f, 200f, 34f), Distance.ToString("0.#") + " m", 22, gold,
                TextAnchor.MiddleRight);

            for (int i = 0; i < scores.Count; i++)
            {
                var cell = new Rect(mid - ThrowsPerMatch * 22f + i * 44f, 20f, 40f, 40f);
                Box(cell, i == ThrowNumber - 1 ? new Color(0.45f, 0.3f, 0.1f, 0.9f) : new Color(0f, 0f, 0f, 0.65f));
                Label(cell, scores[i].HasValue ? scores[i].Value.ToString() : "-", 20, pale);
            }

            if (Phase == State.Aiming || Phase == State.Charging)
            {
                DrawCrosshair();
                DrawPowerMeter(width);
                if (Touch)
                {
                    if (Phase == State.Charging)
                    {
                        Box(CancelButton, new Color(0.5f, 0.08f, 0.06f, 0.85f));
                        Label(CancelButton, "CANCEL", 26, pale);
                    }
                    else if (GUI.Button(GuideButton, showGuide ? "Guide: on" : "Guide: off"))
                    {
                        showGuide = !showGuide;
                    }
                }
            }

            if (Phase == State.Result)
            {
                Label(new Rect(0f, 90f, width, 70f), banner, 48, gold);
                Label(new Rect(0f, 158f, width, 36f), hint, 24, pale);
            }

            if (Phase == State.Over)
            {
                Box(new Rect(mid - 250f, 210f, 500f, 290f), new Color(0f, 0f, 0f, 0.82f));
                Label(new Rect(mid - 250f, 225f, 500f, 50f), "MATCH OVER", 34, pale);
                Label(new Rect(mid - 250f, 285f, 500f, 80f), Total.ToString(), 68, gold);
                Label(new Rect(mid - 250f, 370f, 500f, 36f), newBest ? "New best score!" : "Best: " + best, 22, pale);
                if (GUI.Button(new Rect(mid - 130f, 420f, 260f, 66f), Touch ? "Play again" : "Play again  (Space)")) StartMatch();
            }
        }

        void DrawCrosshair()
        {
            Vector2 point = aim + (Phase == State.Charging ? Sway() : Vector2.zero);
            Vector3 screen = view.WorldToScreenPoint(new Vector3(point.x, point.y, Distance));
            Vector2 canvas = ToCanvas(screen);
            float x = canvas.x;
            float y = canvas.y;
            var colour = new Color(1f, 1f, 1f, 0.95f);
            Box(new Rect(x - 16f, y - 1f, 10f, 3f), colour);
            Box(new Rect(x + 6f, y - 1f, 10f, 3f), colour);
            Box(new Rect(x - 1f, y - 16f, 3f, 10f), colour);
            Box(new Rect(x - 1f, y + 6f, 3f, 10f), colour);
        }

        void DrawPowerMeter(float width)
        {
            var bar = new Rect(width - 70f, 180f, 30f, 420f);
            Box(new Rect(bar.x - 4f, bar.y - 4f, bar.width + 8f, bar.height + 8f), new Color(0f, 0f, 0f, 0.7f));
            if (showGuide)
            {
                Vector2 window = ThrowMath.StickWindow(Distance);
                Box(new Rect(bar.x, bar.yMax - window.y * bar.height, bar.width, (window.y - window.x) * bar.height),
                    new Color(0.2f, 0.75f, 0.25f, 0.85f));
            }
            float level = bar.yMax - charge * bar.height;
            Box(new Rect(bar.x + 9f, level, bar.width - 18f, bar.yMax - level), new Color(1f, 0.75f, 0.2f, 0.9f));
            Box(new Rect(bar.x - 8f, level - 2f, bar.width + 16f, 4f), Color.white);
            Label(new Rect(bar.x - 40f, bar.yMax + 8f, 110f, 26f), "POWER", 18, Color.white);
        }
    }
}
