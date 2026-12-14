using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Smooth fade-to-dark transition between scenes.
// Use SceneFader.LoadScene("Gameplay") instead of SceneManager.LoadScene.
// The fader creates itself the first time it is used and survives scene loads.
public class SceneFader : MonoBehaviour
{
    static SceneFader instance;

    public float fadeOutTime = 0.35f;
    public float fadeInTime = 0.5f;

    Image overlay;
    bool busy;

    public static bool IsBusy { get { return instance != null && instance.busy; } }

    public static void LoadScene(string sceneName)
    {
        if (instance == null) CreateInstance();
        if (instance.busy) return;
        instance.StartCoroutine(instance.FadeAndLoad(sceneName));
    }

    // Builds a full-screen dark image on its own canvas, drawn above everything
    static void CreateInstance()
    {
        GameObject go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SceneFader>();

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        go.AddComponent<CanvasScaler>();
        go.AddComponent<GraphicRaycaster>();

        GameObject image = new GameObject("Overlay");
        image.transform.SetParent(go.transform, false);
        instance.overlay = image.AddComponent<Image>();
        instance.overlay.color = new Color(0.02f, 0.02f, 0.06f, 0f);
        instance.overlay.raycastTarget = false;
        RectTransform rt = instance.overlay.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    IEnumerator FadeAndLoad(string sceneName)
    {
        busy = true;
        overlay.raycastTarget = true;   // block clicks during the fade

        yield return Fade(0f, 1f, fadeOutTime);

        Time.timeScale = 1f;
        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
        while (!load.isDone) yield return null;

        yield return Fade(1f, 0f, fadeInTime);

        overlay.raycastTarget = false;
        busy = false;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        Color c = overlay.color;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
            overlay.color = c;
            yield return null;
        }
        c.a = to;
        overlay.color = c;
    }
}
