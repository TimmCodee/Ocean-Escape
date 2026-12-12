using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OceanEscape
{
    [DefaultExecutionOrder(200)]
    public sealed class VictoryCinematicController : MonoBehaviour
    {
        [Header("Arena")]
        [SerializeField] private Camera arenaCamera;
        [SerializeField] private Canvas combatCanvas;

        [Header("Timing")]
        [SerializeField, Min(.1f)] private float collapseSeconds = 3f;
        [SerializeField, Min(.1f)] private float awakeningSeconds = 3f;
        [SerializeField, Min(.1f)] private float transformationSeconds = 4f;
        [SerializeField, Min(.1f)] private float diveSeconds = 3f;
        [SerializeField, Min(.1f)] private float underwaterSeconds = 6f;
        [SerializeField, Min(.1f)] private float epilogueSeconds = 4f;
        [SerializeField, Min(.1f)] private float skipHoldSeconds = .9f;

        [Header("Artwork")]
        [SerializeField] private Texture2D mermaidArt;
        [SerializeField] private Texture2D coveArt;
        [SerializeField] private Texture2D reefArt;
        [SerializeField] private Texture2D fishArt;
        [SerializeField] private Texture2D coralArt;
        [SerializeField] private Texture2D shellArt;
        [SerializeField] private Texture2D sparkArt;

        [Header("Audio")]
        [SerializeField] private AudioClip awakeningMusic;
        [SerializeField] private AudioClip endingMusic;
        [SerializeField] private AudioClip shellChime;
        [SerializeField] private AudioClip transformationChime;
        [SerializeField] private AudioClip splashSound;
        [SerializeField] private AudioClip underwaterAmbience;

        private static readonly Color Ink = new(.025f, .11f, .16f);
        private static readonly Color Gold = new(1f, .82f, .45f);
        private static readonly Color Aqua = new(.37f, 1f, .87f);
        private static readonly Color Foam = new(.94f, 1f, .97f);
        private Vector2 WaterEntry => ending != null ? ending.oceanEntry : new Vector2(.72f, .27f);
        private enum Beat { None, Collapse, Awakening, Transformation, Dive, Underwater, Epilogue, Results }

        private LevelRoute.Ending ending;
        private bool Tropical => ending != null && ending.coastalDive;
        private RawImage crown, outerRing, ruins;
        private RawImage[] plants;
        private ArenaFight fight;
        private SpriteRenderer runner;
        private SpriteRenderer weapon;
        private SpriteRenderer crab;
        private Transform crabVisual;
        private Vector3 runnerStart, crabStart, crabScale, cameraStart;
        private Quaternion crabRotation, weaponRotation;
        private bool hadWeapon;
        private float cameraSize, direction;
        private float elapsed, hold;
        private bool collapsed, splashed, keyboardReleased;
        private Beat beat;
        private string stats;

        private AudioSource speaker, ambience;
        private RectTransform stage;
        private RawImage cove, reef, wash, glow, circle, ripple, flash, skipTrack, skipFill;
        private MermaidSwimGraphic mermaid;
        private RawImage[] shells, dust, motes, bubbles, fish, coral, rays;
        private CanvasGroup epilogue, results;
        private Text quote, endingTitle, endingSubtitle, skipHint;
        private Texture2D softLight, ringArt, rayArt;
        private Font font;

        public void Begin(ArenaFight encounter)
        {
            if (fight != null)
                return;

            fight = encounter;
            ending = LevelRoute.ForScene(encounter.gameObject.scene.name)?.ending;
            if (ending != null)
            {
                diveSeconds = ending.diveSeconds;
                underwaterSeconds = ending.swimSeconds;

            }
            var progress = fight.Loadout.Progress;
            string equipment = progress.PurchasedEquipment.Count == 0 ? "None" :
                string.Join(", ", progress.PurchasedEquipment.Select(item => item.displayName));
            stats = $"Difficulty   {fight.Difficulty.Level}\n" +
                $"Shells collected   {progress.ShellsCollected:N0}     •     Shells spent   {progress.ShellsSpent:N0}\n" +
                $"Equipment purchased   {equipment}\n" +
                $"Total playtime   {Clock(progress.ElapsedSeconds)}     •     Boss fight   {Clock(fight.CombatSeconds)}\n" +
                $"Boss damage dealt   {fight.DamageDealt:N0}     •     Status   Complete";

            runner = fight.Player.CinematicRunner;
            weapon = fight.Player.CinematicWeapon;
            crab = fight.Boss.CinematicSprite;
            crabVisual = fight.Boss.CinematicVisual;
            runnerStart = runner.transform.position;
            hadWeapon = weapon.enabled;
            weaponRotation = weapon.transform.localRotation;
            crabStart = crabVisual.position;
            crabScale = crabVisual.localScale;
            crabRotation = crabVisual.localRotation;
            direction = crabStart.x >= runnerStart.x ? 1f : -1f;
            cameraStart = arenaCamera.transform.position;
            cameraSize = arenaCamera.orthographicSize;

            combatCanvas.gameObject.SetActive(false);
            fight.Effects.enabled = false;
            fight.Player.enabled = false;
            fight.Player.GetComponent<Rigidbody2D>().simulated = false;
            fight.Boss.enabled = false;
            CreateStage();
            Replay();
        }

        private static string Clock(double seconds) => TimeSpan.FromSeconds(Math.Max(0, seconds)).ToString(@"hh\:mm\:ss");

        private void Replay()
        {
            elapsed = hold = 0;
            collapsed = splashed = keyboardReleased = false;
            beat = Beat.None;
            results.gameObject.SetActive(false);
            epilogue.gameObject.SetActive(true);
            Soundtrack.PlayEnding(null);
            ambience.Stop();
            Draw(0);
        }

        private void Update()
        {
            if (fight == null || beat == Beat.Results)
                return;

            float delta = Time.unscaledDeltaTime;
            bool pressing = Keyboard.current?.escapeKey.isPressed == true;
            keyboardReleased |= !pressing;
            hold = keyboardReleased && pressing ? hold + delta : 0f;
            skipFill.rectTransform.anchorMax = new Vector2(Ratio(hold, skipHoldSeconds), 1f);
            if (hold >= skipHoldSeconds)
                ShowResults();
            else
                Draw(elapsed += delta);
        }

        private void Draw(float time)
        {
            float awakeningAt = collapseSeconds;
            float transformAt = awakeningAt + awakeningSeconds;
            float diveAt = transformAt + transformationSeconds;
            float underwaterAt = diveAt + diveSeconds;
            float epilogueAt = underwaterAt + underwaterSeconds;
            if (time >= epilogueAt + epilogueSeconds)
            {
                ShowResults();
                return;
            }

            Beat next = time < awakeningAt ? Beat.Collapse : time < transformAt ? Beat.Awakening :
                time < diveAt ? Beat.Transformation : time < underwaterAt ? Beat.Dive :
                time < epilogueAt ? Beat.Underwater : Beat.Epilogue;
            if (beat != next)
                Enter(next);

            float collapse = Ratio(time, collapseSeconds);
            float awaken = Ratio(time - awakeningAt, awakeningSeconds);
            float transform = Ratio(time - transformAt, transformationSeconds);
            float dive = Ratio(time - diveAt, diveSeconds);
            float swim = Ratio(time - underwaterAt, underwaterSeconds);
            float end = Ratio(time - epilogueAt, epilogueSeconds);
            float reveal = Ease(Mathf.InverseLerp(.33f, .86f, transform));
            float coveFade = Ease(Mathf.InverseLerp(0, .30f, dive));
            float reefFade = Ease(Mathf.InverseLerp(.78f, .99f, dive));

            PoseArena(time, collapse, awaken, transform);
            Colorize(cove, Color.white, Tropical ? 0 : coveFade);
            Colorize(reef, Color.white, reefFade);
            Position(cove, new Vector2(.51f - .04f * dive, .5f));
            Position(reef, new Vector2(.55f - .10f * swim, .51f + .022f * swim));
            Colorize(wash, Color.Lerp(Aqua, Ink, Mathf.Max(coveFade, end)), .10f * awaken * (1f - coveFade) + .25f * Ease(end));

            Vector3 body = runner.transform.position + Vector3.up * .32f;
            Vector2 hero = Project(body);
            Vector2 liftCenter = hero;
            if (!Tropical && next >= Beat.Dive)
                hero = Curve(hero, new Vector2(.56f, .86f), new Vector2(.70f, .69f), WaterEntry, dive);

            if (Tropical && next >= Beat.Dive)
            {
                hero = CoastalFlight(body, dive);
                Lagoon(time, dive, swim, reefFade);
            }

            if (next >= Beat.Underwater)
                hero = Curve(Tropical ? hero : WaterEntry, new Vector2(.68f, .39f), new Vector2(.72f, .54f), new Vector2(.82f, .67f), Ease(swim));

            float heroSize = Mathf.Lerp(.29f, .245f, dive) * Mathf.Lerp(1f, .075f, Ease(swim));
            Place(mermaid, hero, ArtSize(mermaidArt, heroSize * 1080f));
            mermaid.rectTransform.localRotation = Quaternion.Euler(0, 0,
                12f * Mathf.Sin(dive * Mathf.PI) - 48f * Ease(Mathf.InverseLerp(.51f, .9f, dive)) * (1f - Ease(swim * 6f))
                + (-38f + Mathf.Sin(time * 4f) * 5f) * Ease(swim * 4f));
            if (Tropical)
            {
                float turn = Ease(Mathf.InverseLerp(.55f, .78f, dive));
                float recover = Ease(Mathf.InverseLerp(.78f, 1, dive));
                float angle = -33 * Pulse(dive, .24f, .22f) + 13 * Pulse(dive, .52f, .07f)
                    - 148 * turn + 101 * recover + 6 * Mathf.Sin(time * 3) * reefFade;
                mermaid.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            }
            mermaid.Pose(time, Mathf.Lerp(.022f, .10f, reefFade), reveal * 1.15f - .13f * (1f - reveal));
            Colorize(mermaid, Color.Lerp(Color.white, Aqua, .38f * swim),
                Ease(reveal * 2f) * (1f - Ease(Mathf.InverseLerp(.78f, 1f, swim))));

            if (Tropical && next < Beat.Dive) Lagoon(time, 0, 0, 0);
            Magic(time, collapse, awaken, transform, coveFade, liftCenter);
            Ocean(time, dive, reefFade, swim, hero, end);
            Colorize(flash, Foam, Pulse(transform, .78f, .145f) * .67f + Pulse(dive, .79f, .13f) * .23f);
            SetEpilogue(next == Beat.Epilogue ? end : 0f);
        }

        private Vector2 CoastalFlight(Vector3 start, float dive)
        {
            // Fly across the live arena first, then pause over the lip before diving.
            float glide = Ease(dive / .47f);
            float leap = Mathf.InverseLerp(.51f, .78f, dive);
            Vector2 lip = ending.divingRock + Vector2.up * 1.18f;
            Vector2 world = Vector2.Lerp(start, lip, glide);
            world.y += Mathf.Sin(glide * Mathf.PI) * 1.75f;
            if (leap > 0)
                world = Curve(lip, lip + new Vector2(1.7f, 3.3f),
                    ending.oceanEntry + new Vector2(-.35f, 3.9f), ending.oceanEntry, leap);
            float sink = Ease(Mathf.InverseLerp(.78f, 1, dive));
            world.y -= 1.65f * sink;

            Vector3 from = arenaCamera.transform.position;
            Vector3 follow = new(world.x + 1.25f, Mathf.Max(2.05f, world.y - .15f), from.z);
            Vector3 shore = new(ending.oceanEntry.x - 2, ending.oceanEntry.y + 1.6f, from.z);
            arenaCamera.transform.position = Vector3.Lerp(from,
                Vector3.Lerp(follow, shore, Ease(leap)), Ease(dive / .34f));
            arenaCamera.orthographicSize = Mathf.Lerp(arenaCamera.orthographicSize, 4.65f, Ease(dive / .49f));
            return Project(world);
        }

        private void Lagoon(float time, float dive, float swim, float visibility)
        {
            Position(ruins, new Vector2(.59f - .19f * swim, .54f - .028f * swim));
            Colorize(ruins, new Color(.83f, 1, .95f), .46f * visibility);
            float spray = Mathf.InverseLerp(.76f, .99f, dive);
            var entry = Project(ending.oceanEntry);
            float spread = Ease(spray * 2.4f);
            Place(crown, entry + Vector2.up * (.085f * spread), new Vector2(560, 284) * spread);
            Colorize(crown, Foam, Mathf.Sin(Mathf.PI * spray));
            Place(outerRing, entry, new Vector2(740, 112) * Ease(spray));
            Colorize(outerRing, Aqua, Mathf.Sin(Mathf.PI * spray));
            for (int i = 0; i < plants.Length; i++)
            {
                float depth = i % 2 == 0 ? 1f : .63f;
                Place(plants[i], new Vector2(i * .158f - swim * depth * .32f, .02f),
                    new Vector2(275, 440 + 180 * Noise(i)) * depth);
                plants[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 8 * Mathf.Sin(time * 1.9f + i));
                Colorize(plants[i], Color.Lerp(Aqua, Color.white, depth), visibility);
            }
        }

        private void Enter(Beat next)
        {
            beat = next;
            switch (next)
            {
                case Beat.Awakening:
                    Soundtrack.PlayEnding(awakeningMusic);
                    Play(shellChime, .62f);
                    break;
                case Beat.Transformation:
                    Play(transformationChime, .58f);
                    break;
                case Beat.Underwater:
                    if (underwaterAmbience != null)
                    {
                        ambience.clip = underwaterAmbience;
                        ambience.volume = 0f;
                        ambience.Play();
                    }
                    break;
                case Beat.Epilogue:
                    Soundtrack.PlayEnding(endingMusic);
                    break;
            }
        }

        private void PoseArena(float time, float collapse, float awaken, float transform)
        {
            if (collapse >= .56f && !collapsed)
            {
                collapsed = true;
                fight.Effects.Play(ArenaEffects.Cue.Slam);
            }
            float fall = Ease(Mathf.InverseLerp(.19f, .74f, collapse));
            float stagger = Mathf.Sin(collapse * 24f) * (1f - fall);
            crabVisual.position = crabStart + new Vector3(direction * (fall * 1.15f + stagger * .18f), -.62f * fall, 0);
            crabVisual.localScale = Vector3.Scale(crabScale, new Vector3(1 + fall * .12f, 1 - fall * .38f, 1));
            crabVisual.localRotation = crabRotation * Quaternion.Euler(0, 0, direction * (stagger * 8f - 27f * fall));
            crab.color = Color.Lerp(Color.white, new Color(.72f, .69f, .78f), fall);
            runner.transform.position = runnerStart + Vector3.up * (1.45f * Ease(awaken) + .34f * Ease(transform)
                + .10f * Mathf.Sin(time * 3.4f) * awaken);
            var aura = Color.Lerp(Color.white, Aqua, .34f * awaken);
            aura.a = 1f - Ease(Mathf.InverseLerp(.43f, .82f, transform));
            runner.color = aura;
            weapon.enabled = hadWeapon && awaken < .9f;
            weapon.transform.localRotation = weaponRotation * Quaternion.Euler(0, 0, -(runner.flipX ? -1f : 1f) * 48f * Ease(collapse));
            weapon.color = new Color(1f, 1f, 1f, 1f - Ease(awaken));
            float shake = Pulse(collapse, .56f, .19f) * .095f;
            float focusX = Mathf.Clamp(runnerStart.x, -5f, 5f) * .38f * Ease(awaken);
            arenaCamera.transform.position = cameraStart + new Vector3(focusX + Mathf.Sin(time * 92f) * shake,
                Ease(awaken) * .26f + Mathf.Cos(time * 76f) * shake, 0);
            arenaCamera.orthographicSize = cameraSize * (1f + .10f * Ease(collapse) - .08f * Ease(awaken));
        }

        private void Magic(float time, float collapse, float awaken, float transform, float coveFade, Vector2 hero)
        {
            float magic = Ease(awaken * 2f) * (1f - coveFade);
            Vector2 landing = Project(new Vector3(crabStart.x + direction * .7f, fight.Ground(crabStart.x), 0));
            Vector2 ground = Project(new Vector3(runnerStart.x, fight.Ground(runnerStart.x), 0));
            Place(glow, hero, new Vector2(620, 550) * (1f + .25f * transform));
            Colorize(glow, Color.Lerp(Aqua, Gold, transform), .54f * magic);
            Place(circle, ground, new Vector2(400, 90) * Mathf.Lerp(.64f, 1f, awaken));
            Colorize(circle, Aqua, magic * (.73f + .12f * Mathf.Sin(time * 6f)));
            for (int i = 0; i < shells.Length; i++)
            {
                float angle = time * 1.65f + i * Mathf.PI * 2f / shells.Length;
                Place(shells[i], hero + new Vector2(Mathf.Cos(angle) * (.04f + .055f * awaken),
                    Mathf.Sin(angle) * .052f + (.025f * i - .09f) * awaken), new Vector2(44, 44) * (.8f + .17f * Mathf.Sin(angle)));
                shells[i].rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(angle) * 35f);
                Colorize(shells[i], Color.Lerp(Foam, Gold, .5f + .5f * Mathf.Sin(angle)),
                    magic * (1f - Ease(Mathf.InverseLerp(.65f, .95f, transform))));
            }

            float sand = Mathf.InverseLerp(.37f, .97f, collapse);
            for (int i = 0; i < dust.Length; i++)
            {
                float spread = Noise(i * 3 + 2);
                var position = landing + new Vector2((spread - .5f) * .26f * sand,
                    Mathf.Sin(sand * Mathf.PI) * (.015f + .054f * Noise(i * 3)));
                Place(dust[i], position, Vector2.one * (23 + 91 * Noise(i + 17)));
                Colorize(dust[i], Gold, .37f * Mathf.Sin(sand * Mathf.PI));
            }

            for (int i = 0; i < motes.Length; i++)
            {
                float flight = Mathf.Repeat(time * (.18f + .24f * Noise(i * 2)) + Noise(i), 1f);
                float angle = i * 2.4f + flight * 3f;
                Vector2 orbit = new(Mathf.Cos(angle) * .14f * flight, (flight - .4f) * .35f + .04f * Mathf.Sin(angle));
                Place(motes[i], hero + orbit, Vector2.one * (8 + 30 * Noise(i + 4)));
                Colorize(motes[i], i % 3 == 0 ? Gold : i % 3 == 1 ? Aqua : Tropical ? new Color(.15f,1,.52f) : Foam,
                    magic * Mathf.Sin(flight * Mathf.PI));
            }
        }

        private void Ocean(float time, float dive, float reefFade, float swim, Vector2 hero, float end)
        {
            if (dive >= .76f && !splashed)
            {
                splashed = true;
                Play(splashSound, .72f);
            }
            float splash = Mathf.InverseLerp(.75f, 1f, dive);
            Vector2 surface = Tropical ? Project(ending.oceanEntry) : WaterEntry + Vector2.up * .065f;
            Place(ripple, surface, new Vector2(280, 100) * Mathf.Lerp(.18f, 1.6f, splash));
            Colorize(ripple, Foam, Mathf.Sin(splash * Mathf.PI));
            for (int i = 0; i < bubbles.Length; i++)
            {
                float drift = Mathf.Repeat(time * (.19f + .25f * Noise(i)) + Noise(i + 29), 1f);
                Vector2 splashArc = new((Noise(i + 70) - .5f) * .29f * splash, Mathf.Sin(splash * Mathf.PI) * .2f * Noise(i + 20));
                Vector2 trail = new(-.07f - drift * .15f + .033f * Noise(i + 40), (drift - .25f) * .28f);
                Place(bubbles[i], Vector2.Lerp(surface + splashArc, hero + trail, reefFade),
                    Vector2.one * (6 + Noise(i + 26) * 25));
                Colorize(bubbles[i], Foam, Mathf.Max(Mathf.Sin(splash * Mathf.PI), reefFade * Mathf.Sin(drift * Mathf.PI)) * (1f - .8f * end));
            }
            for (int i = 0; i < rays.Length; i++)
            {
                Place(rays[i], new Vector2(.20f + i * .24f - .12f * swim, .72f), new Vector2(230, 1290));
                rays[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -18f + i * 4f + Mathf.Sin(time * .65f + i) * 4f);
                Colorize(rays[i], Tropical ? Foam : Aqua, reefFade * ((Tropical ? .22f : .11f) + Mathf.Sin(time + i) * .04f));
            }
            for (int i = 0; i < fish.Length; i++)
            {
                float travel = Mathf.Repeat(.12f + i * .127f + time * (.06f + .04f * Noise(i)), 1f);
                float x = Mathf.Lerp(-.17f, 1.17f, i % 2 == 0 ? travel : 1f - travel);
                float y = .28f + .48f * Noise(i + 12) + .023f * Mathf.Sin(time * 5 + i);
                Place(fish[i], new Vector2(x, y), ArtSize(fishArt, 62 + 79 * Noise(i + 34)));
                fish[i].rectTransform.localScale = new Vector3((i % 2 == 0 ? 1 : -1) * (.94f + .06f * Mathf.Sin(time * 14 + i)), 1, 1);
                Colorize(fish[i], Color.Lerp(Color.white, Aqua, Noise(i) * .48f), reefFade * (1f - .8f * end));
            }
            for (int i = 0; i < coral.Length; i++)
            {
                Place(coral[i], new Vector2(.02f + i * .36f - swim * (.09f + .031f * i), .02f), ArtSize(coralArt, 220 + 100 * Noise(i)));
                coral[i].rectTransform.localScale = new Vector3(i % 2 == 0 ? 1f : -1f, 1f, 1f);
                coral[i].rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 2 + i) * 3f);
                Colorize(coral[i], i % 2 == 0 ? new Color(.41f, .54f, .66f) : new Color(.50f, .45f, .69f), reefFade * .86f);
            }
            ambience.volume = .30f * reefFade * (1f - Ease(end));
        }

        private void SetEpilogue(float progress)
        {
            epilogue.alpha = Ease(progress * 3f);
            FadeText(quote, Ease(progress * 3.5f));
            FadeText(endingTitle, Ease(Mathf.InverseLerp(.38f, .77f, progress)));
            FadeText(endingSubtitle, Ease(Mathf.InverseLerp(.59f, .94f, progress)));
        }

        private void ShowResults()
        {
            if (beat == Beat.Results)
                return;
            beat = Beat.Results;
            runner.enabled = false;
            mermaid.enabled = false;
            Colorize(reef, Color.white, 1f);
            Colorize(flash, Foam, 0f);
            Colorize(wash, Ink, .55f);
            if (Tropical)
            {
                Lagoon(elapsed, 1, 1, 1);
                Colorize(ripple, Foam, 0);
                foreach (var bubble in bubbles) Colorize(bubble, Foam, 0);
            }
            ambience.Stop();
            Soundtrack.PlayEnding(endingMusic);
            epilogue.gameObject.SetActive(false);
            skipTrack.enabled = skipFill.enabled = skipHint.enabled = false;
            results.gameObject.SetActive(true);
        }

        private void ReplayFromResults()
        {
            runner.enabled = mermaid.enabled = true;
            skipTrack.enabled = skipFill.enabled = skipHint.enabled = true;
            skipFill.rectTransform.anchorMax = Vector2.up;
            Replay();
        }

        private void CreateStage()
        {
            var host = new GameObject("Return to the Ocean", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            host.transform.SetParent(transform, false);
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            stage = (RectTransform)host.transform;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            speaker = host.AddComponent<AudioSource>();
            ambience = host.AddComponent<AudioSource>();
            ambience.loop = true;
            ambience.playOnAwake = false;

            softLight = FieldTexture("Diffuse cinematic light", 0);
            ringArt = FieldTexture("Halo rim", 1);
            rayArt = FieldTexture("Soft sunlight shaft", 2);
            cove = MakeArt("Shoreline", coveArt);
            reef = MakeArt("Underwater reef", ending?.reef ? ending.reef : reefArt);
            if (Tropical)
            {
                ruins = MakeArt("Submerged ruins", reefArt);
                ruins.rectTransform.anchorMin = new Vector2(-.21f, -.14f);
                ruins.rectTransform.anchorMax = new Vector2(1.21f, 1.14f);
                ruins.rectTransform.sizeDelta = Vector2.zero;
            }
            foreach (var backdrop in new[] { cove, reef })
            {
                backdrop.rectTransform.anchorMin = new Vector2(-.18f, -.13f);
                backdrop.rectTransform.anchorMax = new Vector2(1.18f, 1.13f);
                backdrop.rectTransform.sizeDelta = Vector2.zero;
            }
            rays = MakePool("Sunlight", rayArt, 4);
            fish = MakePool("Reef fish", fishArt, 8);
            wash = Full("Color wash", stage);
            dust = MakePool("Sand cloud", softLight, 20);
            glow = MakeArt("Awakening light", softLight);
            circle = MakeArt("Shell circle", ringArt);
            shells = MakePool("Magic shell", shellArt, 9);
            motes = MakePool("Magic sparks", sparkArt, 38);
            mermaid = Element<MermaidSwimGraphic>("Mermaid", stage);
            mermaid.texture = mermaidArt;
            coral = MakePool("Foreground coral", coralArt, 4);
            bubbles = MakePool("Bubbles and spray", ringArt, 32);
            ripple = MakeArt("Surface ripple", ringArt);
            if (Tropical)
            {
                plants = MakePool("Lagoon kelp", ending.kelp, 10);
                crown = MakeArt("Breaking spray", ending.splash);
                outerRing = MakeArt("Outer ripple", ringArt);
            }
            flash = Full("Transformation flash", stage);

            epilogue = Panel("Epilogue", stage);
            var shade = Full("Epilogue shade", (RectTransform)epilogue.transform);
            shade.color = new Color(Ink.r, Ink.g, Ink.b, .64f);
            quote = Label(epilogue.transform, Tropical ? "Beyond the palms, the reef was waiting." : "The ocean was never her enemy.\nIt was always her home.", .63f, 48, Foam, FontStyle.Italic, 130);
            endingTitle = Label(epilogue.transform, "OCEAN ESCAPE", .43f, 67, Foam, FontStyle.Bold);
            endingSubtitle = Label(epilogue.transform, ending?.title ?? "Adventure Complete", .33f, 27, Gold, FontStyle.Bold);

            skipHint = Label(stage, "HOLD ESC TO SKIP", .043f, 17, Foam, FontStyle.Bold, 24);
            skipTrack = MakeArt("Skip hold track", Texture2D.whiteTexture);
            Place(skipTrack, new Vector2(.5f, .026f), new Vector2(160, 3));
            skipTrack.color = new Color(1, 1, 1, .32f);
            skipFill = Full("Skip hold progress", skipTrack.rectTransform);
            skipFill.color = Gold;

            results = Panel("Adventure results", stage);
            var panel = (RectTransform)results.transform;
            Full("Results shade", panel).color = new Color(Ink.r, Ink.g, Ink.b, .80f);
            var card = Full("Results card", panel);
            card.rectTransform.anchorMin = new Vector2(.15f, .125f);
            card.rectTransform.anchorMax = new Vector2(.85f, .875f);
            card.color = new Color(.03f, .18f, .22f, .98f);
            var cardRect = card.rectTransform;
            var rule = Element<RawImage>("Gold rule", cardRect);
            Place(rule, new Vector2(.5f, .91f), new Vector2(74, 3));
            rule.color = Gold;
            Label(cardRect, Tropical ? "J A D E   L A G O O N" : "R E T U R N   T O   T H E   O C E A N", .835f, 23, Aqua, FontStyle.Bold);
            Label(cardRect, "OCEAN ESCAPE", .71f, 72, Foam, FontStyle.Bold, 87);
            Label(cardRect, ending?.title ?? "Adventure Complete", .60f, 30, Gold, FontStyle.Bold);
            Label(cardRect, stats, .402f, 25, Foam, FontStyle.Normal, 235).lineSpacing = 1.28f;
            ActionButton(cardRect, "Play Again", .26f, true, () => SceneManager.LoadScene(LevelRoute.Current.gameplay));
            ActionButton(cardRect, "Main Menu", .50f, false, fight.ReturnToMenu);
            ActionButton(cardRect, "Replay Ending", .74f, false, ReplayFromResults);
        }

        private void ActionButton(RectTransform parent, string title, float x, bool primary, UnityEngine.Events.UnityAction action)
        {
            var image = Element<Image>(title, parent);
            Place(image, new Vector2(x, .12f), new Vector2(218, 53));
            image.raycastTarget = true;
            image.color = Color.white;
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = primary ? Aqua : new Color(.10f, .34f, .38f);
            colors.highlightedColor = primary ? Foam : new Color(.17f, .52f, .53f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Gold;
            button.colors = colors;
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Label(image.rectTransform, title, .5f, 22, primary ? Ink : Foam, FontStyle.Bold);
        }

        private Text Label(Transform parent, string content, float y, int size, Color color,
            FontStyle style, float height = 50)
        {
            Text label = Element<Text>(content.Split('\n')[0], parent);
            label.font = font;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.text = content;
            label.color = color;
            label.rectTransform.anchorMin = new Vector2(.04f, y);
            label.rectTransform.anchorMax = new Vector2(.96f, y);
            label.rectTransform.sizeDelta = new Vector2(0, height);
            return label;
        }

        private static CanvasGroup Panel(string label, RectTransform parent)
        {
            var node = new GameObject(label, typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            Stretch(rect);
            return node.GetComponent<CanvasGroup>();
        }

        private static T Element<T>(string name, Transform parent) where T : Graphic
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(T));
            node.transform.SetParent(parent, false);
            var graphic = node.GetComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private static RawImage Full(string name, RectTransform parent)
        {
            var image = Element<RawImage>(name, parent);
            Stretch(image.rectTransform);
            return image;
        }

        private RawImage MakeArt(string name, Texture texture)
        {
            var image = Element<RawImage>(name, stage);
            image.texture = texture;
            return image;
        }

        private RawImage[] MakePool(string name, Texture texture, int count) =>
            Enumerable.Range(1, count).Select(i => MakeArt($"{name} {i}", texture)).ToArray();

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(Graphic graphic, Vector2 position, Vector2 size)
        {
            graphic.rectTransform.anchorMin = graphic.rectTransform.anchorMax = position;
            graphic.rectTransform.anchoredPosition = Vector2.zero;
            graphic.rectTransform.sizeDelta = size;
        }

        private static void Position(Graphic graphic, Vector2 position) =>
            graphic.rectTransform.anchoredPosition = (position - Vector2.one * .5f) * graphic.rectTransform.parent.GetComponent<RectTransform>().rect.size;

        private static Vector2 ArtSize(Texture2D texture, float height) =>
            new(texture == null ? height : height * texture.width / texture.height, height);

        private Vector2 Project(Vector3 world) => arenaCamera.WorldToViewportPoint(world);

        private static void Colorize(Graphic image, Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            image.color = color;
        }

        private static void FadeText(Text text, float alpha) => Colorize(text, text.color, alpha);
        private static float Noise(int index) => Mathf.Repeat(Mathf.Sin(index * 127.1f + 311.7f) * 43758.54f, 1f);
        private static float Ratio(float time, float duration) => Mathf.Clamp01(time / Mathf.Max(.1f, duration));
        private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));
        private static float Pulse(float value, float center, float width) => Ease(1f - Mathf.Abs(value - center) / width);

        private static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float s = 1 - t;
            return s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d;
        }

        private static Texture2D FieldTexture(string label, int shape)
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = label, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new(2f * x / (size - 1) - 1f, 2f * y / (size - 1) - 1f);
                float distance = p.magnitude;
                float alpha = shape switch
                {
                    1 => .82f * Mathf.Exp(-Mathf.Pow((distance - .76f) * 20f, 2)),
                    2 => Mathf.Pow(Mathf.Max(0, 1f - Mathf.Abs(p.x)), 2f) * (1f - p.y * p.y),
                    _ => Mathf.Pow(Mathf.Max(0, 1f - distance), 2f)
                };
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void Play(AudioClip clip, float gain)
        {
            if (clip != null)
                speaker.PlayOneShot(clip, gain);
        }

        private void OnDestroy()
        {
            Destroy(softLight);
            Destroy(ringArt);
            Destroy(rayArt);
        }
    }
}
