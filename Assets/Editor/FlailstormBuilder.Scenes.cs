using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Builds the three scenes: MainMenu, Gameplay and GameOver.
public static partial class FlailstormBuilder
{
    static readonly Vector2 ArenaHalf = new Vector2(16f, 10f);   // inside size of the arena walls

    // ------------------------------------------------------------------ shared environment
    static Camera MakeCamera(Vector3 position, Vector3 euler, float fov)
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = position;
        go.transform.eulerAngles = euler;
        Camera cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.012f, 0.012f, 0.035f);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 250f;
        cam.allowHDR = true;
        go.AddComponent<AudioListener>();
        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        return cam;
    }

    static Volume MakeVolume()
    {
        GameObject go = new GameObject("Post Processing");
        Volume v = go.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 10f;
        v.sharedProfile = postProfile;
        return v;
    }

    static void MakeLighting()
    {
        GameObject sun = new GameObject("Key Light");
        sun.transform.eulerAngles = new Vector3(55f, -30f, 0f);
        Light l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(0.65f, 0.7f, 1f);
        l.intensity = 0.55f;
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 0.65f;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.09f, 0.09f, 0.17f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.015f, 0.012f, 0.04f);
        RenderSettings.fogDensity = 0.018f;
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0.1f;   // no bright sky to reflect
    }

    static void MakeOuterFloor()
    {
        Model("Outer Floor", meshCube, M("FloorOuter"), null, new Vector3(0f, -0.35f, 0f), new Vector3(160f, 0.2f, 160f), default, false);
    }

    // Floating low-poly shapes far outside the arena (background atmosphere)
    static void MakeDecor(int count, float minRadius, float maxRadius, float minY, float maxY, int seed)
    {
        Random.InitState(seed);
        GameObject parent = new GameObject("Background Decor");
        Mesh[] meshes = { meshOcta, meshIco, meshHex, meshTetra, meshCube };
        string[] decorMats = { "Decor", "DecorCyan", "DecorMagenta" };
        for (int i = 0; i < count; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = Random.Range(minRadius, maxRadius);
            Vector3 p = new Vector3(Mathf.Cos(a) * r * 1.3f, Random.Range(minY, maxY), Mathf.Sin(a) * r);
            float s = Random.Range(1f, 3.5f);
            GameObject g = Model("Shape" + i, meshes[i % meshes.Length], M(decorMats[i % decorMats.Length]), parent.transform, p, Vector3.one * s,
                new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), 0f), false);
            Spinner sp = g.AddComponent<Spinner>();
            sp.degreesPerSecond = new Vector3(Random.Range(-20f, 20f), Random.Range(-30f, 30f), Random.Range(-10f, 10f));
            sp.bobHeight = Random.Range(0.3f, 1f);
            sp.bobSpeed = Random.Range(0.3f, 0.8f);
        }
    }

    static void MakeAmbientParticles(Vector3 size, Vector3 position)
    {
        GameObject go = new GameObject("Ambient Motes");
        go.transform.position = position;
        AddParticles(go, new FX
        {
            material = M("FX_Soft"), rate = 14f, loop = true, prewarm = true, lifeMin = 6f, lifeMax = 10f, speedMin = 0f, speedMax = 0.2f,
            sizeMin = 0.05f, sizeMax = 0.14f, color = new Color(0.5f, 0.8f, 1f, 0.6f), shape = ParticleSystemShapeType.Box, boxSize = size,
            upward = 0.35f, drag = 0f, destroyWhenDone = false, duration = 5f
        });
    }

    static GameObject Instance(string prefabName)
    {
        return (GameObject)PrefabUtility.InstantiatePrefab(P(prefabName));
    }

    static UnityEngine.SceneManagement.Scene NewScene()
    {
        return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    static AudioManager AddAudio(AudioClip music)
    {
        AudioManager am = Instance("AudioManager").GetComponent<AudioManager>();
        am.sceneMusic = music;
        return am;
    }

    // ================================================================== MAIN MENU
    static void BuildMainMenuScene()
    {
        var scene = NewScene();
        MakeLighting();
        MakeVolume();
        MakeCamera(new Vector3(0f, 4.2f, -12f), new Vector3(12f, 0f, 0f), 50f);
        MakeOuterFloor();
        MakeDecor(26, 22f, 45f, 2f, 14f, 3);
        MakeAmbientParticles(new Vector3(40f, 6f, 30f), new Vector3(0f, 1f, 8f));
        AudioManager am = AddAudio(null);
        am.sceneMusic = am.menuMusic;

        // Showcase on the right: a core swinging its wrecking ball
        GameObject showcase = new GameObject("Showcase");
        showcase.transform.position = new Vector3(5.2f, 1.6f, 3f);
        GameObject core = Model("Core", meshIco, M("PlayerCore"), showcase.transform, Vector3.zero, Vector3.one * 1.2f);
        Spin(core, new Vector3(30f, 80f, 0f));
        GameObject ring = Model("Ring", meshTorus, M("PlayerRing"), showcase.transform, Vector3.zero, Vector3.one * 2f, new Vector3(25f, 0f, 0f));
        Spin(ring, new Vector3(0f, 140f, 0f));
        PointLight(showcase.transform, Palette.Cyan, 8f, 5f, new Vector3(0f, 1f, -1f));

        GameObject pivot = Node("Orbit", showcase.transform, Vector3.zero);
        pivot.transform.localEulerAngles = new Vector3(-18f, 0f, 0f);
        Spin(pivot, new Vector3(0f, 170f, 0f));
        GameObject ball = Model("Ball", meshIco, M("Ball"), pivot.transform, new Vector3(3.4f, 0f, 0f), Vector3.one * 1.4f);
        Spin(ball, new Vector3(200f, 0f, 90f));
        foreach (Vector3 d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
        {
            GameObject s = Model("Spike", meshTetra, M("BallSpike"), ball.transform, d * 0.45f, Vector3.one * 0.4f);
            s.transform.up = d;
        }
        PointLight(ball.transform, Palette.Magenta, 6f, 4f, Vector3.zero);
        LineRenderer chain = Node("Chain", pivot.transform, Vector3.zero).AddComponent<LineRenderer>();
        chain.useWorldSpace = false;
        chain.positionCount = 2;
        chain.SetPosition(0, Vector3.zero);
        chain.SetPosition(1, new Vector3(3.4f, 0f, 0f));
        chain.widthMultiplier = 0.25f;
        chain.sharedMaterial = M("Chain");
        chain.textureMode = LineTextureMode.Tile;
        TrailRenderer trail = ball.AddComponent<TrailRenderer>();
        trail.sharedMaterial = M("Trail");
        trail.time = 0.25f;
        trail.widthMultiplier = 1.3f;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.endColor = new Color(1f, 1f, 1f, 0f);

        // A few enemies floating nearby
        FloatingEnemy(meshOcta, "Enemy_Chaser", new Vector3(9.5f, 3.2f, 6f), 0.9f);
        FloatingEnemy(meshIco, "Enemy_Bomber", new Vector3(1.8f, 3.6f, 8f), 0.8f);
        FloatingEnemy(meshIco, "Enemy_Splitter", new Vector3(10f, 0.6f, 1.5f), 1f);
        FloatingEnemy(meshHex, "Enemy_Shooter", new Vector3(6f, 4.4f, 11f), 1f);

        // ---- UI
        Canvas canvas = MakeCanvas("Menu Canvas", 0);
        MakeEventSystem();
        GameObject controllerGo = new GameObject("MenuController");
        MainMenu menu = controllerGo.AddComponent<MainMenu>();
        menu.levels = levelAssets;

        // Left-side gradient so the text is readable over the 3D scene
        Img(canvas.transform, "LeftShade", spFadeRight, new Color(0.01f, 0.01f, 0.04f, 0.8f), MiddleLeft, MiddleLeft, Vector2.zero, new Vector2(1300f, 1200f));

        // Main panel
        RectTransform main = Stretch(UIObject("MainPanel", canvas.transform));
        Group(main.gameObject);
        AddAnimator(main.gameObject, panelAnimator, true);
        menu.mainPanel = main.gameObject;

        RectTransform titleGroup = Place(UIObject("Title", main), TopLeft, TopLeft, new Vector2(130f, -110f), new Vector2(900f, 400f));
        AddAnimator(titleGroup.gameObject, titleAnimator, true);
        Text(titleGroup, "Flail", "FLAIL", fontTitle, 168, Palette.Cyan, TextAlignmentOptions.TopLeft, TopLeft, TopLeft, Vector2.zero, new Vector2(900f, 180f), 12f)
            .fontSharedMaterial = titleGlowCyan;
        Text(titleGroup, "Storm", "STORM", fontTitle, 168, Palette.Magenta, TextAlignmentOptions.TopLeft, TopLeft, TopLeft, new Vector2(0f, -150f), new Vector2(900f, 180f), 12f)
            .fontSharedMaterial = titleGlowMagenta;
        Text(titleGroup, "Tagline", "SWING.  SMASH.  SURVIVE.", fontTitle, 30, new Color(1f, 1f, 1f, 0.75f), TextAlignmentOptions.TopLeft, TopLeft, TopLeft, new Vector2(8f, -340f), new Vector2(900f, 50f), 22f);

        Vector2 bSize = new Vector2(440f, 80f);
        float y0 = -560f;
        menu.playButton = MakeButton(main, "PlayButton", "PLAY", TopLeft, TopLeft, new Vector2(130f, y0), bSize, menu.OpenLevelSelect, Palette.Cyan, false, 38f);
        MakeButton(main, "HowToPlayButton", "HOW TO PLAY", TopLeft, TopLeft, new Vector2(130f, y0 - 100f), bSize, menu.OpenHowToPlay, Palette.Cyan);
        MakeButton(main, "SettingsButton", "SETTINGS", TopLeft, TopLeft, new Vector2(130f, y0 - 200f), bSize, menu.OpenSettings, Palette.Cyan);
        MakeButton(main, "QuitButton", "QUIT", TopLeft, TopLeft, new Vector2(130f, y0 - 300f), bSize, menu.QuitGame, Palette.Magenta, true);

        menu.highScoreText = Text(main, "HighScore", "HIGH SCORE  0", fontMono, 28, Palette.Yellow, TextAlignmentOptions.BottomLeft, BottomLeft, BottomLeft, new Vector2(136f, 60f), new Vector2(700f, 40f), 4f);
        Text(main, "Controls", "<color=#22E6FF>MOVE</color>  WASD / ARROWS / STICK      <color=#22E6FF>DASH</color>  SPACE / (A)      <color=#22E6FF>PAUSE</color>  ESC",
            fontTitle, 22, Palette.Muted, TextAlignmentOptions.BottomRight, BottomRight, BottomRight, new Vector2(-60f, 60f), new Vector2(1100f, 40f), 4f);
        Text(main, "Version", "v1.0", fontMono, 18, new Color(1f, 1f, 1f, 0.3f), TextAlignmentOptions.TopRight, TopRight, TopRight, new Vector2(-40f, -30f), new Vector2(200f, 30f));

        // Level select panel
        RectTransform select = Stretch(UIObject("LevelSelectPanel", canvas.transform));
        Group(select.gameObject);
        AddAnimator(select.gameObject, panelAnimator, true);
        menu.levelSelectPanel = select.gameObject;
        FullImage(select, "Dim", spWhite, new Color(0.01f, 0.01f, 0.04f, 0.55f));
        Text(select, "Header", "SELECT LEVEL", fontTitle, 72, Color.white, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -90f), new Vector2(1200f, 100f), 18f)
            .fontSharedMaterial = titleGlowWhite;
        Img(select, "StarIcon", spStar, Palette.Yellow, TopCenter, Center, new Vector2(-60f, -215f), new Vector2(40f, 40f));
        menu.totalStarsText = Text(select, "TotalStars", "0 / 12", fontMono, 32, Palette.Yellow, TextAlignmentOptions.Left, TopCenter, MiddleLeft, new Vector2(-30f, -215f), new Vector2(300f, 50f));

        menu.levelCards = new LevelSelectCard[4];
        for (int i = 0; i < 4; i++)
        {
            float x = -630f + i * 420f;
            menu.levelCards[i] = MakeLevelCard(select, i, new Vector2(x, 10f), menu);
        }
        MakeButton(select, "BackButton", "BACK", BottomCenter, BottomCenter, new Vector2(0f, 80f), new Vector2(340f, 76f), menu.BackToMain, Palette.Cyan, true);
        Text(select, "Hint", "Clear a level to unlock the next one", fontBody, 22, Palette.Muted, TextAlignmentOptions.Center, BottomCenter, BottomCenter, new Vector2(0f, 180f), new Vector2(900f, 40f), 2f);

        // How to play panel
        RectTransform how = Stretch(UIObject("HowToPlayPanel", canvas.transform));
        Group(how.gameObject);
        AddAnimator(how.gameObject, panelAnimator, true);
        menu.howToPlayPanel = how.gameObject;
        FullImage(how, "Dim", spWhite, new Color(0.01f, 0.01f, 0.04f, 0.6f));
        Text(how, "Header", "HOW TO PLAY", fontTitle, 72, Color.white, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -90f), new Vector2(1200f, 100f), 18f)
            .fontSharedMaterial = titleGlowWhite;
        HowCard(how, new Vector2(-560f, 90f), Palette.Cyan, "MOVE", "WASD / ARROWS\nLEFT STICK", "Your ball swings\nbehind you on a chain.");
        HowCard(how, new Vector2(-187f, 90f), Palette.Magenta, "SMASH", "KEEP MOVING", "Faster swings hit harder.\nThe ball glows when it's fast.");
        HowCard(how, new Vector2(187f, 90f), Palette.Yellow, "DASH", "SPACE / SHIFT / (A)", "A quick burst.\nYou can't be hurt mid-dash.");
        HowCard(how, new Vector2(560f, 90f), Palette.Green, "COMBO", "CHAIN KILLS", "Quick kills multiply your\nscore up to x5.");
        Text(how, "Rules",
            "<color=#3DFF8C>WIN</color>  Clear every wave (and the boss) of a level.     <color=#FF3B5C>LOSE</color>  Lose all 3 lives.\n" +
            "<color=#22E6FF>SHARDS</color> give points.   <color=#FF4FD8>MEGA BALL</color>, <color=#22E6FF>SHIELD</color> and <color=#FFD23F>MAGNET</color> power-ups appear between waves.",
            fontBody, 28, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Center, Center, Center, new Vector2(0f, -250f), new Vector2(1600f, 120f), 1f).lineSpacing = 20f;
        MakeButton(how, "BackButton", "BACK", BottomCenter, BottomCenter, new Vector2(0f, 80f), new Vector2(340f, 76f), menu.BackToMain, Palette.Cyan, true);

        menu.settingsMenu = BuildSettings(canvas.transform);

        select.gameObject.SetActive(false);
        how.gameObject.SetActive(false);
        EditorSceneManager.SaveScene(scene, ScenesDir + "/MainMenu.unity");
    }

    static void FloatingEnemy(Mesh mesh, string materialFromPrefab, Vector3 position, float scale)
    {
        string matName = materialFromPrefab;
        GameObject g = Model(materialFromPrefab, mesh, M(matName), null, position, Vector3.one * scale);
        Spinner s = g.AddComponent<Spinner>();
        s.degreesPerSecond = new Vector3(20f, 90f, 0f);
        s.bobHeight = 0.4f;
        s.bobSpeed = 1.2f;
    }

    static void HowCard(Transform parent, Vector2 pos, Color accent, string title, string keys, string body)
    {
        RectTransform card = Panel(parent, title + "Card", Center, Center, pos, new Vector2(340f, 330f), accent);
        Text(card, "Title", title, fontTitle, 46, accent, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -36f), new Vector2(320f, 60f), 10f);
        Text(card, "Keys", keys, fontMono, 22, Color.white, TextAlignmentOptions.Center, Center, Center, new Vector2(0f, 20f), new Vector2(320f, 70f), 2f);
        Text(card, "Body", body, fontBody, 22, Palette.Muted, TextAlignmentOptions.Center, BottomCenter, BottomCenter, new Vector2(0f, 36f), new Vector2(320f, 80f));
    }

    static LevelSelectCard MakeLevelCard(Transform parent, int index, Vector2 pos, MainMenu menu)
    {
        Vector2 size = new Vector2(380f, 470f);
        RectTransform rt = Place(UIObject("LevelCard" + (index + 1), parent), Center, Center, pos, size);
        Image glow = Img(rt, "Glow", spGlow, new Color(1f, 1f, 1f, 0f), Center, Center, Vector2.zero, size + new Vector2(80f, 80f));
        Image bg = FullImage(rt, "Background", spRounded, Palette.Panel);
        bg.raycastTarget = true;
        FullImage(rt, "Outline", spOutline, new Color(1f, 1f, 1f, 0.25f));

        LevelSelectCard card = rt.gameObject.AddComponent<LevelSelectCard>();
        card.accentBar = Img(rt, "AccentBar", spPill, Palette.Cyan, TopCenter, TopCenter, new Vector2(0f, -14f), new Vector2(330f, 8f));
        card.numberText = Text(rt, "Number", "01", fontMono, 96, new Color(1f, 1f, 1f, 0.16f), TextAlignmentOptions.TopLeft, TopLeft, TopLeft, new Vector2(26f, -26f), new Vector2(200f, 110f));
        card.difficultyText = Text(rt, "Difficulty", "EASY", fontTitle, 24, Palette.Cyan, TextAlignmentOptions.TopRight, TopRight, TopRight, new Vector2(-28f, -44f), new Vector2(200f, 40f), 10f);
        card.nameText = Text(rt, "Name", "AWAKENING", fontTitle, 40, Color.white, TextAlignmentOptions.TopLeft, TopLeft, TopLeft, new Vector2(28f, -150f), new Vector2(330f, 60f), 4f);
        card.descriptionText = Text(rt, "Description", "", fontBody, 22, Palette.Muted, TextAlignmentOptions.TopLeft, TopLeft, TopLeft, new Vector2(28f, -210f), new Vector2(324f, 100f));
        card.descriptionText.textWrappingMode = TextWrappingModes.Normal;

        card.stars = new Image[3];
        for (int s = 0; s < 3; s++)
            card.stars[s] = Img(rt, "Star" + (s + 1), spStar, new Color(1f, 1f, 1f, 0.15f), BottomLeft, Center, new Vector2(58f + s * 62f, 120f), new Vector2(52f, 52f));
        card.bestText = Text(rt, "Best", "NOT PLAYED", fontMono, 22, new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.BottomLeft, BottomLeft, BottomLeft, new Vector2(30f, 36f), new Vector2(330f, 40f));

        // Lock overlay
        RectTransform lockRt = Stretch(UIObject("Lock", rt));
        Image lockBg = lockRt.gameObject.AddComponent<Image>();
        lockBg.sprite = spRounded;
        lockBg.type = Image.Type.Sliced;
        lockBg.color = new Color(0.01f, 0.01f, 0.03f, 0.78f);
        lockBg.raycastTarget = false;
        // The padlock sits where the stars would be, so it never covers the text
        Img(lockRt, "LockIcon", spLock, new Color(1f, 1f, 1f, 0.85f), BottomCenter, Center, new Vector2(0f, 110f), new Vector2(76f, 76f));
        card.lockOverlay = lockRt.gameObject;

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        b.transition = Selectable.Transition.None;
        UnityEditor.Events.UnityEventTools.AddIntPersistentListener(b.onClick, menu.StartLevel, index);
        card.button = b;

        UIButtonFX fx = rt.gameObject.AddComponent<UIButtonFX>();
        fx.background = bg;
        fx.glow = glow;
        fx.normalColor = Palette.Panel;
        fx.hoverColor = Palette.PanelLight;
        fx.hoverScale = 1.04f;
        return card;
    }

    // ================================================================== GAMEPLAY
    static void BuildGameplayScene()
    {
        var scene = NewScene();
        MakeLighting();
        Volume volume = MakeVolume();
        PostFXController postFx = volume.gameObject.AddComponent<PostFXController>();
        postFx.volume = volume;

        Camera cam = MakeCamera(new Vector3(0f, 20f, -13.5f), new Vector3(60f, 0f, 0f), 50f);
        CameraRig rig = cam.gameObject.AddComponent<CameraRig>();

        MakeOuterFloor();
        MakeDecor(30, 30f, 55f, -2f, 10f, 7);
        MakeAmbientParticles(new Vector3(32f, 2f, 20f), new Vector3(0f, 0.5f, 0f));
        Renderer[] accents = MakeArena(out Light accentLight);

        // Player
        GameObject playerRig = Instance("Player");
        PlayerController player = playerRig.GetComponentInChildren<PlayerController>();
        FlailBall ball = playerRig.GetComponentInChildren<FlailBall>();
        rig.target = player.transform;

        // Hazards
        Vector3[] zonePositions =
        {
            new Vector3(-9f, 0f, 4.5f), new Vector3(9f, 0f, -4.5f), new Vector3(9f, 0f, 4.5f),
            new Vector3(-9f, 0f, -4.5f), new Vector3(0f, 0f, 6.5f), new Vector3(0f, 0f, -6.5f)
        };
        ElectricZone[] zones = new ElectricZone[zonePositions.Length];
        GameObject hazards = new GameObject("Hazards");
        for (int i = 0; i < zonePositions.Length; i++)
        {
            GameObject z = Instance("ElectricZone");
            z.name = "ElectricZone" + (i + 1);
            z.transform.SetParent(hazards.transform, true);
            z.transform.position = zonePositions[i];
            zones[i] = z.GetComponent<ElectricZone>();
            zones[i].startDelay = i * 1.3f;
        }
        LaserFence fence = MakeLaserFence();

        // Managers
        GameObject managers = new GameObject("Game Managers");
        GameManager gm = managers.AddComponent<GameManager>();
        WaveSpawner spawner = managers.AddComponent<WaveSpawner>();
        managers.AddComponent<TimeController>();
        TutorialGuide tutorial = managers.AddComponent<TutorialGuide>();

        spawner.chaserPrefab = P<Enemy>("Enemy_Chaser");
        spawner.shooterPrefab = P<Enemy>("Enemy_Shooter");
        spawner.splitterPrefab = P<Enemy>("Enemy_Splitter");
        spawner.bomberPrefab = P<Enemy>("Enemy_Bomber");
        spawner.brutePrefab = P<Enemy>("Enemy_Brute");
        spawner.miniPrefab = P<Enemy>("Enemy_Mini");
        spawner.bossPrefab = P<BossController>("Boss_CoreWarden");
        spawner.portalPrefab = P<SpawnPortal>("SpawnPortal");
        spawner.arenaHalfSize = ArenaHalf - Vector2.one;
        spawner.powerUpPrefabs = new[] { P<Pickup>("PowerUp_MegaBall"), P<Pickup>("PowerUp_Shield"), P<Pickup>("PowerUp_Magnet") };
        spawner.heartPrefab = P<Pickup>("Pickup_Heart");

        gm.levels = levelAssets;
        gm.player = player;
        gm.ball = ball;
        gm.spawner = spawner;
        gm.tutorial = tutorial;
        gm.electricZones = zones;
        gm.laserFence = fence;
        gm.accentRenderers = accents;
        gm.accentLight = accentLight;
        gm.floatingTextPrefab = P<FloatingText>("FloatingText");

        AudioManager am = AddAudio(null);
        am.sceneMusic = am.gameMusic;

        // UI
        MakeEventSystem();
        gm.hud = BuildHUD();
        BuildPauseMenu(player.controls);

        EditorSceneManager.SaveScene(scene, ScenesDir + "/Gameplay.unity");
    }

    static Renderer[] MakeArena(out Light accentLight)
    {
        GameObject arena = new GameObject("Arena");
        float w = ArenaHalf.x, h = ArenaHalf.y;

        GameObject floor = Model("Floor", meshCube, M("Floor"), arena.transform, new Vector3(0f, -0.1f, 0f), new Vector3(w * 2f + 2f, 0.2f, h * 2f + 2f), default, false);
        floor.GetComponent<MeshRenderer>().receiveShadows = true;
        floor.AddComponent<BoxCollider>();

        var accents = new System.Collections.Generic.List<Renderer>();
        // Four walls with a glowing strip on top and along the bottom edge
        Vector3[] wallPos = { new Vector3(0f, 0.7f, h + 0.5f), new Vector3(0f, 0.7f, -h - 0.5f), new Vector3(w + 0.5f, 0.7f, 0f), new Vector3(-w - 0.5f, 0.7f, 0f) };
        Vector3[] wallSize = { new Vector3(w * 2f + 2f, 1.4f, 1f), new Vector3(w * 2f + 2f, 1.4f, 1f), new Vector3(1f, 1.4f, h * 2f), new Vector3(1f, 1.4f, h * 2f) };
        for (int i = 0; i < 4; i++)
        {
            GameObject wall = Model("Wall" + (i + 1), meshCube, M("Wall"), arena.transform, wallPos[i], wallSize[i]);
            wall.AddComponent<BoxCollider>();
            Vector3 stripSize = wallSize[i];
            stripSize.y = 0.08f;
            if (i < 2) stripSize.z = 0.3f; else stripSize.x = 0.3f;
            accents.Add(Model("TopStrip" + (i + 1), meshCube, M("WallStrip"), arena.transform, wallPos[i] + Vector3.up * 0.74f, stripSize, default, false).GetComponent<Renderer>());

            // inner floor edge line
            Vector3 inward = -new Vector3(Mathf.Sign(wallPos[i].x) * (i >= 2 ? 1f : 0f), 0f, Mathf.Sign(wallPos[i].z) * (i < 2 ? 1f : 0f));
            Vector3 edgePos = new Vector3(wallPos[i].x, 0.02f, wallPos[i].z) + inward * 0.55f;
            Vector3 edgeSize = i < 2 ? new Vector3(w * 2f, 0.03f, 0.1f) : new Vector3(0.1f, 0.03f, h * 2f);
            accents.Add(Model("EdgeLine" + (i + 1), meshCube, M("WallStrip"), arena.transform, edgePos, edgeSize, default, false).GetComponent<Renderer>());
        }

        // Corner pillars with glowing caps
        for (int i = 0; i < 4; i++)
        {
            float sx = i % 2 == 0 ? 1f : -1f, sz = i < 2 ? 1f : -1f;
            Vector3 p = new Vector3(sx * (w + 0.5f), 1.2f, sz * (h + 0.5f));
            Model("Pillar" + (i + 1), meshHex, M("Pillar"), arena.transform, p, new Vector3(2f, 2.4f, 2f));
            GameObject cap = Model("PillarCap" + (i + 1), meshHex, M("PillarCap"), arena.transform, p + Vector3.up * 1.3f, new Vector3(1.6f, 0.2f, 1.6f), default, false);
            accents.Add(cap.GetComponent<Renderer>());
        }

        accentLight = PointLight(arena.transform, Palette.Cyan, 40f, 1.2f, new Vector3(0f, 8f, 0f));
        return accents.ToArray();
    }

    static LaserFence MakeLaserFence()
    {
        GameObject root = new GameObject("LaserFence");
        Body(root, 1f, 0f, RigidbodyConstraints.FreezeAll, CollisionDetectionMode.Discrete, true);
        LaserFence fence = root.AddComponent<LaserFence>();
        Transform Beam(string name, Vector3 scale)
        {
            GameObject b = Model(name, meshCube, M("Laser"), root.transform, new Vector3(0f, 0.5f, 0f), scale, default, false);
            BoxCollider c = b.AddComponent<BoxCollider>();
            c.isTrigger = true;
            return b.transform;
        }
        fence.north = Beam("North", new Vector3(30f, 0.12f, 0.12f));
        fence.south = Beam("South", new Vector3(30f, 0.12f, 0.12f));
        fence.east = Beam("East", new Vector3(0.12f, 0.12f, 18f));
        fence.west = Beam("West", new Vector3(0.12f, 0.12f, 18f));
        fence.startHalfSize = ArenaHalf - new Vector2(0.5f, 0.5f);
        root.SetActive(false);
        return fence;
    }

    // ------------------------------------------------------------------ HUD
    static HUD BuildHUD()
    {
        Canvas canvas = MakeCanvas("HUD Canvas", 0);
        HUD hud = canvas.gameObject.AddComponent<HUD>();
        Transform c = canvas.transform;

        // Damage flash (red vignette)
        hud.damageFlash = FullImage(c, "DamageFlash", spVignette, new Color(1f, 0.1f, 0.25f, 0f));

        // Dark fade along the top edge so the HUD text is always readable
        Image topShade = Img(c, "TopShade", spFadeDown, new Color(0.01f, 0.01f, 0.03f, 0.85f), TopCenter, TopCenter, Vector2.zero, new Vector2(100f, 230f));
        RectTransform shadeRt = topShade.rectTransform;
        shadeRt.anchorMin = new Vector2(0f, 1f);
        shadeRt.anchorMax = new Vector2(1f, 1f);
        shadeRt.sizeDelta = new Vector2(0f, 230f);
        topShade.raycastTarget = false;

        // ---- Top left: hull + lives
        RectTransform hull = Place(UIObject("HullPanel", c), TopLeft, TopLeft, new Vector2(40f, -34f), new Vector2(520f, 120f));
        Text(hull, "Label", "HULL", fontTitle, 22, Palette.Muted, TextAlignmentOptions.TopLeft, TopLeft, TopLeft, Vector2.zero, new Vector2(200f, 30f), 10f);
        Img(hull, "BarBack", spPill, new Color(1f, 1f, 1f, 0.08f), TopLeft, TopLeft, new Vector2(0f, -36f), new Vector2(400f, 22f));
        hud.healthTrail = Bar(hull, "Trail", new Color(1f, 1f, 1f, 0.55f), TopLeft, TopLeft, new Vector2(3f, -39f), new Vector2(394f, 16f));
        hud.healthFill = Bar(hull, "Fill", Palette.Cyan, TopLeft, TopLeft, new Vector2(3f, -39f), new Vector2(394f, 16f));
        hud.healthText = Text(hull, "Value", "100", fontMono, 30, Color.white, TextAlignmentOptions.Left, TopLeft, TopLeft, new Vector2(414f, -30f), new Vector2(100f, 36f));
        Text(hull, "LivesLabel", "LIVES", fontTitle, 22, Palette.Muted, TextAlignmentOptions.TopLeft, TopLeft, TopLeft, new Vector2(0f, -78f), new Vector2(200f, 30f), 10f);
        hud.lifeIcons = new Image[3];
        for (int i = 0; i < 3; i++)
            hud.lifeIcons[i] = Img(hull, "Life" + (i + 1), spDiamond, Palette.Cyan, TopLeft, Center, new Vector2(110f + i * 40f, -92f), new Vector2(30f, 30f));

        // ---- Top centre: level, wave, enemies
        hud.levelText = Text(c, "LevelName", "LEVEL 1", fontTitle, 22, Palette.Muted, TextAlignmentOptions.Top, TopCenter, TopCenter, new Vector2(0f, -30f), new Vector2(800f, 30f), 8f);
        hud.waveText = Text(c, "Wave", "WAVE 1 / 3", fontTitle, 44, Color.white, TextAlignmentOptions.Top, TopCenter, TopCenter, new Vector2(0f, -60f), new Vector2(800f, 60f), 10f);
        hud.enemiesText = Text(c, "Enemies", "", fontMono, 22, Palette.Cyan, TextAlignmentOptions.Top, TopCenter, TopCenter, new Vector2(0f, -116f), new Vector2(800f, 30f), 4f);

        // ---- Top right: score, best, timer
        hud.scoreText = Text(c, "Score", "0", fontMono, 68, Color.white, TextAlignmentOptions.TopRight, TopRight, TopRight, new Vector2(-40f, -24f), new Vector2(600f, 80f));
        hud.scoreRect = hud.scoreText.rectTransform;
        hud.highScoreText = Text(c, "Best", "BEST 0", fontMono, 22, Palette.Yellow, TextAlignmentOptions.TopRight, TopRight, TopRight, new Vector2(-42f, -104f), new Vector2(600f, 30f));
        Text(c, "TimeLabel", "TIME", fontTitle, 20, Palette.Muted, TextAlignmentOptions.TopRight, TopRight, TopRight, new Vector2(-150f, -146f), new Vector2(200f, 30f), 8f);
        hud.timerText = Text(c, "Timer", "0:00", fontMono, 34, Color.white, TextAlignmentOptions.TopRight, TopRight, TopRight, new Vector2(-42f, -138f), new Vector2(200f, 40f));

        // ---- Right middle: combo
        RectTransform combo = Place(UIObject("Combo", c), MiddleRight, MiddleRight, new Vector2(-60f, 120f), new Vector2(320f, 200f));
        hud.comboGroup = Group(combo.gameObject, 0f);
        hud.comboRect = combo;
        hud.comboMultiplierText = Text(combo, "Multiplier", "x2", fontMono, 120, Palette.Yellow, TextAlignmentOptions.Right, TopRight, TopRight, Vector2.zero, new Vector2(320f, 130f));
        hud.comboCountText = Text(combo, "Count", "5 COMBO", fontTitle, 28, Color.white, TextAlignmentOptions.Right, TopRight, TopRight, new Vector2(0f, -128f), new Vector2(320f, 40f), 8f);
        Img(combo, "BarBack", spPill, new Color(1f, 1f, 1f, 0.1f), TopRight, TopRight, new Vector2(0f, -176f), new Vector2(260f, 10f));
        hud.comboBar = Bar(combo, "Bar", Palette.Yellow, TopRight, TopRight, new Vector2(0f, -176f), new Vector2(260f, 10f));
        hud.multiplierColors = new[] { Color.white, Palette.Cyan, Palette.Green, Palette.Yellow, Palette.Magenta };

        // ---- Bottom left: dash + power-up
        RectTransform dash = Place(UIObject("Dash", c), BottomLeft, Center, new Vector2(90f, 90f), new Vector2(96f, 96f));
        Img(dash, "Back", spRingThick, new Color(1f, 1f, 1f, 0.12f), Center, Center, Vector2.zero, new Vector2(96f, 96f));
        hud.dashFill = Img(dash, "Fill", spRingThick, Palette.Cyan, Center, Center, Vector2.zero, new Vector2(96f, 96f));
        hud.dashFill.type = Image.Type.Filled;
        hud.dashFill.fillMethod = Image.FillMethod.Radial360;
        hud.dashFill.fillOrigin = (int)Image.Origin360.Top;
        hud.dashLabel = Text(dash, "Label", "DASH", fontTitle, 20, Color.white, TextAlignmentOptions.Center, Center, Center, Vector2.zero, new Vector2(96f, 30f), 4f);
        Text(dash, "Key", "SPACE", fontMono, 14, Palette.Muted, TextAlignmentOptions.Center, Center, Center, new Vector2(0f, -66f), new Vector2(120f, 20f));

        RectTransform power = Place(UIObject("PowerUp", c), BottomLeft, MiddleLeft, new Vector2(160f, 90f), new Vector2(320f, 70f));
        hud.powerUpGroup = Group(power.gameObject, 0f);
        hud.powerUpText = Text(power, "Name", "MEGA BALL", fontTitle, 30, Palette.Magenta, TextAlignmentOptions.Left, TopLeft, TopLeft, Vector2.zero, new Vector2(320f, 40f), 8f);
        Img(power, "BarBack", spPill, new Color(1f, 1f, 1f, 0.1f), TopLeft, TopLeft, new Vector2(0f, -46f), new Vector2(260f, 10f));
        hud.powerUpFill = Bar(power, "Bar", Palette.Magenta, TopLeft, TopLeft, new Vector2(0f, -46f), new Vector2(260f, 10f));

        // ---- Boss bar (bottom centre)
        RectTransform boss = Place(UIObject("BossBar", c), BottomCenter, BottomCenter, new Vector2(0f, 46f), new Vector2(900f, 70f));
        hud.bossGroup = Group(boss.gameObject, 0f);
        hud.bossNameText = Text(boss, "Name", "CORE WARDEN", fontTitle, 28, Palette.Red, TextAlignmentOptions.Left, TopLeft, TopLeft, Vector2.zero, new Vector2(500f, 36f), 12f);
        hud.bossStateText = Text(boss, "State", "SHIELDED", fontMono, 22, Palette.Muted, TextAlignmentOptions.Right, TopRight, TopRight, new Vector2(0f, -4f), new Vector2(400f, 30f), 4f);
        Img(boss, "BarBack", spPill, new Color(1f, 1f, 1f, 0.1f), BottomCenter, BottomCenter, Vector2.zero, new Vector2(900f, 22f));
        hud.bossFill = Bar(boss, "Fill", Palette.Red, BottomCenter, BottomCenter, new Vector2(0f, 3f), new Vector2(892f, 16f));

        // ---- Tutorial / hint prompt
        RectTransform prompt = Panel(c, "Prompt", BottomCenter, BottomCenter, new Vector2(0f, 150f), new Vector2(1240f, 84f), Palette.Cyan);
        hud.promptGroup = Group(prompt.gameObject, 0f);
        hud.promptText = Text(prompt, "Text", "", fontTitle, 30, Color.white, TextAlignmentOptions.Center, Center, Center, Vector2.zero, new Vector2(1200f, 80f), 2f);

        // ---- Banner (centre)
        RectTransform banner = Place(UIObject("Banner", c), Center, Center, new Vector2(0f, 170f), new Vector2(1920f, 220f));
        Group(banner.gameObject, 0f);
        hud.bannerAnimator = AddAnimator(banner.gameObject, bannerAnimator, true);
        Img(banner, "Band", spWhite, new Color(0.01f, 0.01f, 0.05f, 0.55f), Center, Center, Vector2.zero, new Vector2(1920f, 190f));
        Img(banner, "LineTop", spWhite, new Color(1f, 1f, 1f, 0.15f), Center, Center, new Vector2(0f, 95f), new Vector2(1920f, 2f));
        Img(banner, "LineBottom", spWhite, new Color(1f, 1f, 1f, 0.15f), Center, Center, new Vector2(0f, -95f), new Vector2(1920f, 2f));
        hud.bannerTitle = Text(banner, "Title", "WAVE 1", fontTitle, 100, Color.white, TextAlignmentOptions.Center, Center, Center, new Vector2(0f, 18f), new Vector2(1800f, 120f), 16f);
        hud.bannerTitle.fontSharedMaterial = titleGlowWhite;
        hud.bannerSubtitle = Text(banner, "Subtitle", "", fontTitle, 30, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Center, Center, Center, new Vector2(0f, -58f), new Vector2(1800f, 40f), 14f);

        // ---- Countdown
        RectTransform cd = Place(UIObject("Countdown", c), Center, Center, new Vector2(0f, -60f), new Vector2(600f, 260f));
        Group(cd.gameObject, 0f);
        hud.countdownAnimator = AddAnimator(cd.gameObject, countdownAnimator, true);
        hud.countdownText = Text(cd, "Text", "3", fontMono, 220, Color.white, TextAlignmentOptions.Center, Center, Center, Vector2.zero, new Vector2(600f, 260f));
        hud.countdownText.fontSharedMaterial = titleGlowWhite;
        return hud;
    }

    static void BuildPauseMenu(UnityEngine.InputSystem.InputActionAsset controls)
    {
        Canvas canvas = MakeCanvas("Pause Canvas", 10);
        PauseMenu pause = canvas.gameObject.AddComponent<PauseMenu>();
        pause.controls = controls;

        RectTransform panel = Stretch(UIObject("PausePanel", canvas.transform));
        Image dim = panel.gameObject.AddComponent<Image>();
        dim.color = new Color(0.01f, 0.01f, 0.04f, 0.7f);
        pause.pausePanel = panel.gameObject;

        RectTransform box = Panel(panel, "Box", Center, Center, Vector2.zero, new Vector2(600f, 640f), Palette.Cyan);
        Group(box.gameObject);
        AddAnimator(box.gameObject, panelAnimator, true);
        Text(box, "Title", "PAUSED", fontTitle, 72, Color.white, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -50f), new Vector2(560f, 90f), 18f)
            .fontSharedMaterial = titleGlowCyan;
        Vector2 size = new Vector2(420f, 78f);
        pause.firstButton = MakeButton(box, "ResumeButton", "RESUME", Center, Center, new Vector2(0f, 90f), size, pause.Resume, Palette.Cyan);
        MakeButton(box, "RestartButton", "RESTART", Center, Center, new Vector2(0f, -8f), size, pause.Restart, Palette.Cyan);
        MakeButton(box, "SettingsButton", "SETTINGS", Center, Center, new Vector2(0f, -106f), size, pause.OpenSettings, Palette.Cyan);
        MakeButton(box, "MenuButton", "MAIN MENU", Center, Center, new Vector2(0f, -204f), size, pause.QuitToMenu, Palette.Magenta, true);

        pause.settingsMenu = BuildSettings(canvas.transform);
        panel.gameObject.SetActive(false);
    }

    // ================================================================== GAME OVER / RESULTS
    static void BuildGameOverScene()
    {
        var scene = NewScene();
        MakeLighting();
        MakeVolume();
        Camera cam = MakeCamera(new Vector3(0f, 7f, -14f), new Vector3(20f, 0f, 0f), 50f);
        Spinner sway = cam.gameObject.AddComponent<Spinner>();
        sway.degreesPerSecond = Vector3.zero;
        sway.bobHeight = 0.4f;
        sway.bobSpeed = 0.4f;
        MakeOuterFloor();
        MakeDecor(30, 12f, 40f, 1f, 12f, 11);
        MakeAmbientParticles(new Vector3(40f, 6f, 30f), new Vector3(0f, 1f, 8f));
        AudioManager am = AddAudio(null);
        am.sceneMusic = am.menuMusic;

        Canvas canvas = MakeCanvas("Results Canvas", 0);
        MakeEventSystem();
        ResultsScreen results = canvas.gameObject.AddComponent<ResultsScreen>();
        results.levels = levelAssets;
        FullImage(canvas.transform, "Dim", spWhite, new Color(0.01f, 0.01f, 0.04f, 0.45f));

        RectTransform panel = Panel(canvas.transform, "ResultsPanel", Center, Center, new Vector2(0f, 10f), new Vector2(1100f, 860f), Palette.Cyan);
        Group(panel.gameObject);
        AddAnimator(panel.gameObject, panelAnimator, true);

        results.titleText = Text(panel, "Title", "LEVEL CLEAR", fontTitle, 92, Palette.Green, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -40f), new Vector2(1060f, 110f), 14f);
        results.titleText.fontSharedMaterial = titleGlowWhite;
        results.titleUnderline = Img(panel, "Underline", spPill, Palette.Green, TopCenter, TopCenter, new Vector2(0f, -156f), new Vector2(240f, 6f));
        results.subtitleText = Text(panel, "Subtitle", "LEVEL 1 · AWAKENING", fontTitle, 26, Palette.Muted, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -178f), new Vector2(1060f, 40f), 12f);

        Text(panel, "ScoreLabel", "SCORE", fontTitle, 22, Palette.Muted, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -240f), new Vector2(400f, 30f), 12f);
        results.scoreText = Text(panel, "Score", "0", fontMono, 104, Color.white, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -268f), new Vector2(800f, 120f));

        RectTransform badge = Place(UIObject("NewHighScore", panel), TopCenter, Center, new Vector2(330f, -300f), new Vector2(250f, 48f));
        Image badgeBg = badge.gameObject.AddComponent<Image>();
        badgeBg.sprite = spPill;
        badgeBg.type = Image.Type.Sliced;
        badgeBg.color = Palette.Yellow;
        Text(badge, "Text", "NEW HIGH SCORE!", fontTitle, 20, Palette.Ink, TextAlignmentOptions.Center, Center, Center, Vector2.zero, new Vector2(250f, 48f), 4f);
        badge.localEulerAngles = new Vector3(0f, 0f, 8f);
        results.newHighScoreBadge = badge.gameObject;

        // Stats row
        string[] labels = { "TIME", "KILLS", "BEST COMBO", "LIVES LEFT" };
        TextMeshProUGUI[] values = new TextMeshProUGUI[4];
        for (int i = 0; i < 4; i++)
        {
            float x = -390f + i * 260f;
            RectTransform box = Place(UIObject("Stat" + labels[i], panel), Center, Center, new Vector2(x, -10f), new Vector2(230f, 110f));
            Image bg = box.gameObject.AddComponent<Image>();
            bg.sprite = spRounded;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.13f, 0.9f, 1f, 0.07f);
            Text(box, "Label", labels[i], fontTitle, 18, Palette.Muted, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -14f), new Vector2(230f, 26f), 8f);
            values[i] = Text(box, "Value", "0", fontMono, 46, Color.white, TextAlignmentOptions.Center, BottomCenter, BottomCenter, new Vector2(0f, 12f), new Vector2(230f, 60f));
        }
        results.timeText = values[0];
        results.killsText = values[1];
        results.comboText = values[2];
        results.livesText = values[3];

        // Stars
        results.stars = new Image[3];
        results.starLabels = new TextMeshProUGUI[3];
        for (int i = 0; i < 3; i++)
        {
            float x = -260f + i * 260f;
            results.stars[i] = Img(panel, "Star" + (i + 1), spStar, new Color(1f, 1f, 1f, 0.12f), Center, Center, new Vector2(x, -150f), new Vector2(92f, 92f));
            results.starLabels[i] = Text(panel, "StarLabel" + (i + 1), "", fontTitle, 18, Palette.Muted, TextAlignmentOptions.Center, Center, Center, new Vector2(x, -216f), new Vector2(250f, 30f), 4f);
        }

        // Buttons
        Vector2 bs = new Vector2(300f, 80f);
        results.nextButton = MakeButton(panel, "NextButton", "NEXT LEVEL", BottomCenter, BottomCenter, new Vector2(-320f, 50f), bs, results.NextLevel, Palette.Green);
        results.nextLabel = results.nextButton.GetComponentInChildren<TextMeshProUGUI>();
        results.retryButton = MakeButton(panel, "RetryButton", "RETRY  (R)", BottomCenter, BottomCenter, new Vector2(0f, 50f), bs, results.Retry, Palette.Cyan);
        results.menuButton = MakeButton(panel, "MenuButton", "MAIN MENU", BottomCenter, BottomCenter, new Vector2(320f, 50f), bs, results.MainMenuButton, Palette.Magenta, true);

        results.highScoreText = Text(canvas.transform, "HighScore", "HIGH SCORE 0", fontMono, 24, Palette.Yellow, TextAlignmentOptions.Center, BottomCenter, BottomCenter, new Vector2(0f, 30f), new Vector2(800f, 40f), 4f);

        EditorSceneManager.SaveScene(scene, ScenesDir + "/GameOver.unity");
    }
}
