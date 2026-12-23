using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Bomberman.Engine;

public class BoardView : MonoBehaviour
{
    [Header("Tilemaps")]
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private Tilemap wallsTilemap;

    [Header("Tile Sprites")]
    [SerializeField] private Sprite groundSprite;
    [SerializeField] private Sprite solidWallSprite;
    [SerializeField] private Sprite destructibleWallSprite;
    [SerializeField] private Sprite outerBorderSprite;
    [SerializeField] private TileBase outerBorderTile;

    [Header("Playable Area Bounds")]
    [SerializeField] private int areaWidth = 19;
    [SerializeField] private int areaHeight = 15;
    [SerializeField] private Vector2Int areaTopLeftCell = Vector2Int.zero;
    [SerializeField] private bool hideOuterOutline = true;

    public int AreaWidth => areaWidth;
    public int AreaHeight => areaHeight;

    [Header("Entity Prefabs")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private GameObject powerUpPrefab;

    [Header("Visual Settings")]
    [SerializeField] private float playerLerpSpeed = 16f;
    [SerializeField] private Color[] playerColors =
    {
        Color.white,
        new Color(0.35f, 0.75f, 1f, 1f),
        new Color(1f, 0.4f, 0.4f, 1f),
        new Color(0.5f, 1f, 0.5f, 1f)
    };

    private Tile _groundTile;
    private Tile _solidWallTile;
    private Tile _destructibleWallTile;
    private TileBase _outerBorderTile;

    private int _offsetX;
    private int _offsetY;

    private readonly Dictionary<int, GameObject> _playerObjects = new Dictionary<int, GameObject>();
    private readonly Dictionary<int, Vector3> _playerTargets = new Dictionary<int, Vector3>();
    private readonly Dictionary<(int x, int y), GameObject> _bombObjects = new Dictionary<(int x, int y), GameObject>();
    private readonly Dictionary<(int x, int y), GameObject> _powerUpObjects = new Dictionary<(int x, int y), GameObject>();
    private readonly Dictionary<Explosion, List<GameObject>> _explosionObjects = new Dictionary<Explosion, List<GameObject>>();

    private void Awake()
    {
        // Creating runtime tiles so no need to create separate assets
        _groundTile = CreateRuntimeTile(groundSprite, Color.white);
        _solidWallTile = CreateRuntimeTile(solidWallSprite, Color.white);
        _destructibleWallTile = CreateRuntimeTile(destructibleWallSprite, Color.white);
        // Fallback to solid wall if no outer border tile/sprite is set
        _outerBorderTile = outerBorderTile != null
            ? outerBorderTile
            : CreateRuntimeTile(outerBorderSprite != null ? outerBorderSprite : solidWallSprite, Color.white);
    }

    private void Update()
    {
        // Lerp players toward their target tile
        foreach (var pair in _playerObjects)
        {
            if (pair.Value == null) continue;
            if (!_playerTargets.TryGetValue(pair.Key, out var target)) continue;

            pair.Value.transform.position = Vector3.Lerp(
                pair.Value.transform.position,
                target,
                Time.deltaTime * playerLerpSpeed
            );
        }
    }

    // Engine uses (0,0) top-left with +Y down; Unity Tilemap uses +Y up
    public Vector3Int ToCell(int x, int y) =>
        new Vector3Int(areaTopLeftCell.x + _offsetX + x, areaTopLeftCell.y - (_offsetY + y), 0);

    public Vector3 ToWorld(int x, int y) => wallsTilemap.GetCellCenterWorld(ToCell(x, y));

    // Problem solved: Using Bomberman.Engine.Grid to avoid clashing with «UnityEngine.Grid»
    public void RenderGrid(Bomberman.Engine.Grid grid)
    {
        floorTilemap.ClearAllTiles();
        wallsTilemap.ClearAllTiles();

        // Center the grid inside the area
        _offsetX = Mathf.Max(0, (areaWidth - grid.Width) / 2);
        _offsetY = Mathf.Max(0, (areaHeight - grid.Height) / 2);

        int totalW = Mathf.Max(areaWidth, grid.Width);
        int totalH = Mathf.Max(areaHeight, grid.Height);
        // 1-tile padding ring stops the RuleTile from drawing an outline on the outside edge
        int pad = hideOuterOutline ? 1 : 0;

        for (int ax = -pad; ax < totalW + pad; ax++)
        {
            for (int ay = -pad; ay < totalH + pad; ay++)
            {
                Vector3Int cell = new Vector3Int(areaTopLeftCell.x + ax, areaTopLeftCell.y - ay, 0);
                bool isPaddingRing = ax < 0 || ax >= totalW || ay < 0 || ay >= totalH;

                if (isPaddingRing)
                {
                    wallsTilemap.SetTile(cell, _outerBorderTile);
                    continue;
                }

                floorTilemap.SetTile(cell, _groundTile);

                int gx = ax - _offsetX;
                int gy = ay - _offsetY;
                bool insideBoard = gx >= 0 && gx < grid.Width && gy >= 0 && gy < grid.Height;

                if (!insideBoard)
                {
                    wallsTilemap.SetTile(cell, _outerBorderTile);
                    continue;
                }

                bool isBoardBorder = gx == 0 || gx == grid.Width - 1 || gy == 0 || gy == grid.Height - 1;

                TileType tileType = grid.GetTile(gx, gy);
                if (tileType == TileType.SolidWall)
                {
                    wallsTilemap.SetTile(cell, isBoardBorder ? _outerBorderTile : _solidWallTile);
                }
                else if (tileType == TileType.DestructibleWall)
                {
                    wallsTilemap.SetTile(cell, _destructibleWallTile);
                }
            }
        }

        // Hide the padding ring once all tiles are placed
        if (hideOuterOutline)
        {
            for (int ax = -1; ax <= totalW; ax++)
            {
                HidePaddingCell(new Vector3Int(areaTopLeftCell.x + ax, areaTopLeftCell.y + 1, 0));
                HidePaddingCell(new Vector3Int(areaTopLeftCell.x + ax, areaTopLeftCell.y - totalH, 0));
            }
            for (int ay = 0; ay < totalH; ay++)
            {
                HidePaddingCell(new Vector3Int(areaTopLeftCell.x - 1, areaTopLeftCell.y - ay, 0));
                HidePaddingCell(new Vector3Int(areaTopLeftCell.x + totalW, areaTopLeftCell.y - ay, 0));
            }
        }
    }

    private void HidePaddingCell(Vector3Int cell)
    {
        wallsTilemap.SetTileFlags(cell, TileFlags.None);
        wallsTilemap.SetColor(cell, Color.clear);
    }

    public void ClearWall(int x, int y)
    {
        wallsTilemap.SetTile(ToCell(x, y), null);
    }

    // Players
    public void SpawnPlayer(int playerIndex, int x, int y)
    {
        Vector3 worldPos = ToWorld(x, y);
        GameObject obj = Instantiate(playerPrefab, worldPos, Quaternion.identity, transform);
        obj.name = $"Player_{playerIndex + 1}";

        var sr = obj.GetComponent<SpriteRenderer>();
        if (sr != null && playerColors.Length > 0)
        {
            //sr.color = playerColors[playerIndex % playerColors.Length];
        }

        _playerObjects[playerIndex] = obj;
        _playerTargets[playerIndex] = worldPos;
    }

    public void UpdatePlayerPosition(int playerIndex, int x, int y)
    {
        _playerTargets[playerIndex] = ToWorld(x, y);
    }

    public void RemovePlayer(int playerIndex)
    {
        if (_playerObjects.TryGetValue(playerIndex, out var obj))
        {
            if (obj != null) Destroy(obj);
            _playerObjects.Remove(playerIndex);
        }
        _playerTargets.Remove(playerIndex);
    }

    // Bombs
    public void SpawnBomb(int x, int y)
    {
        var key = (x, y);
        if (_bombObjects.ContainsKey(key)) return;

        GameObject obj = Instantiate(bombPrefab, ToWorld(x, y), Quaternion.identity, transform);
        obj.name = $"Bomb_{x}_{y}";
        _bombObjects[key] = obj;

        // Should add a color tint too
    }

    public void RemoveBomb(int x, int y)
    {
        var key = (x, y);
        if (_bombObjects.TryGetValue(key, out var obj))
        {
            if (obj != null) Destroy(obj);
            _bombObjects.Remove(key);
        }
    }

    // Explosions
    public void SpawnExplosion(Explosion explosion)
    {
        if (explosion == null || _explosionObjects.ContainsKey(explosion)) return;

        var flames = new List<GameObject>(explosion.Cells.Count);
        foreach (var (x, y) in explosion.Cells)
        {
            GameObject flame = Instantiate(explosionPrefab, ToWorld(x, y), Quaternion.identity, transform);
            flame.name = $"Flame_{x}_{y}";
            flames.Add(flame);
        }

        _explosionObjects[explosion] = flames;
    }

    public void RemoveExplosion(Explosion explosion)
    {
        if (explosion == null) return;
        if (!_explosionObjects.TryGetValue(explosion, out var flames)) return;

        foreach (var flame in flames)
        {
            if (flame != null) Destroy(flame);
        }

        _explosionObjects.Remove(explosion);
    }

    // Power-ups
    public void SpawnPowerUp(int x, int y, PowerType type)
    {
        var key = (x, y);
        if (_powerUpObjects.ContainsKey(key)) return;

        GameObject obj = Instantiate(powerUpPrefab, ToWorld(x, y), Quaternion.identity, transform);
        obj.name = $"PowerUp_{type}_{x}_{y}";

        var sr = obj.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = GetPowerUpColor(type);
        }

        _powerUpObjects[key] = obj;
    }

    public void RemovePowerUp(int x, int y)
    {
        var key = (x, y);
        if (_powerUpObjects.TryGetValue(key, out var obj))
        {
            if (obj != null) Destroy(obj);
            _powerUpObjects.Remove(key);
        }
    }

    public void ClearAllEntities()
    {
        foreach (var obj in _playerObjects.Values) if (obj != null) Destroy(obj);
        foreach (var obj in _bombObjects.Values) if (obj != null) Destroy(obj);
        foreach (var obj in _powerUpObjects.Values) if (obj != null) Destroy(obj);
        foreach (var list in _explosionObjects.Values)
        {
            foreach (var obj in list) if (obj != null) Destroy(obj);
        }

        _playerObjects.Clear();
        _playerTargets.Clear();
        _bombObjects.Clear();
        _powerUpObjects.Clear();
        _explosionObjects.Clear();
    }

    private static Tile CreateRuntimeTile(Sprite sprite, Color color)
    {
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.color = color;
        return tile;
    }

    // Temporary Colors
    private static Color GetPowerUpColor(PowerType type)
    {
        return type switch
        {
            PowerType.MoreBomb => new Color(0.2f, 0.2f, 0.2f, 1f),
            PowerType.MoreRange => new Color(1f, 0.35f, 0.1f, 1f),
            PowerType.Speed => new Color(0.2f, 0.85f, 1f, 1f),
            PowerType.Remote => new Color(1f, 0.2f, 0.6f, 1f),
            PowerType.NoClip => new Color(0.75f, 0.45f, 1f, 1f),
            PowerType.BombNoClip => new Color(0.4f, 0.9f, 0.4f, 1f),
            PowerType.BlastNoClip => new Color(1f, 0.65f, 0.2f, 1f),
            PowerType.Invincible => new Color(1f, 0.95f, 0.25f, 1f),
            _ => Color.white
        };
    }
}
