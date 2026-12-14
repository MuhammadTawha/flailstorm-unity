using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Creates the animation clips and Animator Controllers:
//   Player   - Idle (hover bob), Hurt and Dash (triggers)
//   Enemy    - Spawn (pop in) -> Idle (pulse), Hit (trigger squash)
//   Boss     - Idle, Enraged (bool), Hit (trigger)
//   Pickup   - Float (bob and spin)
//   Title    - menu title pulse
//   Panel    - UI panels pop in when opened
//   Banner   - big centre message (wave start, level clear...)
//   Countdown- 3, 2, 1, GO!
public static partial class FlailstormBuilder
{
    static AnimatorController playerAnimator, enemyAnimator, bossAnimator, pickupAnimator,
        titleAnimator, panelAnimator, bannerAnimator, countdownAnimator;

    static void CreateAnimations()
    {
        // ---- Player
        AnimationClip pIdle = Clip("Player_Idle", true,
            Curve(typeof(Transform), "m_LocalPosition.y", 0f, 0f, 0.8f, 0.12f, 1.6f, 0f));
        AnimationClip pHurt = Clip("Player_Hurt", false,
            Scale3(typeof(Transform), new[] { 0f, 0.08f, 0.25f }, new[] { 1f, 1.35f, 1f }, new[] { 1f, 0.7f, 1f }));
        AnimationClip pDash = Clip("Player_Dash", false,
            Scale3(typeof(Transform), new[] { 0f, 0.06f, 0.22f }, new[] { 1f, 0.75f, 1f }, new[] { 1f, 0.75f, 1f }, new[] { 1f, 1.4f, 1f }));
        playerAnimator = Controller("Player", pIdle, ("Hurt", pHurt), ("Dash", pDash));

        // ---- Enemy
        AnimationClip eSpawn = Clip("Enemy_Spawn", false,
            Uniform(typeof(Transform), new[] { 0f, 0.22f, 0.35f }, new[] { 0f, 1.25f, 1f }));
        AnimationClip eIdle = Clip("Enemy_Idle", true,
            Uniform(typeof(Transform), new[] { 0f, 0.6f, 1.2f }, new[] { 1f, 1.07f, 1f }));
        AnimationClip eHit = Clip("Enemy_Hit", false,
            Scale3(typeof(Transform), new[] { 0f, 0.06f, 0.2f }, new[] { 1.35f, 1.1f, 1f }, new[] { 0.7f, 0.9f, 1f }, new[] { 1.35f, 1.1f, 1f }));
        enemyAnimator = CreateEnemyController(eSpawn, eIdle, eHit);

        // ---- Boss
        AnimationClip bIdle = Clip("Boss_Idle", true,
            Uniform(typeof(Transform), new[] { 0f, 1f, 2f }, new[] { 1f, 1.04f, 1f }));
        AnimationClip bRage = Clip("Boss_Enraged", true,
            Uniform(typeof(Transform), new[] { 0f, 0.2f, 0.4f }, new[] { 1f, 1.1f, 1f }));
        AnimationClip bHit = Clip("Boss_Hit", false,
            Uniform(typeof(Transform), new[] { 0f, 0.05f, 0.2f }, new[] { 1f, 1.1f, 1f }));
        bossAnimator = CreateBossController(bIdle, bRage, bHit);

        // ---- Pickup
        AnimationClip float1 = Clip("Pickup_Float", true,
            Curve(typeof(Transform), "m_LocalPosition.y", 0f, 0f, 1f, 0.3f, 2f, 0f),
            Curve(typeof(Transform), "localEulerAnglesRaw.y", 0f, 0f, 2f, 360f));
        pickupAnimator = Controller("Pickup", float1);

        // ---- UI
        AnimationClip title = Clip("UI_TitlePulse", true,
            Uniform(typeof(RectTransform), new[] { 0f, 1.5f, 3f }, new[] { 1f, 1.025f, 1f }));
        titleAnimator = Controller("Title", title);

        AnimationClip panel = Clip("UI_PanelShow", false,
            Uniform(typeof(RectTransform), new[] { 0f, 0.18f, 0.3f }, new[] { 0.92f, 1.015f, 1f }),
            Curve(typeof(CanvasGroup), "m_Alpha", 0f, 0f, 0.2f, 1f));
        panelAnimator = Controller("Panel", panel);

        AnimationClip bannerHidden = Clip("UI_BannerHidden", false,
            Curve(typeof(CanvasGroup), "m_Alpha", 0f, 0f, 0.1f, 0f));
        AnimationClip bannerShow = Clip("UI_BannerShow", false,
            Curve(typeof(CanvasGroup), "m_Alpha", 0f, 0f, 0.15f, 1f, 1.7f, 1f, 2.1f, 0f),
            Uniform(typeof(RectTransform), new[] { 0f, 0.18f, 0.35f, 2.1f }, new[] { 1.35f, 0.97f, 1f, 1.04f }));
        bannerAnimator = HiddenThenShow("Banner", bannerHidden, "BannerShow", bannerShow);

        AnimationClip cdHidden = Clip("UI_CountdownHidden", false,
            Curve(typeof(CanvasGroup), "m_Alpha", 0f, 0f, 0.1f, 0f));
        AnimationClip cdPop = Clip("UI_CountdownPop", false,
            Curve(typeof(CanvasGroup), "m_Alpha", 0f, 1f, 0.45f, 1f, 0.65f, 0f),
            Uniform(typeof(RectTransform), new[] { 0f, 0.15f, 0.65f }, new[] { 1.8f, 1f, 0.85f }));
        countdownAnimator = HiddenThenShow("Countdown", cdHidden, "CountdownPop", cdPop);
    }

    // ------------------------------------------------------------------ helpers
    struct CurveData
    {
        public System.Type type;
        public string property;
        public AnimationCurve curve;
    }

    // Curve from (time, value) pairs
    static CurveData[] Curve(System.Type type, string property, params float[] timeValue)
    {
        Keyframe[] keys = new Keyframe[timeValue.Length / 2];
        for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(timeValue[i * 2], timeValue[i * 2 + 1]);
        AnimationCurve c = new AnimationCurve(keys);
        for (int i = 0; i < keys.Length; i++) c.SmoothTangents(i, 0f);
        return new[] { new CurveData { type = type, property = property, curve = c } };
    }

    // The same scale on x, y and z
    static CurveData[] Uniform(System.Type type, float[] times, float[] values)
    {
        return Scale3(type, times, values, values, values);
    }

    static CurveData[] Scale3(System.Type type, float[] times, float[] x, float[] y, float[] z = null)
    {
        if (z == null) z = x;
        return new[]
        {
            Make(type, "m_LocalScale.x", times, x)[0],
            Make(type, "m_LocalScale.y", times, y)[0],
            Make(type, "m_LocalScale.z", times, z)[0],
        };
    }

    static CurveData[] Make(System.Type type, string property, float[] times, float[] values)
    {
        float[] tv = new float[times.Length * 2];
        for (int i = 0; i < times.Length; i++) { tv[i * 2] = times[i]; tv[i * 2 + 1] = values[i]; }
        return Curve(type, property, tv);
    }

    static AnimationClip Clip(string name, bool loop, params CurveData[][] curves)
    {
        string path = AnimDir + "/Clips/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        AnimationClip clip = new AnimationClip { name = name };
        foreach (CurveData[] group in curves)
            foreach (CurveData c in group)
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", c.type, c.property), c.curve);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static AnimatorController NewController(string name)
    {
        string path = AnimDir + "/" + name + ".controller";
        AssetDatabase.DeleteAsset(path);
        return AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    // A looping default state plus optional trigger states that return to it
    static AnimatorController Controller(string name, AnimationClip main, params (string trigger, AnimationClip clip)[] triggers)
    {
        AnimatorController ctrl = NewController(name);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = sm.AddState(main.name.Replace(name + "_", ""));
        idle.motion = main;
        sm.defaultState = idle;

        foreach (var t in triggers)
        {
            ctrl.AddParameter(t.trigger, AnimatorControllerParameterType.Trigger);
            AnimatorState state = sm.AddState(t.trigger);
            state.motion = t.clip;
            AnimatorStateTransition into = sm.AddAnyStateTransition(state);
            into.AddCondition(AnimatorConditionMode.If, 0f, t.trigger);
            into.duration = 0f;
            into.canTransitionToSelf = true;
            AnimatorStateTransition back = state.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 1f;
            back.duration = 0.05f;
        }
        return ctrl;
    }

    static AnimatorController CreateEnemyController(AnimationClip spawn, AnimationClip idle, AnimationClip hit)
    {
        AnimatorController ctrl = NewController("Enemy");
        ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState sSpawn = sm.AddState("Spawn"); sSpawn.motion = spawn;
        AnimatorState sIdle = sm.AddState("Idle"); sIdle.motion = idle;
        AnimatorState sHit = sm.AddState("Hit"); sHit.motion = hit;
        sm.defaultState = sSpawn;

        AnimatorStateTransition spawnToIdle = sSpawn.AddTransition(sIdle);
        spawnToIdle.hasExitTime = true; spawnToIdle.exitTime = 1f; spawnToIdle.duration = 0f;

        AnimatorStateTransition toHit = sm.AddAnyStateTransition(sHit);
        toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
        toHit.duration = 0f; toHit.canTransitionToSelf = true;

        AnimatorStateTransition hitToIdle = sHit.AddTransition(sIdle);
        hitToIdle.hasExitTime = true; hitToIdle.exitTime = 1f; hitToIdle.duration = 0.05f;
        return ctrl;
    }

    static AnimatorController CreateBossController(AnimationClip idle, AnimationClip rage, AnimationClip hit)
    {
        AnimatorController ctrl = NewController("Boss");
        ctrl.AddParameter("Enraged", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState sIdle = sm.AddState("Idle"); sIdle.motion = idle;
        AnimatorState sRage = sm.AddState("Enraged"); sRage.motion = rage;
        AnimatorState sHit = sm.AddState("Hit"); sHit.motion = hit;
        sm.defaultState = sIdle;

        AnimatorStateTransition toRage = sIdle.AddTransition(sRage);
        toRage.AddCondition(AnimatorConditionMode.If, 0f, "Enraged");
        toRage.duration = 0.2f; toRage.hasExitTime = false;

        AnimatorStateTransition toHit = sIdle.AddTransition(sHit);
        toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
        toHit.duration = 0f; toHit.hasExitTime = false;

        AnimatorStateTransition hitBack = sHit.AddTransition(sIdle);
        hitBack.hasExitTime = true; hitBack.exitTime = 1f; hitBack.duration = 0.05f;
        return ctrl;
    }

    // Starts hidden; script calls animator.Play("<showState>") to show it again
    static AnimatorController HiddenThenShow(string name, AnimationClip hidden, string showState, AnimationClip show)
    {
        AnimatorController ctrl = NewController(name);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState h = sm.AddState("Hidden"); h.motion = hidden;
        AnimatorState s = sm.AddState(showState); s.motion = show;
        sm.defaultState = h;
        return ctrl;
    }

    // Adds an Animator using one of the controllers above
    static Animator AddAnimator(GameObject go, AnimatorController controller, bool unscaled = false)
    {
        Animator a = go.AddComponent<Animator>();
        a.runtimeAnimatorController = controller;
        a.updateMode = unscaled ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
        a.applyRootMotion = false;
        return a;
    }
}
