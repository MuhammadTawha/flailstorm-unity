using System.Collections;
using UnityEngine;

// The short interactive tutorial at the start of Level 1.
// Each step shows a prompt and waits until the player has actually done it,
// so the player learns by playing (in about 20-30 seconds).
public class TutorialGuide : MonoBehaviour
{
    public bool Finished { get; private set; }
    public int Step { get; private set; }

    public IEnumerator Run(PlayerController player, FlailBall ball, WaveSpawner spawner, HUD hud)
    {
        Finished = false;

        // Step 1: move
        Step = 1;
        hud.ShowPrompt("<b>MOVE</b>   <color=#22E6FF>W A S D</color>  /  <color=#22E6FF>ARROW KEYS</color>  /  <color=#22E6FF>LEFT STICK</color>");
        float startDistance = player.TotalDistanceMoved;
        yield return WaitUntilOrTimeout(() => player.TotalDistanceMoved - startDistance > 8f, 10f);
        AudioManager.Play(Sfx.Tick);

        // Step 2: spin the ball
        Step = 2;
        hud.ShowPrompt("Keep moving - your <b>WRECKING BALL</b> swings behind you. <color=#FF4FD8>Faster = harder hits!</color>");
        yield return WaitUntilOrTimeout(() => ball != null && ball.Speed > ball.heavyHitSpeed * 0.8f, 6f);
        yield return new WaitForSeconds(1f);
        AudioManager.Play(Sfx.Tick);

        // Step 3: smash a slow practice enemy
        Step = 3;
        hud.ShowPrompt("<b>SMASH</b> the enemy with your ball! <color=#FF4FD8>Don't let it touch your core.</color>");
        Vector3 spot = player.transform.position.z > 0f ? new Vector3(0f, 0.6f, -5f) : new Vector3(0f, 0.6f, 5f);
        Enemy dummy = spawner.SpawnEnemy(EnemyType.Chaser, spot);
        if (dummy != null)
        {
            dummy.moveSpeed *= 0.5f;
            dummy.contactDamage = 5;
        }
        while (dummy != null) yield return null;
        AudioManager.Play(Sfx.Tick);

        // Step 4: dash
        Step = 4;
        hud.ShowPrompt("<b>DASH</b>   <color=#22E6FF>SPACE</color>  /  <color=#22E6FF>SHIFT</color>  /  <color=#22E6FF>(A)</color>   - you can't be hurt while dashing!");
        int dashes = player.DashCount;
        yield return WaitUntilOrTimeout(() => player.DashCount > dashes, 8f);
        AudioManager.Play(Sfx.Tick);

        // Step 5: goal
        Step = 5;
        hud.ShowPrompt("Grab the <b>SHARDS</b> for points. Chain kills for a <color=#FFD23F>COMBO</color>!  Survive every wave to win.");
        yield return new WaitForSeconds(3.5f);

        hud.HidePrompt();
        Finished = true;
    }

    IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, float timeout)
    {
        float t = 0f;
        while (!condition() && t < timeout)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }
}
