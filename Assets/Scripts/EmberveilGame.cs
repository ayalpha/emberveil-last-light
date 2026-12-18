using System.Collections.Generic;
using UnityEngine;

namespace Emberveil
{
    public sealed class EmberveilGame : MonoBehaviour
    {
        private sealed class Enemy
        {
            public GameObject Body;
            public Collider Collider;
            public Vector3 Destination;
            public int Health;
            public bool Boss;
            public float FireAt;
            public float TelegraphStart;
            public float Seed;
            public LineRenderer Telegraph;
        }
        private sealed class Bolt
        {
            public GameObject Body;
            public Vector3 Velocity;
            public bool Friendly;
            public float Remaining;
        }
        private sealed class Spark
        {
            public GameObject Body;
            public Vector3 Velocity;
            public float Remaining;
        }

        private readonly RunState run = new RunState();
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<Bolt> bolts = new List<Bolt>();
        private readonly List<Spark> sparks = new List<Spark>();
        private readonly Dictionary<Collider, Enemy> enemyByCollider = new Dictionary<Collider, Enemy>();
        private readonly Vector3 heartPosition = new Vector3(0f, 1.25f, 0.9f);
        private ArenaVisuals art;
        private PicoHands hands;
        private RunicSoundscape sound;
        private GameObject heart;
        private GameObject rune;
        private Collider runeCollider;
        private Renderer runeRenderer;
        private LineRenderer wardRing;
        private LineRenderer aimLine;
        private TextMesh hud;
        private TextMesh message;
        private TextMesh runeLabel;
        private MaterialPropertyBlock heartTint;
        private float clock;
        private float spawnIn;
        private float intermissionIn;
        private float nextCast;
        private float damageFlash;
        private float hudIn;
        private bool suspended;

        private void Awake()
        {
            Application.targetFrameRate = 72;
            GameObject cameraObject = new GameObject("Warden view");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.localPosition = Vector3.up * 1.65f;
            cameraObject.tag = "MainCamera";
            Camera view = cameraObject.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.015f, 0.02f, 0.055f);
            view.nearClipPlane = 0.05f;
            view.farClipPlane = 70f;
            view.fieldOfView = 65f;
            cameraObject.AddComponent<AudioListener>();
            hands = gameObject.AddComponent<PicoHands>();
            hands.Initialize(view);
            art = gameObject.AddComponent<ArenaVisuals>();
            art.Build();
            sound = gameObject.AddComponent<RunicSoundscape>();
            sound.Initialize();
            heart = art.Shape("The Last Light", PrimitiveType.Sphere, heartPosition, Vector3.one * 0.3f, art.Gold);
            heartTint = new MaterialPropertyBlock();
            wardRing = art.Ring("Protective ward", heartPosition, 0.55f, 0.035f, art.Glow, false);
            wardRing.startColor = wardRing.endColor = new Color(0.15f, 0.8f, 1f, 0.8f);
            wardRing.gameObject.SetActive(false);
            rune = art.Shape("Begin and replay rune", PrimitiveType.Sphere, new Vector3(0f, 1.35f, 2.5f), Vector3.one * 0.36f, art.Gold, null, true);
            runeCollider = rune.GetComponent<Collider>();
            runeRenderer = rune.GetComponent<Renderer>();
            runeLabel = art.Text("PINCH TO BEGIN", new Vector3(0f, 0.98f, 2.5f), 0.055f);
            art.Text("E M B E R V E I L", new Vector3(0f, 3.35f, 4f), 0.11f);
            art.Text("L A S T   L I G H T", new Vector3(0f, 3.05f, 4f), 0.05f);
            hud = art.Text("", new Vector3(0f, 2.78f, 3.8f), 0.052f);
            message = art.Text("", new Vector3(0f, 2.15f, 3.5f), 0.058f);
            aimLine = new GameObject("Runic aim").AddComponent<LineRenderer>();
            aimLine.transform.SetParent(transform, false);
            aimLine.useWorldSpace = true;
            aimLine.positionCount = 2;
            aimLine.startWidth = 0.006f;
            aimLine.endWidth = 0.002f;
            aimLine.sharedMaterial = art.Glow;
            aimLine.enabled = false;
            RefreshHud();
        }

        private void Update()
        {
            bool blocked = !hands.HasFocus || !hands.Ready;
            if (blocked != suspended) { suspended = blocked; sound.SetPaused(blocked); }
            ShowAim();
            if (blocked)
            {
                wardRing.gameObject.SetActive(false);
                message.text = hands.NativeRequested && !hands.IsPico ? "PICO XR setup is unavailable.\nCheck the Android provider before playing."
                    : "PAUSED\nRaise your right hand and open it to resume.";
                return;
            }

            float delta = Mathf.Min(Time.deltaTime, 0.05f);
            clock += delta;
            damageFlash = Mathf.Max(0f, damageFlash - delta);
            heart.transform.localScale = Vector3.one * (0.3f + Mathf.Sin(clock * 2.3f) * 0.018f);
            heartTint.SetColor("_Color", damageFlash > 0f ? Color.red : new Color(1f, 0.53f, 0.12f));
            heart.GetComponent<Renderer>().SetPropertyBlock(heartTint);
            rune.transform.Rotate(0f, delta * 30f, delta * 20f);
            UpdateSparks(delta);

            bool menu = run.Phase == RunPhase.Ready || run.Phase == RunPhase.Victory || run.Phase == RunPhase.Defeat;
            runeRenderer.enabled = runeCollider.enabled = menu;
            runeLabel.gameObject.SetActive(menu);
            if (menu && (hands.StartPressed || (hands.CastPressed && AimsAtRune())))
            {
                ClearCombat();
                run.Reset();
                run.BeginWave();
                nextCast = clock + 0.15f;
                spawnIn = 1.4f;
                sound.Wave(art.Portals[1]);
                RefreshHud();
            }
            RunPhase previous = run.Phase;
            if (run.Phase == RunPhase.Combat)
            {
                run.Tick(delta, hands.WardHeld);
                wardRing.gameObject.SetActive(hands.WardHeld && run.Ward >= 1f);
                if (hands.CastPressed && clock >= nextCast)
                {
                    run.RecordShot();
                    CreateBolt(hands.Aim.origin + hands.Aim.direction * 0.12f, hands.Aim.direction * 15f, true);
                    sound.Cast(hands.Aim.origin);
                    nextCast = clock + 0.22f;
                }
                spawnIn -= delta;
                if (run.CanSpawn && enemies.Count < 5 && spawnIn <= 0f)
                {
                    SpawnEnemy();
                    spawnIn = 1.45f - run.Wave * 0.12f;
                }
                UpdateEnemies(delta);
                Physics.SyncTransforms();
                UpdateBolts(delta);
            }
            else
            {
                wardRing.gameObject.SetActive(false);
                if (run.Phase == RunPhase.Intermission)
                {
                    run.Tick(delta, false);
                    intermissionIn -= delta;
                    if (intermissionIn <= 0f)
                    {
                        run.BeginWave();
                        spawnIn = 1.2f;
                        sound.Wave(art.Portals[1]);
                    }
                }
            }
            if (previous == RunPhase.Combat && run.Phase != RunPhase.Combat)
            {
                ClearCombat();
                intermissionIn = 3f;
                Burst(heartPosition, run.Phase == RunPhase.Defeat ? art.Magenta : art.Gold, 12);
                sound.Wave(heartPosition);
            }
            hudIn -= delta;
            if (hudIn <= 0f) { RefreshHud(); hudIn = 0.1f; }
        }

        private bool AimsAtRune()
        {
            RaycastHit hit;
            return Physics.Raycast(hands.Aim, out hit, 12f) && hit.collider == runeCollider;
        }

        private void ShowAim()
        {
            aimLine.enabled = hands.Ready;
            if (!hands.Ready) return;
            RaycastHit hit;
            bool found = Physics.Raycast(hands.Aim, out hit, 18f);
            bool target = found && (hit.collider == runeCollider || enemyByCollider.ContainsKey(hit.collider));
            aimLine.startColor = aimLine.endColor = target ? new Color(1f, 0.75f, 0.2f, 0.7f) : new Color(0.2f, 0.8f, 1f, 0.4f);
            aimLine.SetPosition(0, hands.Aim.origin);
            aimLine.SetPosition(1, found ? hit.point : hands.Aim.GetPoint(12f));
        }

        private void SpawnEnemy()
        {
            bool boss = run.BossIsNext;
            int index = boss ? 1 : run.Spawned % art.Portals.Length;
            if (!run.RecordSpawn()) return;
            Vector3 point = art.Portals[index];
            GameObject body = art.Shape(boss ? "The Hollow Regent" : "Rift shade", PrimitiveType.Sphere, point,
                Vector3.one * (boss ? 1.2f : 0.62f), boss ? art.Dark : art.Magenta, null, true);
            art.Shape("Ember eye left", PrimitiveType.Cube, new Vector3(-0.18f, 0.07f, -0.46f), new Vector3(0.18f, 0.08f, 0.08f), art.Gold, body.transform);
            art.Shape("Ember eye right", PrimitiveType.Cube, new Vector3(0.18f, 0.07f, -0.46f), new Vector3(0.18f, 0.08f, 0.08f), art.Gold, body.transform);
            if (boss)
                for (int i = 0; i < 5; i++)
                    art.Shape("Regent crown", PrimitiveType.Cube, new Vector3((i - 2) * 0.2f, 0.48f, 0f), new Vector3(0.08f, 0.3f + (2 - Mathf.Abs(i - 2)) * 0.1f, 0.12f), art.Gold, body.transform);
            Enemy enemy = new Enemy { Body = body, Collider = body.GetComponent<Collider>(), Boss = boss,
                Health = boss ? 12 : run.Wave == 1 ? 1 : 2, FireAt = clock + 3.5f,
                TelegraphStart = clock + (boss ? 2.1f : 2.6f),
                Destination = new Vector3(point.x * 0.7f, point.y, boss ? 5f : 4.2f), Seed = run.Spawned * 1.7f };
            enemy.Telegraph = art.Ring(boss ? "Regent cast warning" : "Rift cast warning", point,
                boss ? 1.5f : 0.85f, boss ? 0.07f : 0.045f, boss ? art.Gold : art.Magenta, true);
            enemy.Telegraph.gameObject.SetActive(false);
            enemies.Add(enemy);
            enemyByCollider.Add(enemy.Collider, enemy);
            Burst(point, art.Magenta, 6);
        }

        private void UpdateEnemies(float delta)
        {
            foreach (Enemy enemy in enemies)
            {
                Vector3 destination = enemy.Destination + Vector3.up * Mathf.Sin(clock * 1.9f + enemy.Seed) * 0.22f;
                enemy.Body.transform.localPosition = Vector3.MoveTowards(enemy.Body.transform.localPosition, destination, delta * (enemy.Boss ? 0.4f : 0.75f));
                float timeToFire = enemy.FireAt - clock;
                if (timeToFire > 0f && clock >= enemy.TelegraphStart)
                {
                    enemy.Telegraph.gameObject.SetActive(true);
                    enemy.Telegraph.transform.localPosition = new Vector3(enemy.Body.transform.localPosition.x, 0.08f, enemy.Body.transform.localPosition.z);
                    float progress = 1f - Mathf.Clamp01(timeToFire / (enemy.FireAt - enemy.TelegraphStart));
                    float pulse = 0.55f + Mathf.Sin(clock * (enemy.Boss ? 13f : 9f)) * 0.25f + progress * 0.2f;
                    Color warning = enemy.Boss ? new Color(1f, 0.55f, 0.08f, pulse) : new Color(1f, 0.12f, 0.38f, pulse);
                    enemy.Telegraph.startColor = enemy.Telegraph.endColor = warning;
                }
                else if (timeToFire > 0f)
                {
                    enemy.Telegraph.gameObject.SetActive(false);
                }
                if (timeToFire > 0f) continue;
                enemy.Telegraph.gameObject.SetActive(false);
                Vector3 point = enemy.Body.transform.position;
                CreateBolt(point, (heartPosition - point).normalized * (enemy.Boss ? 2.9f : 2.2f), false);
                enemy.FireAt = clock + (enemy.Boss && enemy.Health <= 6 ? 0.85f : enemy.Boss ? 1.45f : 2.8f);
            }
        }

        private void CreateBolt(Vector3 point, Vector3 velocity, bool friendly)
        {
            GameObject body = art.Shape(friendly ? "Runic bolt" : "Rift bolt", PrimitiveType.Sphere, point,
                Vector3.one * (friendly ? 0.09f : 0.16f), friendly ? art.Cyan : art.Magenta);
            TrailRenderer trail = body.AddComponent<TrailRenderer>();
            trail.sharedMaterial = art.Glow;
            trail.time = friendly ? 0.16f : 0.32f;
            trail.startWidth = friendly ? 0.035f : 0.06f;
            trail.endWidth = 0f;
            trail.startColor = friendly ? Color.cyan : new Color(1f, 0.12f, 0.4f);
            trail.endColor = Color.clear;
            bolts.Add(new Bolt { Body = body, Velocity = velocity, Friendly = friendly, Remaining = friendly ? 2f : 8f });
        }

        private void UpdateBolts(float delta)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                if (run.Phase != RunPhase.Combat) break;
                Bolt bolt = bolts[i];
                Vector3 from = bolt.Body.transform.position;
                bolt.Remaining -= delta;
                bool remove = bolt.Remaining <= 0f;
                bool hitEnemy = false;
                if (bolt.Friendly)
                {
                    RaycastHit hit;
                    if (Physics.SphereCast(from, 0.08f, bolt.Velocity.normalized, out hit, bolt.Velocity.magnitude * delta))
                    {
                        Enemy enemy;
                        if (enemyByCollider.TryGetValue(hit.collider, out enemy))
                        {
                            hitEnemy = true;
                            run.RecordHit();
                            enemy.Health--;
                            if (enemy.Boss && enemy.Health == 6)
                            {
                                enemy.Body.GetComponent<Renderer>().sharedMaterial = art.Magenta;
                                Burst(enemy.Body.transform.position, art.Gold, 10);
                                sound.Wave(enemy.Body.transform.position);
                            }
                            Burst(hit.point, art.Cyan, 5);
                            sound.Impact(hit.point, false);
                            if (enemy.Health <= 0)
                            {
                                enemy.Collider.enabled = false;
                                enemyByCollider.Remove(enemy.Collider);
                                enemies.Remove(enemy);
                                Destroy(enemy.Telegraph.gameObject);
                                Destroy(enemy.Body);
                                run.RecordDefeat(enemy.Boss);
                            }
                        }
                        remove = true;
                    }
                    bolt.Body.transform.position += bolt.Velocity * delta;
                }
                else
                {
                    bolt.Body.transform.position = Vector3.MoveTowards(from, heartPosition, bolt.Velocity.magnitude * delta);
                    if (Vector3.Distance(bolt.Body.transform.position, heartPosition) < 0.15f)
                    {
                        WardImpact result = run.ReceiveImpact(hands.WardHeld);
                        bool blocked = result == WardImpact.Blocked;
                        Burst(heartPosition, blocked ? art.Cyan : art.Magenta, 7);
                        sound.Impact(heartPosition, blocked);
                        if (!blocked) damageFlash = 0.25f;
                        remove = true;
                    }
                }
                if (!remove) continue;
                if (bolt.Friendly && !hitEnemy) run.RecordMiss();
                Destroy(bolt.Body);
                bolts.RemoveAt(i);
            }
        }

        private void Burst(Vector3 point, Material material, int count)
        {
            for (int i = 0; i < count; i++)
                sparks.Add(new Spark { Body = art.Shape("Runic spark", PrimitiveType.Sphere, point, Vector3.one * 0.04f, material),
                    Velocity = UnityEngine.Random.onUnitSphere * 1.1f, Remaining = 0.45f });
        }

        private void UpdateSparks(float delta)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = sparks[i];
                spark.Remaining -= delta;
                spark.Body.transform.position += spark.Velocity * delta;
                spark.Body.transform.localScale = Vector3.one * Mathf.Max(0f, spark.Remaining) * 0.09f;
                if (spark.Remaining > 0f) continue;
                Destroy(spark.Body);
                sparks.RemoveAt(i);
            }
        }

        private void ClearCombat()
        {
            foreach (Enemy enemy in enemies)
            {
                enemy.Collider.enabled = false;
                Destroy(enemy.Telegraph.gameObject);
                Destroy(enemy.Body);
            }
            foreach (Bolt bolt in bolts) Destroy(bolt.Body);
            enemies.Clear(); bolts.Clear(); enemyByCollider.Clear();
        }

        private void RefreshHud()
        {
            hud.text = "LIGHT " + run.Health + "/5    WARD " + run.Ward.ToString("0.0") + "/3\n"
                + "WAVE " + run.Wave + "/3    SCORE " + run.Score + "    COMBO " + run.Combo;
            runeLabel.text = run.Phase == RunPhase.Ready ? "PINCH TO BEGIN" : "PINCH TO PLAY AGAIN";
            if (run.Phase == RunPhase.Ready)
                message.text = hands.IsPico ? "Defend the Last Light.\nRight: aim + pinch to cast. Left: hold pinch to ward."
                    : "Defend the Last Light.\nMouse: aim. Left click: cast. Right hold: ward.\nEnter: begin or replay.";
            else if (run.Phase == RunPhase.Intermission)
                message.text = "RIFT SEALED\nWard recharging. Next wave in " + Mathf.CeilToInt(intermissionIn) + "...";
            else if (run.Phase == RunPhase.Victory)
                message.text = "THE GROVE ENDURES\nThe Hollow Regent has fallen.\n" + run.Hits + " hits / " + run.Shots + " casts";
            else if (run.Phase == RunPhase.Defeat)
                message.text = "THE LAST LIGHT FADES\nLower the ward to recharge. Try again.";
            else
            {
                Enemy boss = enemies.Find(e => e.Boss);
                Enemy warning = enemies.Find(e => e.Telegraph != null && e.Telegraph.gameObject.activeSelf);
                message.text = warning != null ? (warning.Boss ? "THE HOLLOW REGENT IS CASTING\nRAISE YOUR WARD" : "RIFT BOLT INCOMING\nRAISE YOUR WARD")
                    : boss != null ? "THE HOLLOW REGENT  " + boss.Health + "/12\n" + (boss.Health <= 6 ? "ENRAGED" : "Break the crown.")
                    : "Protect the Light. Lower your ward between attacks.";
            }
        }

        private void OnDestroy()
        {
            ClearCombat();
        }
    }
}
