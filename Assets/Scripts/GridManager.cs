using UnityEngine;

[DefaultExecutionOrder(-100)]
public class GridManager : MonoBehaviour
{
    public static GridManager Instance;
    public static int Width = 5;
    public static int Height = 5;
    public static float CellSize = 1.2f;

    [Header("Prefabs")]
    public GameObject cellTilePrefab;
    public GameObject wallBorderPrefab;

    [Header("Cell Colors")]
    public Color cellColorA = new Color(0.07f, 0.07f, 0.14f);
    public Color cellColorB = new Color(0.09f, 0.09f, 0.18f);

    public GameObject[,] CellObjects { get; private set; }

    void Awake()
    {
        Instance = this;
        SetupCamera();
        SpawnGrid();
        SpawnWalls();
    }

    void SetupCamera()
    {
        Camera cam = Camera.main;
        float cx = (Width * CellSize) / 2f - CellSize / 2f;
        float cy = (Height * CellSize) / 2f - CellSize / 2f;
        cam.transform.position = new Vector3(cx, cy, -10f);
        cam.orthographic = true;
        cam.orthographicSize = (Height * CellSize) / 2f + 2.5f;
        cam.backgroundColor = new Color(0.06f, 0.06f, 0.10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
    }

    void SpawnGrid()
    {
        CellObjects = new GameObject[Width, Height];
        GameObject folder = new GameObject("Grid Tiles");
        folder.transform.SetParent(transform);

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                Vector3 pos = GridToWorld(x, y);
                GameObject tile = Instantiate(cellTilePrefab, pos, Quaternion.identity, folder.transform);
                tile.name = $"Tile_{x}_{y}";
                Color c = (x + y) % 2 == 0 ? cellColorA : cellColorB;
                tile.GetComponent<SpriteRenderer>().color = c;
                CellObjects[x, y] = tile;
            }
        }
    }

    void SpawnWalls()
    {
        GameObject folder = new GameObject("Walls");
        folder.transform.SetParent(transform);

        float t = 0.15f;
        float gw = Width * CellSize;
        float gh = Height * CellSize;
        float cx = (Width - 1) * CellSize / 2f;
        float cy = (Height - 1) * CellSize / 2f;

        SpawnWall(folder, new Vector3(cx, -CellSize / 2f - t / 2f, 0), new Vector3(gw + t * 2, t, 1));
        SpawnWall(folder, new Vector3(cx, gh - CellSize / 2f + t / 2f, 0), new Vector3(gw + t * 2, t, 1));
        SpawnWall(folder, new Vector3(-CellSize / 2f - t / 2f, cy, 0), new Vector3(t, gh, 1));
        SpawnWall(folder, new Vector3(gw - CellSize / 2f + t / 2f, cy, 0), new Vector3(t, gh, 1));
    }

    void SpawnWall(GameObject parent, Vector3 pos, Vector3 scale)
    {
        GameObject w = Instantiate(wallBorderPrefab, pos, Quaternion.identity, parent.transform);
        w.name = "Wall";
        w.transform.localScale = scale;
    }

    public static Vector3 GridToWorld(int x, int y)
        => new Vector3(x * CellSize, y * CellSize, 0f);

    public static bool InBounds(int x, int y)
        => x >= 0 && x < Width && y >= 0 && y < Height;
}