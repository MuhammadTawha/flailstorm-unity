using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;

// Checks that the project is set up the way the game needs it:
// scenes in Build Settings, level data, prefabs and their components,
// input actions, animations and audio.
public class ProjectSetupTests
{
    [Test]
    public void BuildSettings_ContainTheThreeScenesInOrder()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        CollectionAssert.AreEqual(new[]
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Gameplay.unity",
            "Assets/Scenes/GameOver.unity"
        }, scenes);
    }

    [Test]
    public void FourLevels_GetHarderOneAfterAnother()
    {
        string[] names = { "Level1_Awakening", "Level2_Overload", "Level3_Meltdown", "Level4_CoreWarden" };
        LevelData previous = null;
        foreach (string n in names)
        {
            LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/Levels/" + n + ".asset");
            Assert.IsNotNull(level, n + " is missing");
            Assert.Greater(level.enemyTypes.Length, 0);
            if (previous != null)
            {
                Assert.GreaterOrEqual(level.enemySpeedMultiplier, previous.enemySpeedMultiplier, n + " should not be slower");
                Assert.LessOrEqual(level.spawnInterval, previous.spawnInterval + 0.06f, n + " should not spawn slower");
            }
            previous = level;
        }
        Assert.IsTrue(previous.bossFight, "the last level is the boss fight");
    }

    [Test]
    public void PlayerPrefab_HasControllerBallAndChainJoint()
    {
        GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        PlayerController controller = player.GetComponentInChildren<PlayerController>();
        FlailBall ball = player.GetComponentInChildren<FlailBall>();
        Assert.IsNotNull(controller);
        Assert.IsNotNull(ball);
        Assert.IsNotNull(controller.controls, "input actions must be assigned");

        ConfigurableJoint joint = ball.GetComponent<ConfigurableJoint>();
        Assert.IsNotNull(joint, "the chain is a ConfigurableJoint");
        Assert.AreEqual(controller.GetComponent<Rigidbody>(), joint.connectedBody);
        Assert.AreEqual(ConfigurableJointMotion.Limited, joint.xMotion);
        Assert.IsFalse(ball.GetComponent<Rigidbody>().isKinematic);
    }

    [TestCase("Enemy_Chaser")]
    [TestCase("Enemy_Shooter")]
    [TestCase("Enemy_Splitter")]
    [TestCase("Enemy_Bomber")]
    [TestCase("Enemy_Brute")]
    [TestCase("Enemy_Mini")]
    public void EnemyPrefabs_HavePhysicsAndAnimator(string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + name + ".prefab");
        Assert.IsNotNull(prefab);
        Assert.IsNotNull(prefab.GetComponent<Enemy>());
        Assert.IsNotNull(prefab.GetComponent<Rigidbody>());
        Assert.IsNotNull(prefab.GetComponent<Collider>());
        Assert.IsFalse(prefab.GetComponent<Collider>().isTrigger, "enemies must physically collide with the ball");
        Animator animator = prefab.GetComponentInChildren<Animator>();
        Assert.IsNotNull(animator);
        Assert.IsNotNull(animator.runtimeAnimatorController);
        Assert.IsNotNull(prefab.GetComponent<Enemy>().deathEffect);
    }

    [TestCase("Pickup_Shard")]
    [TestCase("Pickup_Heart")]
    [TestCase("PowerUp_MegaBall")]
    [TestCase("PowerUp_Shield")]
    [TestCase("PowerUp_Magnet")]
    public void PickupPrefabs_UseTriggerColliders(string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + name + ".prefab");
        Assert.IsNotNull(prefab.GetComponent<Pickup>());
        Assert.IsTrue(prefab.GetComponent<Collider>().isTrigger);
    }

    [Test]
    public void BossPrefab_HasFourShieldPlatesAndACore()
    {
        BossController boss = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Boss_CoreWarden.prefab").GetComponent<BossController>();
        Assert.AreEqual(4, boss.shieldPlates.Length);
        Assert.AreEqual(1, boss.GetComponentsInChildren<BossPart>().Count(p => p.isCore));
    }

    [Test]
    public void InputActions_HaveMoveDashAndPause()
    {
        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Input/FlailstormControls.inputactions");
        Assert.IsNotNull(actions.FindAction("Player/Move"));
        Assert.IsNotNull(actions.FindAction("Player/Dash"));
        Assert.IsNotNull(actions.FindAction("Player/Pause"));
        // keyboard and gamepad bindings for movement
        var bindings = actions.FindAction("Player/Move").bindings.Select(b => b.path).ToArray();
        Assert.IsTrue(bindings.Any(p => p.Contains("<Keyboard>/w")));
        Assert.IsTrue(bindings.Any(p => p.Contains("<Gamepad>/leftStick")));
    }

    [TestCase("Player", "Idle", "Hurt", "Dash")]
    [TestCase("Enemy", "Spawn", "Idle", "Hit")]
    [TestCase("Boss", "Idle", "Enraged", "Hit")]
    public void AnimatorControllers_HaveTheirStates(string controller, string a, string b, string c)
    {
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/" + controller + ".controller");
        string[] states = ctrl.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
        CollectionAssert.IsSubsetOf(new[] { a, b, c }, states);
    }

    [Test]
    public void LitMaterials_KeepTheirNeonGlow()
    {
        // URP removes the emission keyword from materials that are not marked as emissive,
        // which makes the neon objects render dark. Every Lit material here must glow.
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m.shader.name != "Universal Render Pipeline/Lit") continue;
            Assert.IsTrue(m.IsKeywordEnabled("_EMISSION"), path + " has emission switched off");
            Assert.AreNotEqual(0, (int)(m.globalIlluminationFlags & MaterialGlobalIlluminationFlags.AnyEmissive), path + " is not marked as emissive");
        }
    }

    [Test]
    public void AudioManager_HasEverySoundAndMusic()
    {
        AudioManager am = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AudioManager.prefab").GetComponent<AudioManager>();
        int expected = System.Enum.GetValues(typeof(Sfx)).Length;
        Assert.AreEqual(expected, am.sfxClips.Length);
        Assert.IsTrue(am.sfxClips.All(c => c != null), "every Sfx needs a clip");
        Assert.IsNotNull(am.menuMusic);
        Assert.IsNotNull(am.gameMusic);
        Assert.IsNotNull(am.bossMusic);
    }
}
