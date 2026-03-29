using UnityEngine;

public class GhostController : MonoBehaviour
{
    public static GhostController Instance;

    public Vector2Int Position { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    public void SpawnGhost()
    {
        int x = Random.Range(0, GridManager.Width);
        int y = Random.Range(0, GridManager.Height);
        Position = new Vector2Int(x, y);
    }

    public void MoveGhost()
    {
        var candidates = new System.Collections.Generic.List<Vector2Int>();

        candidates.Add(Position);

        Vector2Int[] dirs = {
            Vector2Int.up, Vector2Int.down,
            Vector2Int.left, Vector2Int.right
        };

        foreach (var d in dirs)
        {
            Vector2Int next = Position + d;
            if (GridManager.InBounds(next.x, next.y))
                candidates.Add(next);
        }

        Position = candidates[Random.Range(0, candidates.Count)];
    }

    public string GetSensorReading(Vector2Int probeCell)
    {
        int dist = Mathf.Abs(Position.x - probeCell.x)
                 + Mathf.Abs(Position.y - probeCell.y);

        float roll = Random.value;

        if (dist <= 1)
        {
            if (roll < 0.75f) return "RED";
            if (roll < 0.90f) return "ORANGE";
            return "GREEN";
        }
        else if (dist <= 3)
        {
            if (roll < 0.65f) return "ORANGE";
            if (roll < 0.85f) return "RED";
            return "GREEN";
        }
        else
        {
            if (roll < 0.75f) return "GREEN";
            if (roll < 0.90f) return "ORANGE";
            return "RED";
        }
    }

    public static float EmissionProbability(string emission, Vector2Int ghostCell, Vector2Int probeCell)
    {
        int dist = Mathf.Abs(ghostCell.x - probeCell.x)
                 + Mathf.Abs(ghostCell.y - probeCell.y);

        if (dist <= 1)
        {
            if (emission == "RED") return 0.75f;
            if (emission == "ORANGE") return 0.15f;
            return 0.10f;
        }
        else if (dist <= 3)
        {
            if (emission == "ORANGE") return 0.65f;
            if (emission == "RED") return 0.20f;
            return 0.15f;
        }
        else
        {
            if (emission == "GREEN") return 0.75f;
            if (emission == "ORANGE") return 0.15f;
            return 0.10f;
        }
    }
}