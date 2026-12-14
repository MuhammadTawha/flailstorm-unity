using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Builds every prefab: the player rig, 6 enemy types, the boss, bullets,
// pickups, power-ups, hazards, spawn portal, floating text and particle effects.
public static partial class FlailstormBuilder
{
    static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

    static GameObject P(string name) { return prefabs[name]; }
    static T P<T>(string name) where T : Component { return prefabs[name].GetComponent<T>(); }

    static void CreatePrefabs()
    {
        prefabs.Clear();
        CreateEffectPrefabs();
        CreateFloatingTextPrefab();
        CreatePickupPrefabs();
        CreateBulletPrefabs();
        CreateEnemyPrefabs();
        CreateBossPrefab();
        CreatePortalPrefab();
        CreateHazardPrefab();
        CreatePlayerPrefab();
        CreateAudioManagerPrefab();
    }

    // ------------------------------------------------------------------ helpers
    static GameObject Node(string name, Transform parent, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go;
    }

    static GameObject Model(string name, Mesh mesh, Material material, Transform parent, Vector3 position, Vector3 scale, Vector3 euler = default, bool shadows = true)
    {
        GameObject go = Node(name, parent, position);
        go.transform.localScale = scale;
        go.transform.localEulerAngles = euler;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
    }

    static GameObject SavePrefab(GameObject go, string folder)
    {
        string path = folder + "/" + go.name + ".prefab";
        GameObject asset = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        prefabs[asset.name] = asset;
        return asset;
    }

    static Rigidbody Body(GameObject go, float mass, float damping, RigidbodyConstraints constraints, CollisionDetectionMode mode, bool kinematic = false)
    {
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.linearDamping = damping;
        rb.angularDamping = 0.5f;
        rb.useGravity = false;
        rb.isKinematic = kinematic;
        rb.constraints = constraints;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = mode;
        return rb;
    }

    static Light PointLight(Transform parent, Color color, float range, float intensity, Vector3 position)
    {
        GameObject go = Node("Glow Light", parent, position);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
        return l;
    }

    static TMPro.TextMeshPro WorldLabel(Transform parent, string text, Color color, float size, Vector3 position)
    {
        GameObject go = Node("Label", parent, position);
        go.transform.localEulerAngles = new Vector3(60f, 0f, 0f);   // faces the camera
        TMPro.TextMeshPro t = go.AddComponent<TMPro.TextMeshPro>();
        t.font = fontTitle;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TMPro.TextAlignmentOptions.Center;
        t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        t.characterSpacing = 6f;
        t.rectTransform.sizeDelta = new Vector2(8f, 2f);
        return t;
    }

    // ------------------------------------------------------------------ particles
    class FX
    {
        public Material material;
        public int burst;
        public float rate;
        public float lifeMin = 0.3f, lifeMax = 0.6f;
        public float speedMin = 2f, speedMax = 6f;
        public float sizeMin = 0.1f, sizeMax = 0.2f;
        public Color color = Color.white;
        public float radius = 0.2f;
        public ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard;
        public Mesh mesh;
        public float duration = 1f;
        public bool loop;
        public bool playOnAwake = true;
        public bool grow;          // size grows over life (rings) instead of shrinking
        public float drag = 2f;
        public float gravity;
        public float upward;       // extra upward velocity
        public ParticleSystemShapeType shape = ParticleSystemShapeType.Sphere;
        public Vector3 boxSize = Vector3.one;
        public bool destroyWhenDone = true;
        public bool prewarm;
    }

    static ParticleSystem AddParticles(GameObject go, FX o)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = o.duration;
        main.loop = o.loop;
        main.prewarm = o.prewarm;
        main.startLifetime = new ParticleSystem.MinMaxCurve(o.lifeMin, o.lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(o.speedMin, o.speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(o.sizeMin, o.sizeMax);
        main.startColor = o.color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = o.playOnAwake;
        main.maxParticles = 400;
        main.gravityModifier = o.gravity;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.stopAction = o.destroyWhenDone ? ParticleSystemStopAction.Destroy : ParticleSystemStopAction.None;
        if (o.mesh != null)
        {
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rot.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        }

        var emission = ps.emission;
        emission.rateOverTime = o.rate;
        if (o.burst > 0) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)o.burst) });
        else emission.SetBursts(new ParticleSystem.Burst[0]);

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = o.shape;
        shape.radius = o.radius;
        shape.scale = o.shape == ParticleSystemShapeType.Box ? o.boxSize : Vector3.one;
        if (o.shape == ParticleSystemShapeType.Circle) shape.rotation = new Vector3(90f, 0f, 0f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, o.grow ? AnimationCurve.EaseInOut(0f, 0.1f, 1f, 1f) : AnimationCurve.Linear(0f, 1f, 1f, 0f));

        if (o.drag > 0f)
        {
            var lv = ps.limitVelocityOverLifetime;
            lv.enabled = true;
            lv.drag = o.drag;
            lv.multiplyDragByParticleSize = false;
            lv.multiplyDragByParticleVelocity = false;
        }
        if (o.upward != 0f)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(o.upward);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
        }

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = o.material;
        r.renderMode = o.mode;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (o.mode == ParticleSystemRenderMode.Stretch)
        {
            r.velocityScale = 0.06f;
            r.lengthScale = 2f;
        }
        if (o.mode == ParticleSystemRenderMode.Mesh) r.mesh = o.mesh;
        return ps;
    }

    static GameObject FxChild(GameObject parent, string name, FX o)
    {
        GameObject go = Node(name, parent.transform, Vector3.zero);
        o.destroyWhenDone = false;
        AddParticles(go, o);
        return go;
    }

    static FX Sparks(Color c, int n, float speed) => new FX { material = M("FX_Soft"), burst = n, lifeMin = 0.15f, lifeMax = 0.45f, speedMin = speed * 0.5f, speedMax = speed, sizeMin = 0.08f, sizeMax = 0.16f, color = c, mode = ParticleSystemRenderMode.Stretch, drag = 3f };
    static FX Flash(Color c, float size, float life) => new FX { material = M("FX_Soft"), burst = 1, lifeMin = life, lifeMax = life, speedMin = 0f, speedMax = 0f, sizeMin = size, sizeMax = size, color = c, radius = 0.01f, drag = 0f };
    static FX Ring(Color c, float size, float life) => new FX { material = M("FX_Ring"), burst = 1, lifeMin = life, lifeMax = life, speedMin = 0f, speedMax = 0f, sizeMin = size, sizeMax = size, color = c, radius = 0.01f, grow = true, mode = ParticleSystemRenderMode.HorizontalBillboard, drag = 0f };
    static FX Shards(Color c, int n, float speed) => new FX { material = M("FX_Shard"), burst = n, lifeMin = 0.5f, lifeMax = 0.9f, speedMin = speed * 0.4f, speedMax = speed, sizeMin = 0.15f, sizeMax = 0.35f, color = c, mode = ParticleSystemRenderMode.Mesh, mesh = meshTetra, drag = 2.5f, gravity = 0.6f };

    static GameObject MakeFx(string name, FX root, params (string, FX)[] children)
    {
        GameObject go = new GameObject(name);
        root.duration = 1.5f;
        AddParticles(go, root);
        foreach (var c in children) FxChild(go, c.Item1, c.Item2);
        return SavePrefab(go, FxDir);
    }

    static void CreateEffectPrefabs()
    {
        Color w = Color.white;
        MakeFx("FX_EnemyDeath", Sparks(w, 30, 16f), ("Shards", Shards(w, 14, 9f)), ("Flash", Flash(w, 3.5f, 0.15f)), ("Ring", Ring(w, 5f, 0.35f)));
        MakeFx("FX_HitSpark", Sparks(new Color(1f, 0.95f, 0.7f), 14, 14f), ("Flash", Flash(new Color(1f, 0.9f, 0.7f), 1.6f, 0.08f)));
        MakeFx("FX_Explosion", Flash(Palette.Orange, 8f, 0.2f),
            ("Fire", new FX { material = M("FX_Soft"), burst = 22, lifeMin = 0.4f, lifeMax = 0.8f, speedMin = 2f, speedMax = 7f, sizeMin = 1f, sizeMax = 2.2f, color = new Color(1f, 0.45f, 0.1f), drag = 3f }),
            ("Sparks", Sparks(Palette.Yellow, 40, 20f)),
            ("Ring", Ring(Palette.Orange, 7.5f, 0.4f)));
        MakeFx("FX_PlayerHurt", Sparks(Palette.Red, 22, 12f), ("Flash", Flash(Palette.Red, 2.5f, 0.12f)));
        MakeFx("FX_PlayerDeath", Flash(Palette.Cyan, 9f, 0.25f), ("Shards", Shards(Palette.Cyan, 30, 12f)), ("Sparks", Sparks(Palette.Cyan, 60, 22f)), ("Ring", Ring(Palette.Cyan, 12f, 0.5f)));
        MakeFx("FX_Shockwave", Ring(Palette.Cyan, 14f, 0.45f), ("Sparks", Sparks(Palette.Cyan, 30, 18f)));
        MakeFx("FX_PickupBurst", Ring(w, 2.5f, 0.3f), ("Sparkle", Sparks(w, 12, 7f)));
        MakeFx("FX_BossDeath", Flash(Palette.Purple, 18f, 0.4f),
            ("Shards", Shards(Palette.Purple, 60, 18f)),
            ("Sparks", Sparks(Palette.Red, 120, 30f)),
            ("Fire", new FX { material = M("FX_Soft"), burst = 40, lifeMin = 0.6f, lifeMax = 1.4f, speedMin = 3f, speedMax = 10f, sizeMin = 1.5f, sizeMax = 3.5f, color = Palette.Magenta, drag = 2f }),
            ("Ring", Ring(Palette.Red, 26f, 0.8f)));
        MakeFx("FX_PlateBreak", Shards(Palette.Purple, 20, 12f), ("Sparks", Sparks(Palette.Purple, 30, 18f)), ("Flash", Flash(Palette.Purple, 4f, 0.12f)));
        MakeFx("FX_BulletPop", Sparks(Palette.Orange, 8, 8f), ("Flash", Flash(Palette.Orange, 1.2f, 0.08f)));
    }

    // ------------------------------------------------------------------ floating text
    static void CreateFloatingTextPrefab()
    {
        GameObject go = new GameObject("FloatingText");
        TMPro.TextMeshPro t = go.AddComponent<TMPro.TextMeshPro>();
        t.font = fontTitle;
        t.fontSize = 5f;
        t.alignment = TMPro.TextAlignmentOptions.Center;
        t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(10, 10, 30, 255);
        t.rectTransform.sizeDelta = new Vector2(10f, 2f);
        t.text = "100";
        FloatingText ft = go.AddComponent<FloatingText>();
        ft.label = t;
        SavePrefab(go, PrefabsDir);
    }

    // ------------------------------------------------------------------ pickups
    static void CreatePickupPrefabs()
    {
        // Shard (dropped by enemies)
        GameObject shard = PickupRoot("Pickup_Shard", PickupType.Shard, new Color(0.3f, 1f, 0.9f), 0.45f, out Transform sModel);
        Model("Crystal", meshOcta, M("Shard"), sModel, Vector3.zero, new Vector3(0.38f, 0.6f, 0.38f), default, false);
        shard.GetComponent<Pickup>().lifeTime = 12f;
        SavePrefab(shard, PrefabsDir);

        // Heart
        GameObject heart = PickupRoot("Pickup_Heart", PickupType.Heart, Palette.Pink, 0.7f, out Transform hModel);
        Model("Lobe L", meshSphere, M("Heart"), hModel, new Vector3(-0.18f, 0.12f, 0f), Vector3.one * 0.45f);
        Model("Lobe R", meshSphere, M("Heart"), hModel, new Vector3(0.18f, 0.12f, 0f), Vector3.one * 0.45f);
        Model("Point", meshCube, M("Heart"), hModel, new Vector3(0f, -0.08f, 0f), Vector3.one * 0.42f, new Vector3(0f, 0f, 45f));
        Beacon(heart.transform, Palette.Pink, "+HP");
        heart.GetComponent<Pickup>().lifeTime = 15f;
        SavePrefab(heart, PrefabsDir);

        // Mega Ball
        GameObject mega = PickupRoot("PowerUp_MegaBall", PickupType.MegaBall, Palette.Magenta, 0.8f, out Transform mModel);
        Model("Ball", meshIco, M("PowerMega"), mModel, Vector3.zero, Vector3.one * 0.7f);
        for (int i = 0; i < 6; i++)
        {
            Vector3 dir = Quaternion.Euler(i < 3 ? 0f : 90f, 120f * i, 0f) * Vector3.up;
            GameObject s = Model("Spike", meshTetra, M("PowerMega"), mModel, dir * 0.3f, Vector3.one * 0.45f);
            s.transform.up = dir;
        }
        Beacon(mega.transform, Palette.Magenta, "MEGA BALL");
        mega.GetComponent<Pickup>().lifeTime = 15f;
        SavePrefab(mega, PrefabsDir);

        // Shield
        GameObject shield = PickupRoot("PowerUp_Shield", PickupType.Shield, Palette.Cyan, 0.8f, out Transform shModel);
        Model("Core", meshIco, M("PowerShield"), shModel, Vector3.zero, Vector3.one * 0.45f);
        Model("Bubble", meshSphere, M("Shield"), shModel, Vector3.zero, Vector3.one * 0.95f, default, false);
        Model("Ring", meshTorus, M("PowerShield"), shModel, Vector3.zero, Vector3.one * 1.1f, new Vector3(70f, 0f, 0f));
        Beacon(shield.transform, Palette.Cyan, "SHIELD");
        shield.GetComponent<Pickup>().lifeTime = 15f;
        SavePrefab(shield, PrefabsDir);

        // Magnet (a "U" shape)
        GameObject magnet = PickupRoot("PowerUp_Magnet", PickupType.Magnet, Palette.Yellow, 0.8f, out Transform mgModel);
        Model("Left", meshCube, M("PowerMagnet"), mgModel, new Vector3(-0.25f, 0.05f, 0f), new Vector3(0.16f, 0.55f, 0.16f));
        Model("Right", meshCube, M("PowerMagnet"), mgModel, new Vector3(0.25f, 0.05f, 0f), new Vector3(0.16f, 0.55f, 0.16f));
        Model("Bottom", meshCube, M("PowerMagnet"), mgModel, new Vector3(0f, -0.25f, 0f), new Vector3(0.66f, 0.16f, 0.16f));
        Model("TipL", meshCube, M("EnemyEye"), mgModel, new Vector3(-0.25f, 0.36f, 0f), new Vector3(0.17f, 0.1f, 0.17f));
        Model("TipR", meshCube, M("EnemyEye"), mgModel, new Vector3(0.25f, 0.36f, 0f), new Vector3(0.17f, 0.1f, 0.17f));
        Beacon(magnet.transform, Palette.Yellow, "MAGNET");
        magnet.GetComponent<Pickup>().lifeTime = 15f;
        SavePrefab(magnet, PrefabsDir);
    }

    // Root -> Visual (blinks before vanishing) -> Model (Animator: float + spin)
    static GameObject PickupRoot(string name, PickupType type, Color color, float radius, out Transform model)
    {
        GameObject root = new GameObject(name);
        root.transform.position = new Vector3(0f, 0.6f, 0f);
        SphereCollider c = root.AddComponent<SphereCollider>();
        c.isTrigger = true;
        c.radius = radius;
        Body(root, 0.1f, 0f, RigidbodyConstraints.FreezeAll, CollisionDetectionMode.Discrete, true);

        Pickup p = root.AddComponent<Pickup>();
        p.type = type;
        p.color = color;
        p.collectEffect = P("FX_PickupBurst");

        GameObject visual = Node("Visual", root.transform, Vector3.zero);
        p.visual = visual;
        GameObject m = Node("Model", visual.transform, Vector3.zero);
        AddAnimator(m, pickupAnimator);
        model = m.transform;

        SetLayer(root, PickupLayer);
        return root;
    }

    // A soft light beam, ground ring and name label make power-ups easy to spot
    static void Beacon(Transform root, Color color, string label)
    {
        Transform visual = root.Find("Visual");
        Model("Beam", meshCylinder, M("Beacon"), visual, new Vector3(0f, 1.4f, 0f), new Vector3(0.8f, 2f, 0.8f), default, false);
        Model("GroundRing", meshTorusThin, M("Portal"), visual, new Vector3(0f, -0.55f, 0f), Vector3.one * 1.6f, default, false)
            .GetComponent<MeshRenderer>().sharedMaterial = M("WallStrip");
        WorldLabel(visual, label, color, 2.6f, new Vector3(0f, 1.1f, 0.2f));
        PointLight(visual, color, 4f, 3f, Vector3.zero);
    }

    // ------------------------------------------------------------------ bullets
    static void CreateBulletPrefabs()
    {
        MakeBullet("EnemyBullet", M("Bullet"), Palette.Orange, 9f, 12);
        MakeBullet("BossBullet", M("BossBullet"), Palette.Red, 8f, 15);
    }

    static void MakeBullet(string name, Material material, Color color, float speed, int damage)
    {
        GameObject go = new GameObject(name);
        Model("Orb", meshIco, material, go.transform, Vector3.zero, Vector3.one * 0.5f, default, false);
        SphereCollider c = go.AddComponent<SphereCollider>();
        c.isTrigger = true;
        c.radius = 0.3f;
        Body(go, 0.1f, 0f, RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation, CollisionDetectionMode.ContinuousSpeculative);

        TrailRenderer trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = M("FX_Soft");
        trail.time = 0.18f;
        trail.widthMultiplier = 0.35f;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.startColor = color;
        trail.endColor = new Color(color.r, color.g, color.b, 0f);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        EnemyBullet b = go.AddComponent<EnemyBullet>();
        b.speed = speed;
        b.damage = damage;
        b.popEffect = P("FX_BulletPop");
        SetLayer(go, BulletLayer);
        SavePrefab(go, PrefabsDir);
    }

    // ------------------------------------------------------------------ enemies
    static GameObject EnemyRoot(string name, EnemyType type, Color glow, float mass, float radius, out Transform body)
    {
        GameObject root = new GameObject(name);
        root.transform.position = new Vector3(0f, 0.6f, 0f);
        Body(root, mass, 2f, RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation, CollisionDetectionMode.Continuous);
        SphereCollider c = root.AddComponent<SphereCollider>();
        c.radius = radius;
        c.sharedMaterial = slipperyPhysics;

        Enemy e = root.AddComponent<Enemy>();
        e.type = type;
        e.glowColor = glow;
        e.deathEffect = P("FX_EnemyDeath");
        e.shardPrefab = P<Pickup>("Pickup_Shard");

        GameObject b = Node("Body", root.transform, Vector3.zero);
        e.body = b.transform;
        e.animator = AddAnimator(b, enemyAnimator);
        body = b.transform;
        return root;
    }

    static void FinishEnemy(GameObject root, params Renderer[] glowParts)
    {
        root.GetComponent<Enemy>().bodyRenderers = glowParts;
        SetLayer(root, EnemyLayer);
        SavePrefab(root, PrefabsDir);
    }

    static Spinner Spin(GameObject go, Vector3 speed)
    {
        Spinner s = go.AddComponent<Spinner>();
        s.degreesPerSecond = speed;
        return s;
    }

    static void CreateEnemyPrefabs()
    {
        Transform body;

        // Chaser - spinning red diamond
        GameObject chaser = EnemyRoot("Enemy_Chaser", EnemyType.Chaser, Palette.Red, 1f, 0.5f, out body);
        GameObject cm = Model("Diamond", meshOcta, M("Enemy_Chaser"), body, Vector3.zero, new Vector3(0.95f, 1.2f, 0.95f));
        Spin(cm, new Vector3(0f, 220f, 0f));
        SetStats(chaser, 20, 4.2f, 12, 100, 2, 0f);
        FinishEnemy(chaser, cm.GetComponent<Renderer>());

        // Mini - small pink diamond from a Splitter
        GameObject mini = EnemyRoot("Enemy_Mini", EnemyType.Mini, Palette.Pink, 0.6f, 0.32f, out body);
        GameObject mm = Model("Diamond", meshOcta, M("Enemy_Mini"), body, Vector3.zero, new Vector3(0.6f, 0.75f, 0.6f));
        Spin(mm, new Vector3(0f, 300f, 0f));
        SetStats(mini, 8, 5.6f, 8, 50, 1, 0f);
        FinishEnemy(mini, mm.GetComponent<Renderer>());

        // Shooter - orange hexagon turret with a glowing eye
        GameObject shooter = EnemyRoot("Enemy_Shooter", EnemyType.Shooter, Palette.Orange, 1.4f, 0.6f, out body);
        GameObject sh = Model("Hull", meshHex, M("Enemy_Shooter"), body, Vector3.zero, new Vector3(1.15f, 0.55f, 1.15f));
        GameObject top = Model("Dome", meshIco, M("Enemy_Shooter"), body, new Vector3(0f, 0.3f, 0f), Vector3.one * 0.55f);
        Model("Eye", meshCube, M("EnemyEye"), body, new Vector3(0f, 0.15f, 0.55f), new Vector3(0.35f, 0.14f, 0.12f));
        SetStats(shooter, 30, 3.5f, 10, 150, 3, 0.5f);
        Enemy se = shooter.GetComponent<Enemy>();
        se.bulletPrefab = P<EnemyBullet>("EnemyBullet");
        FinishEnemy(shooter, sh.GetComponent<Renderer>(), top.GetComponent<Renderer>());

        // Splitter - green crystal cluster
        GameObject splitter = EnemyRoot("Enemy_Splitter", EnemyType.Splitter, Palette.Green, 1.4f, 0.62f, out body);
        GameObject sp = Model("Crystal", meshIco, M("Enemy_Splitter"), body, Vector3.zero, Vector3.one * 1.15f);
        GameObject spA = Model("ShardA", meshOcta, M("Enemy_Splitter"), body, new Vector3(-0.45f, 0.3f, 0f), Vector3.one * 0.45f);
        GameObject spB = Model("ShardB", meshOcta, M("Enemy_Splitter"), body, new Vector3(0.45f, 0.3f, 0f), Vector3.one * 0.45f);
        Spin(sp, new Vector3(0f, 90f, 40f));
        SetStats(splitter, 40, 3.6f, 12, 150, 2, 0.2f);
        FinishEnemy(splitter, sp.GetComponent<Renderer>(), spA.GetComponent<Renderer>(), spB.GetComponent<Renderer>());

        // Bomber - yellow spiky mine
        GameObject bomber = EnemyRoot("Enemy_Bomber", EnemyType.Bomber, Palette.Yellow, 1f, 0.5f, out body);
        GameObject bm = Model("Mine", meshIco, M("Enemy_Bomber"), body, Vector3.zero, Vector3.one * 0.85f);
        List<Renderer> bomberParts = new List<Renderer> { bm.GetComponent<Renderer>() };
        Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        foreach (Vector3 d in dirs)
        {
            GameObject s = Model("Spike", meshTetra, M("Enemy_Bomber"), bm.transform, d * 0.45f, Vector3.one * 0.5f);
            s.transform.up = d;
            bomberParts.Add(s.GetComponent<Renderer>());
        }
        Spin(bm, new Vector3(60f, 120f, 0f));
        SetStats(bomber, 15, 5.8f, 0, 120, 2, 0f);
        Enemy be = bomber.GetComponent<Enemy>();
        be.explosionEffect = P("FX_Explosion");
        FinishEnemy(bomber, bomberParts.ToArray());

        // Brute - big armoured purple block
        GameObject brute = EnemyRoot("Enemy_Brute", EnemyType.Brute, Palette.Purple, 8f, 0.95f, out body);
        Object.DestroyImmediate(brute.GetComponent<SphereCollider>());
        BoxCollider bc = brute.AddComponent<BoxCollider>();
        bc.size = new Vector3(1.7f, 1.2f, 1.7f);
        bc.sharedMaterial = slipperyPhysics;
        GameObject core = Model("Core", meshCube, M("Enemy_Brute"), body, Vector3.zero, new Vector3(1.3f, 1.1f, 1.3f));
        Model("ArmourFront", meshCube, M("BruteArmour"), body, new Vector3(0f, 0f, 0.72f), new Vector3(1.6f, 0.9f, 0.2f));
        Model("ArmourLeft", meshCube, M("BruteArmour"), body, new Vector3(-0.72f, 0f, 0f), new Vector3(0.2f, 0.9f, 1.4f));
        Model("ArmourRight", meshCube, M("BruteArmour"), body, new Vector3(0.72f, 0f, 0f), new Vector3(0.2f, 0.9f, 1.4f));
        GameObject eyeL = Model("EyeL", meshCube, M("EnemyEye"), body, new Vector3(-0.3f, 0.25f, 0.83f), new Vector3(0.25f, 0.1f, 0.05f));
        GameObject eyeR = Model("EyeR", meshCube, M("EnemyEye"), body, new Vector3(0.3f, 0.25f, 0.83f), new Vector3(0.25f, 0.1f, 0.05f));
        SetStats(brute, 90, 2.6f, 25, 300, 5, 0f);
        Enemy bre = brute.GetComponent<Enemy>();
        bre.armourBreakSpeed = 11f;
        bre.knockbackTaken = 0.3f;
        bre.acceleration = 12f;
        bre.separationRadius = 2.4f;
        FinishEnemy(brute, core.GetComponent<Renderer>());
    }

    static void SetStats(GameObject root, int health, float speed, int contact, int score, int shards, float dodge)
    {
        Enemy e = root.GetComponent<Enemy>();
        e.maxHealth = health;
        e.moveSpeed = speed;
        e.contactDamage = contact;
        e.scoreValue = score;
        e.shardDrops = shards;
        e.dodgeSkill = dodge;
    }

    // ------------------------------------------------------------------ boss
    static void CreateBossPrefab()
    {
        GameObject root = new GameObject("Boss_CoreWarden");
        root.transform.position = new Vector3(0f, 0.6f, 0f);
        Body(root, 50f, 0f, RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY, CollisionDetectionMode.ContinuousSpeculative, true);
        BossController boss = root.AddComponent<BossController>();

        GameObject body = Node("Body", root.transform, Vector3.zero);
        boss.animator = AddAnimator(body, bossAnimator);

        // Core (hit target)
        GameObject core = Model("Core", meshIco, M("Boss_Core"), body.transform, new Vector3(0f, 0.6f, 0f), Vector3.one * 2.4f);
        Spin(core, new Vector3(20f, 45f, 0f));
        GameObject coreHit = Node("CoreCollider", root.transform, Vector3.zero);
        SphereCollider cc = coreHit.AddComponent<SphereCollider>();
        cc.radius = 1.25f;
        BossPart corePart = coreHit.AddComponent<BossPart>();
        corePart.isCore = true;
        boss.coreRenderer = core.GetComponent<Renderer>();

        // Decorative halo rings
        GameObject halo = Model("Halo", meshTorus, M("Boss_Ring"), body.transform, new Vector3(0f, 0.6f, 0f), Vector3.one * 4.4f, new Vector3(15f, 0f, 0f));
        Spin(halo, new Vector3(0f, -40f, 0f));
        GameObject halo2 = Model("Halo2", meshTorusThin, M("Boss_Ring"), body.transform, new Vector3(0f, 0.6f, 0f), Vector3.one * 7f);
        Spin(halo2, new Vector3(0f, 25f, 0f));
        PointLight(body.transform, Palette.Purple, 9f, 6f, new Vector3(0f, 1.5f, 0f));

        // Four shield plates on a spinning ring
        GameObject ring = Node("PlateRing", root.transform, Vector3.zero);
        boss.plateRing = ring.transform;
        BossPart[] plates = new BossPart[4];
        for (int i = 0; i < 4; i++)
        {
            float angle = 90f * i;
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            GameObject plate = Model("Plate" + (i + 1), meshCube, M("Boss_Plate"), ring.transform, dir * 2.6f + Vector3.up * 0.2f, new Vector3(1.9f, 1.2f, 0.45f), new Vector3(0f, angle, 0f));
            BoxCollider pc = plate.AddComponent<BoxCollider>();
            BossPart part = plate.AddComponent<BossPart>();
            part.health = 60;
            part.partRenderer = plate.GetComponent<Renderer>();
            part.glowColor = Palette.Purple;
            part.breakEffect = P("FX_PlateBreak");
            plates[i] = part;
        }
        boss.shieldPlates = plates;
        boss.bulletPrefab = P<EnemyBullet>("BossBullet");
        boss.deathEffect = P("FX_BossDeath");
        SetLayer(root, EnemyLayer);
        SavePrefab(root, PrefabsDir);
    }

    // ------------------------------------------------------------------ spawn portal
    static void CreatePortalPrefab()
    {
        GameObject root = new GameObject("SpawnPortal");
        GameObject ring = Model("Ring", meshTorus, M("Portal"), root.transform, new Vector3(0f, 0.05f, 0f), Vector3.one * 0.1f, default, false);
        GameObject sparks = Node("Particles", root.transform, Vector3.zero);
        ParticleSystem ps = AddParticles(sparks, new FX
        {
            material = M("FX_Soft"), rate = 40f, loop = true, lifeMin = 0.3f, lifeMax = 0.6f, speedMin = 0f, speedMax = 0.5f,
            sizeMin = 0.08f, sizeMax = 0.18f, radius = 0.8f, shape = ParticleSystemShapeType.Circle, upward = 3f, destroyWhenDone = false, drag = 0f
        });
        SpawnPortal portal = root.AddComponent<SpawnPortal>();
        portal.ring = ring.transform;
        portal.ringRenderer = ring.GetComponent<Renderer>();
        portal.particles = ps;
        SavePrefab(root, PrefabsDir);
    }

    // ------------------------------------------------------------------ hazard
    static void CreateHazardPrefab()
    {
        GameObject root = new GameObject("ElectricZone");
        GameObject plate = Model("Plate", meshCube, M("Hazard"), root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(4f, 0.04f, 4f), default, false);
        for (int i = 0; i < 4; i++)
        {
            bool alongX = i < 2;
            float sign = i % 2 == 0 ? 1f : -1f;
            Vector3 pos = alongX ? new Vector3(0f, 0.05f, 2f * sign) : new Vector3(2f * sign, 0.05f, 0f);
            Vector3 scale = alongX ? new Vector3(4.1f, 0.06f, 0.1f) : new Vector3(0.1f, 0.06f, 4.1f);
            Model("Border", meshCube, M("HazardBorder"), root.transform, pos, scale, default, false);
        }
        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.75f, 0f);
        trigger.size = new Vector3(3.8f, 1.5f, 3.8f);

        GameObject sparks = Node("Sparks", root.transform, new Vector3(0f, 0.1f, 0f));
        ParticleSystem ps = AddParticles(sparks, new FX
        {
            material = M("FX_Soft"), rate = 60f, loop = true, playOnAwake = false, lifeMin = 0.1f, lifeMax = 0.25f, speedMin = 1f, speedMax = 5f,
            sizeMin = 0.05f, sizeMax = 0.12f, color = new Color(0.6f, 0.95f, 1f), shape = ParticleSystemShapeType.Box, boxSize = new Vector3(3.8f, 0.1f, 3.8f),
            mode = ParticleSystemRenderMode.Stretch, destroyWhenDone = false, drag = 0f, upward = 2f
        });

        ElectricZone zone = root.AddComponent<ElectricZone>();
        zone.zoneRenderer = plate.GetComponent<Renderer>();
        zone.sparks = ps;
        SavePrefab(root, PrefabsDir);
    }

    // ------------------------------------------------------------------ player
    static void CreatePlayerPrefab()
    {
        GameObject rig = new GameObject("Player");

        // --- the hover-core
        GameObject player = Node("PlayerCore", rig.transform, new Vector3(0f, 0.6f, 0f));
        Rigidbody prb = Body(player, 3f, 0f, RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation, CollisionDetectionMode.Continuous);
        SphereCollider pc = player.AddComponent<SphereCollider>();
        pc.radius = 0.55f;
        pc.sharedMaterial = slipperyPhysics;
        PlayerController controller = player.AddComponent<PlayerController>();
        controller.controls = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/Input/FlailstormControls.inputactions");

        GameObject body = Node("Body", player.transform, Vector3.zero);
        controller.body = body.transform;
        controller.animator = AddAnimator(body, playerAnimator);
        GameObject core = Model("Core", meshIco, M("PlayerCore"), body.transform, Vector3.zero, Vector3.one * 0.95f);
        Spin(core, new Vector3(30f, 90f, 0f));
        GameObject ring1 = Model("Ring", meshTorus, M("PlayerRing"), body.transform, Vector3.zero, Vector3.one * 1.55f, new Vector3(20f, 0f, 0f));
        Spin(ring1, new Vector3(0f, 160f, 0f));
        GameObject ring2 = Model("Ring2", meshTorusThin, M("PlayerRing"), body.transform, Vector3.zero, Vector3.one * 1.25f, new Vector3(75f, 0f, 0f));
        Spin(ring2, new Vector3(0f, 0f, 120f));
        controller.bodyRenderers = new Renderer[] { core.GetComponent<Renderer>(), ring1.GetComponent<Renderer>(), ring2.GetComponent<Renderer>() };
        PointLight(player.transform, Palette.Cyan, 6f, 4f, new Vector3(0f, 0.6f, 0f));

        GameObject bubble = Model("ShieldBubble", meshSphere, M("Shield"), player.transform, Vector3.zero, Vector3.one * 2.3f, default, false);
        bubble.SetActive(false);
        controller.shieldBubble = bubble;

        GameObject dash = Node("DashParticles", player.transform, Vector3.zero);
        controller.dashParticles = AddParticles(dash, new FX
        {
            material = M("FX_Soft"), burst = 20, playOnAwake = false, lifeMin = 0.2f, lifeMax = 0.45f, speedMin = 1f, speedMax = 4f,
            sizeMin = 0.2f, sizeMax = 0.4f, color = Palette.Cyan, radius = 0.4f, destroyWhenDone = false, duration = 0.5f
        });
        controller.hurtEffect = P("FX_PlayerHurt");
        controller.deathEffect = P("FX_PlayerDeath");
        controller.shockwaveEffect = P("FX_Shockwave");

        // --- the wrecking ball
        GameObject ball = Node("FlailBall", rig.transform, new Vector3(0f, 0.6f, -2.6f));
        Rigidbody brb = Body(ball, 1.2f, 0.35f, RigidbodyConstraints.FreezePositionY, CollisionDetectionMode.ContinuousDynamic);
        SphereCollider bcol = ball.AddComponent<SphereCollider>();
        bcol.radius = 0.55f;
        bcol.sharedMaterial = ballPhysics;

        // The chain: a joint that limits how far the ball can get from the player
        ConfigurableJoint joint = ball.AddComponent<ConfigurableJoint>();
        joint.connectedBody = prb;
        joint.autoConfigureConnectedAnchor = false;
        joint.anchor = Vector3.zero;
        joint.connectedAnchor = Vector3.zero;
        joint.xMotion = ConfigurableJointMotion.Limited;
        joint.yMotion = ConfigurableJointMotion.Limited;
        joint.zMotion = ConfigurableJointMotion.Limited;
        joint.angularXMotion = ConfigurableJointMotion.Free;
        joint.angularYMotion = ConfigurableJointMotion.Free;
        joint.angularZMotion = ConfigurableJointMotion.Free;
        SoftJointLimit limit = new SoftJointLimit { limit = 3.2f, bounciness = 0f, contactDistance = 0.05f };
        joint.linearLimit = limit;
        joint.enableCollision = false;

        GameObject ballVisual = Model("Ball", meshIco, M("Ball"), ball.transform, Vector3.zero, Vector3.one * 1.1f);
        Vector3[] spikeDirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        foreach (Vector3 d in spikeDirs)
        {
            GameObject s = Model("Spike", meshTetra, M("BallSpike"), ballVisual.transform, d * 0.45f, Vector3.one * 0.4f);
            s.transform.up = d;
        }
        PointLight(ball.transform, Palette.Magenta, 5f, 3f, new Vector3(0f, 0.5f, 0f));

        TrailRenderer trail = ball.AddComponent<TrailRenderer>();
        trail.sharedMaterial = M("Trail");
        trail.time = 0.22f;
        trail.widthMultiplier = 1f;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.startColor = Color.white;
        trail.endColor = new Color(1f, 1f, 1f, 0f);
        trail.emitting = false;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        FlailBall flail = ball.AddComponent<FlailBall>();
        flail.player = controller;
        flail.playerBody = prb;
        flail.ballRenderer = ballVisual.GetComponent<Renderer>();
        flail.trail = trail;
        flail.hitSparkEffect = P("FX_HitSpark");

        // --- chain line drawn between them
        GameObject chain = Node("Chain", rig.transform, Vector3.zero);
        LineRenderer line = chain.AddComponent<LineRenderer>();
        line.sharedMaterial = M("Chain");
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.widthMultiplier = 0.22f;
        line.textureMode = LineTextureMode.Tile;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.SetPosition(0, player.transform.position);
        line.SetPosition(1, ball.transform.position);
        flail.chain = line;

        SetLayer(player, PlayerLayer);
        SetLayer(ball, BallLayer);
        SavePrefab(rig, PrefabsDir);
    }

    // ------------------------------------------------------------------ audio
    static void CreateAudioManagerPrefab()
    {
        GameObject go = new GameObject("AudioManager");
        AudioManager am = go.AddComponent<AudioManager>();
        string[] names = System.Enum.GetNames(typeof(Sfx));
        am.sfxClips = new AudioClip[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            am.sfxClips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/SFX/" + names[i] + ".wav");
            if (am.sfxClips[i] == null) Debug.LogWarning("[Builder] Missing sound " + names[i]);
        }
        am.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/Music/Music_Menu.wav");
        am.gameMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/Music/Music_Game.wav");
        am.bossMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/Music/Music_Boss.wav");
        SavePrefab(go, PrefabsDir);
    }
}
