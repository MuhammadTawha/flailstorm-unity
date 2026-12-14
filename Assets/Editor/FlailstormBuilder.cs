using System.IO;
using UnityEditor;
using UnityEngine;

// Builds the whole Flailstorm project from code: textures, meshes, materials,
// fonts, animations, prefabs, levels, scenes and project settings.
//
// Run it from the menu "Flailstorm > Rebuild Everything", or from the command
// line (Windows or macOS) with:
//   Unity -batchmode -projectPath <project> -executeMethod FlailstormBuilder.BuildAllBatch -quit
//
// The work is split over several files (partial class):
//   FlailstormBuilder.cs          - entry points and project settings
//   FlailstormBuilder.Assets.cs   - textures, sprites, meshes, materials, fonts
//   FlailstormBuilder.Animation.cs- animation clips and Animator controllers
//   FlailstormBuilder.Prefabs.cs  - player, enemies, boss, pickups, effects
//   FlailstormBuilder.UI.cs       - UI building helpers
//   FlailstormBuilder.Scenes.cs   - MainMenu, Gameplay and GameOver scenes
public static partial class FlailstormBuilder
{
    // Project folders
    const string Root = "Assets";
    const string ScenesDir = "Assets/Scenes";
    const string PrefabsDir = "Assets/Prefabs";
    const string FxDir = "Assets/Prefabs/Effects";
    const string MaterialsDir = "Assets/Materials";
    const string TexturesDir = "Assets/Textures";
    const string MeshesDir = "Assets/Meshes";
    const string AnimDir = "Assets/Animations";
    const string LevelsDir = "Assets/Levels";
    const string UIDir = "Assets/UI";
    const string AudioDir = "Assets/Audio";

    // Physics layers
    public const int PlayerLayer = 6;
    public const int BallLayer = 7;
    public const int EnemyLayer = 8;
    public const int BulletLayer = 9;
    public const int PickupLayer = 10;

    [MenuItem("Flailstorm/1. Import TextMesh Pro Essentials")]
    public static void ImportTMPEssentials()
    {
        if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            Debug.Log("[Builder] TMP Essentials already imported");
            return;
        }
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
        string package = Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
        AssetDatabase.ImportPackage(package, false);
        AssetDatabase.Refresh();
        Debug.Log("[Builder] Imported TMP Essentials from " + package);
    }

    [MenuItem("Flailstorm/2. Rebuild Everything")]
    public static void BuildAll()
    {
        CreateFolders();
        ConfigureProjectSettings();
        ConfigureAudioImport();

        CreateTextures();
        CreateSprites();
        CreateMeshes();
        CreateMaterials();
        CreateFonts();
        CreatePhysicsMaterials();
        CreatePostProcessProfile();
        CreateAnimations();
        CreateLevels();
        CreatePrefabs();

        BuildMainMenuScene();
        BuildGameplayScene();
        BuildGameOverScene();
        ConfigureBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EnsureEmissionOn();
        Debug.Log("[Builder] Flailstorm build complete");
    }

    // Command-line versions (exit code 1 on failure, so scripts can detect errors)
    public static void ImportTMPEssentialsBatch() { RunBatch(ImportTMPEssentials); }
    public static void BuildAllBatch() { RunBatch(BuildAll); }

    static void RunBatch(System.Action action)
    {
        try
        {
            action();
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Builder] FAILED: " + e);
            EditorApplication.Exit(1);
        }
    }

    // ------------------------------------------------------------------ folders
    static void CreateFolders()
    {
        string[] folders =
        {
            ScenesDir, PrefabsDir, FxDir, MaterialsDir, MaterialsDir + "/Physics", TexturesDir, MeshesDir,
            AnimDir, AnimDir + "/Clips", LevelsDir, UIDir, UIDir + "/Sprites", UIDir + "/Fonts"
        };
        foreach (string f in folders) EnsureFolder(f);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    // ------------------------------------------------------------------ settings
    static void ConfigureProjectSettings()
    {
        PlayerSettings.companyName = "Muhammad Tawha";
        PlayerSettings.productName = "Flailstorm";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.muhammadtawha.flailstorm");
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

        // Physics: 60 steps per second for a smooth, accurate wrecking ball
        Time.fixedDeltaTime = 1f / 60f;
        Physics.gravity = new Vector3(0f, -20f, 0f);

        SetupLayers();

        // Which layers collide with which
        Physics.IgnoreLayerCollision(PlayerLayer, BallLayer, true);     // the ball never hits its owner
        Physics.IgnoreLayerCollision(BallLayer, PickupLayer, true);
        Physics.IgnoreLayerCollision(EnemyLayer, PickupLayer, true);
        Physics.IgnoreLayerCollision(BulletLayer, EnemyLayer, true);    // enemies don't shoot each other
        Physics.IgnoreLayerCollision(BulletLayer, PickupLayer, true);
        Physics.IgnoreLayerCollision(BulletLayer, BulletLayer, true);
        Physics.IgnoreLayerCollision(PickupLayer, PickupLayer, true);

        // Rendering pipeline quality (both URP assets from the template)
        foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
        {
            var urp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (urp == null) continue;
            urp.supportsHDR = true;
            urp.msaaSampleCount = 4;
            urp.shadowDistance = 60f;
            EditorUtility.SetDirty(urp);
        }

        // Fog and ambient light give the arena its dark neon atmosphere
        AssetDatabase.SaveAssets();
    }

    static void SetupLayers()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(PlayerLayer).stringValue = "Player";
        layers.GetArrayElementAtIndex(BallLayer).stringValue = "Ball";
        layers.GetArrayElementAtIndex(EnemyLayer).stringValue = "Enemy";
        layers.GetArrayElementAtIndex(BulletLayer).stringValue = "EnemyBullet";
        layers.GetArrayElementAtIndex(PickupLayer).stringValue = "Pickup";
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    // Short sound effects load into memory; long music streams from disk
    static void ConfigureAudioImport()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(path);
            bool music = path.Contains("/Music/");
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.8f;
            importer.defaultSampleSettings = s;
            importer.forceToMono = !music;
            importer.loadInBackground = music;
            importer.SaveAndReimport();
        }
    }

    // ------------------------------------------------------------------ levels
    static LevelData[] levelAssets;

    static void CreateLevels()
    {
        levelAssets = new LevelData[4];

        levelAssets[0] = MakeLevel("Level1_Awakening", "Awakening", "EASY",
            "Learn to swing. Smash the Chasers.", Palette.Cyan,
            3, 4, 3, new[] { EnemyType.Chaser }, 1.3f, 6, 0.85f, 1f, 0, false, false, 120f, true);

        levelAssets[1] = MakeLevel("Level2_Overload", "Overload", "MEDIUM",
            "Shooters and Splitters. Mind the electric floor!", Palette.Yellow,
            4, 6, 3, new[] { EnemyType.Chaser, EnemyType.Shooter, EnemyType.Splitter }, 1.1f, 9, 1f, 1f, 4, false, false, 170f, false);

        levelAssets[2] = MakeLevel("Level3_Meltdown", "Meltdown", "HARD",
            "Bombers, armoured Brutes and closing lasers.", Palette.Magenta,
            5, 8, 4, new[] { EnemyType.Chaser, EnemyType.Shooter, EnemyType.Splitter, EnemyType.Bomber, EnemyType.Brute }, 0.95f, 12, 1.12f, 1.15f, 6, true, false, 240f, false);

        levelAssets[3] = MakeLevel("Level4_CoreWarden", "Core Warden", "BOSS",
            "Break the shields. Destroy the core.", Palette.Red,
            2, 6, 4, new[] { EnemyType.Chaser, EnemyType.Bomber, EnemyType.Shooter }, 1f, 8, 1.15f, 1.1f, 2, false, true, 210f, false);
    }

    static LevelData MakeLevel(string file, string name, string difficulty, string description, Color accent,
        int waves, int startBudget, int perWave, EnemyType[] types, float interval, int maxAlive,
        float speed, float health, int zones, bool fence, bool boss, float par, bool tutorial)
    {
        string path = LevelsDir + "/" + file + ".asset";
        LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
        if (level == null)
        {
            level = ScriptableObject.CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(level, path);
        }
        level.levelName = name;
        level.difficultyLabel = difficulty;
        level.description = description;
        level.accentColor = accent;
        level.waveCount = waves;
        level.startBudget = startBudget;
        level.budgetPerWave = perWave;
        level.enemyTypes = types;
        level.spawnInterval = interval;
        level.maxAliveEnemies = maxAlive;
        level.enemySpeedMultiplier = speed;
        level.enemyHealthMultiplier = health;
        level.electricZones = zones;
        level.laserFence = fence;
        level.bossFight = boss;
        level.parTime = par;
        level.showTutorial = tutorial;
        EditorUtility.SetDirty(level);
        return level;
    }

    // ------------------------------------------------------------------ build settings
    static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenesDir + "/MainMenu.unity", true),
            new EditorBuildSettingsScene(ScenesDir + "/Gameplay.unity", true),
            new EditorBuildSettingsScene(ScenesDir + "/GameOver.unity", true),
        };
    }

    // Every Lit material in this game glows, so make sure the emission
    // keyword is switched on (Unity can drop it when materials are re-imported)
    static void EnsureEmissionOn()
    {
        int fixedCount = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialsDir }))
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m == null || m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") continue;
            bool markedEmissive = (m.globalIlluminationFlags & MaterialGlobalIlluminationFlags.AnyEmissive) != 0;
            if (m.IsKeywordEnabled("_EMISSION") && markedEmissive) continue;
            m.EnableKeyword("_EMISSION");
            // URP turns the keyword back off unless the material is marked as emissive
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            fixedCount++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] Emission switched on for " + fixedCount + " materials");
    }
}

// The game's colour palette (shared by all builder files)
public static class Palette
{
    public static readonly Color Cyan = new Color(0.13f, 0.9f, 1f);
    public static readonly Color Magenta = new Color(1f, 0.25f, 0.85f);
    public static readonly Color Purple = new Color(0.6f, 0.35f, 1f);
    public static readonly Color Red = new Color(1f, 0.2f, 0.35f);
    public static readonly Color Orange = new Color(1f, 0.55f, 0.1f);
    public static readonly Color Yellow = new Color(1f, 0.8f, 0.2f);
    public static readonly Color Green = new Color(0.25f, 1f, 0.55f);
    public static readonly Color Pink = new Color(1f, 0.35f, 0.55f);
    public static readonly Color White = Color.white;
    public static readonly Color Ink = new Color(0.03f, 0.04f, 0.1f);
    public static readonly Color Panel = new Color(0.05f, 0.065f, 0.14f, 0.92f);
    public static readonly Color PanelLight = new Color(0.1f, 0.13f, 0.26f, 1f);
    public static readonly Color Muted = new Color(1f, 1f, 1f, 0.6f);
}
