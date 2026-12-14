using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One card on the level select screen: number, name, difficulty, stars,
// best score, and a lock when the level has not been unlocked yet.
public class LevelSelectCard : MonoBehaviour
{
    public Button button;
    public TMP_Text numberText;
    public TMP_Text nameText;
    public TMP_Text difficultyText;
    public TMP_Text descriptionText;
    public TMP_Text bestText;
    public Image[] stars;
    public Image accentBar;
    public GameObject lockOverlay;
    public Color starOnColor = new Color(1f, 0.82f, 0.25f);
    public Color starOffColor = new Color(1f, 1f, 1f, 0.15f);

    public void Setup(int index, LevelData level, bool unlocked, int starCount, int bestScore)
    {
        numberText.text = (index + 1).ToString("00");
        nameText.text = level.levelName.ToUpper();
        difficultyText.text = level.difficultyLabel;
        difficultyText.color = level.accentColor;
        descriptionText.text = unlocked ? level.description : "Clear the previous level to unlock";
        accentBar.color = level.accentColor;
        bestText.text = bestScore > 0 ? "BEST " + bestScore.ToString("N0") : (unlocked ? "NOT PLAYED" : "");

        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].color = i < starCount ? starOnColor : starOffColor;
            stars[i].enabled = unlocked;   // a locked card shows a padlock instead
        }

        lockOverlay.SetActive(!unlocked);
        button.interactable = unlocked;
    }
}
