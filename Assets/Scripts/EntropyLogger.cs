using UnityEngine;
using System.Collections.Generic;

public class EntropyLogger : MonoBehaviour
{
    public static EntropyLogger Instance;

    List<float> _log = new List<float>();
    int _game = 1;

    void Awake() => Instance = this;

    public void Record(int turn, float entropy)
    {
        _log.Add(entropy);
        Debug.Log($"[Game {_game}] Turn {turn} — Entropy: {entropy:F3} bits");
    }

    public void PrintSummary()
    {
        if (_log.Count == 0) return;

        float start = _log[0];
        float end = _log[_log.Count - 1];
        float drop = start - end;

        Debug.Log($"[Game {_game}] Summary — Start: {start:F3} | End: {end:F3} | Reduction: {drop:F3} bits over {_log.Count} turns");

        _log.Clear();
        _game++;
    }
}