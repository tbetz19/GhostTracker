using System.Collections;
using UnityEngine;

public class GhostReveal : MonoBehaviour
{
    public static GhostReveal Instance;

    void Awake() => Instance = this;

    public void Reveal(Vector2Int truePos, Vector2Int guessPos, bool hit)
    {
        StartCoroutine(RevealSequence(truePos, guessPos, hit));
    }

    IEnumerator RevealSequence(Vector2Int truePos, Vector2Int guessPos, bool hit)
    {
        var trueSR = GridManager.Instance.CellObjects[truePos.x, truePos.y].GetComponent<SpriteRenderer>();
        var guessSR = GridManager.Instance.CellObjects[guessPos.x, guessPos.y].GetComponent<SpriteRenderer>();

        Color trueColor = hit ? new Color(1f, 1f, 1f) : new Color(0.95f, 0.30f, 0.30f);
        Color guessColor = hit ? new Color(1f, 1f, 1f) : new Color(0.95f, 0.75f, 0.10f);

        float elapsed = 0f;
        float duration = 2.0f;

        while (elapsed < duration)
        {
            float pulse = 0.6f + 0.4f * Mathf.Sin(elapsed * Mathf.PI * 4f);
            trueSR.color = trueColor * pulse;
            if (!hit) guessSR.color = guessColor * pulse;
            elapsed += Time.deltaTime;
            yield return null;
        }

        trueSR.color = trueColor;
        if (!hit) guessSR.color = guessColor;
    }
}