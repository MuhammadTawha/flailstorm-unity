using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Settings panel (used in the main menu and the pause menu):
// music volume, effects volume, fullscreen and screen shake.
// Changes apply instantly and are saved to the save file.
public class SettingsMenu : MonoBehaviour
{
    public GameObject panel;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Toggle fullscreenToggle;
    public Toggle shakeToggle;
    public TMP_Text musicValue;
    public TMP_Text sfxValue;
    public Button backButton;

    GameObject returnPanel;   // the panel to show again when settings close

    public bool IsOpen { get { return panel != null && panel.activeSelf; } }

    public void Open(GameObject from)
    {
        returnPanel = from;
        if (returnPanel != null) returnPanel.SetActive(false);
        panel.SetActive(true);

        // Show the saved values without triggering the change events
        SaveData d = SaveSystem.Data;
        musicSlider.SetValueWithoutNotify(d.musicVolume);
        sfxSlider.SetValueWithoutNotify(d.sfxVolume);
        fullscreenToggle.SetIsOnWithoutNotify(d.fullscreen);
        shakeToggle.SetIsOnWithoutNotify(d.screenShake);
        UpdateLabels();

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
    }

    public void Close()
    {
        SaveSystem.Save();
        panel.SetActive(false);
        if (returnPanel != null)
        {
            returnPanel.SetActive(true);
            Button first = returnPanel.GetComponentInChildren<Button>();
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }

    public void OnMusicChanged(float value)
    {
        SaveSystem.Data.musicVolume = value;
        if (AudioManager.Instance != null) AudioManager.Instance.ApplyVolumes();
        UpdateLabels();
    }

    public void OnSfxChanged(float value)
    {
        SaveSystem.Data.sfxVolume = value;
        UpdateLabels();
        AudioManager.Play(Sfx.Shard, 0.8f);   // preview the new volume
    }

    public void OnFullscreenChanged(bool value)
    {
        SaveSystem.Data.fullscreen = value;
        ApplySavedDisplaySettings();
        AudioManager.Play(Sfx.UIClick);
    }

    public void OnShakeChanged(bool value)
    {
        SaveSystem.Data.screenShake = value;
        if (value) CameraRig.Shake(0.4f);
        AudioManager.Play(Sfx.UIClick);
    }

    void UpdateLabels()
    {
        musicValue.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";
        sfxValue.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";
    }

    // Applies the saved fullscreen setting (called once when the game starts)
    public static void ApplySavedDisplaySettings()
    {
        if (Application.isEditor) return;
        if (SaveSystem.Data.fullscreen)
        {
            Resolution r = Screen.currentResolution;
            Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
        }
        else
        {
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }
    }
}
