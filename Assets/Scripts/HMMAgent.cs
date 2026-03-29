using UnityEngine;

public class HMMAgent : MonoBehaviour
{
    public static HMMAgent Instance;

    public float[,] Belief { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    public void InitializeBelief()
    {
        Belief = new float[GridManager.Width, GridManager.Height];
        float uniform = 1f / (GridManager.Width * GridManager.Height);

        for (int x = 0; x < GridManager.Width; x++)
            for (int y = 0; y < GridManager.Height; y++)
                Belief[x, y] = uniform;
    }

    public void UpdateBelief(string emission, Vector2Int probeCell)
    {
        Predict();
        Update(emission, probeCell);
    }

    void Predict()
    {
        float[,] predicted = new float[GridManager.Width, GridManager.Height];

        Vector2Int[] dirs = {
            Vector2Int.zero,
            Vector2Int.up, Vector2Int.down,
            Vector2Int.left, Vector2Int.right
        };

        for (int x = 0; x < GridManager.Width; x++)
        {
            for (int y = 0; y < GridManager.Height; y++)
            {
                int validMoves = 1; 
                foreach (var d in dirs)
                {
                    if (d == Vector2Int.zero) continue;
                    Vector2Int n = new Vector2Int(x, y) + d;
                    if (GridManager.InBounds(n.x, n.y)) validMoves++;
                }

                float transProb = 1f / validMoves;

                foreach (var d in dirs)
                {
                    Vector2Int next = new Vector2Int(x, y) + d;
                    if (d == Vector2Int.zero || GridManager.InBounds(next.x, next.y))
                    {
                        int nx = (d == Vector2Int.zero) ? x : next.x;
                        int ny = (d == Vector2Int.zero) ? y : next.y;
                        predicted[nx, ny] += transProb * Belief[x, y];
                    }
                }
            }
        }

        Belief = predicted;
    }

    void Update(string emission, Vector2Int probeCell)
    {
        float sum = 0f;

        for (int x = 0; x < GridManager.Width; x++)
        {
            for (int y = 0; y < GridManager.Height; y++)
            {
                float likelihood = GhostController.EmissionProbability(
                    emission, new Vector2Int(x, y), probeCell);

                Belief[x, y] *= likelihood;
                sum += Belief[x, y];
            }
        }

        if (sum > 0f)
        {
            for (int x = 0; x < GridManager.Width; x++)
                for (int y = 0; y < GridManager.Height; y++)
                    Belief[x, y] /= sum;
        }
        else
        {
            InitializeBelief();
        }
    }

    public Vector2Int GetBestGuess()
    {
        Vector2Int best = Vector2Int.zero;
        float max = -1f;

        for (int x = 0; x < GridManager.Width; x++)
        {
            for (int y = 0; y < GridManager.Height; y++)
            {
                if (Belief[x, y] > max)
                {
                    max = Belief[x, y];
                    best = new Vector2Int(x, y);
                }
            }
        }

        return best;
    }

    public float GetEntropy()
    {
        float entropy = 0f;

        for (int x = 0; x < GridManager.Width; x++)
        {
            for (int y = 0; y < GridManager.Height; y++)
            {
                float p = Belief[x, y];
                if (p > 0f)
                    entropy -= p * Mathf.Log(p, 2f);
            }
        }

        return entropy;
    }
}