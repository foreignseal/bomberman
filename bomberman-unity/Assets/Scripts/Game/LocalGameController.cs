using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Bomberman.Engine;

public class LocalGameController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private BoardView boardView;
    [SerializeField] private GameHUD gameHUD;
    [SerializeField] private MatchOverlayUI matchOverlay;
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Match Settings (Local)")]
    [SerializeField] private int minGridWidth = 7;
    [SerializeField] private int minGridHeight = 7;
    [SerializeField] private int gridWidth = 15;
    [SerializeField] private int gridHeight = 13;
    [SerializeField] private bool powerUpsEnabled = true;
    [SerializeField] private bool useFixedSeed = false;
    [SerializeField] private int fixedSeed = 12345;

    // Public read-only access
    public BombermanCore Game { get; private set; }
    public Player Player1 { get; private set; }
    public Player Player2 { get; private set; }

    private InputAction _p1Move;
    private InputAction _p1PlaceBomb;
    private InputAction _p1Remote;
    private InputAction _pauseAction;

    private InputAction _p2Move;
    private InputAction _p2PlaceBomb;
    private InputAction _p2Remote;

    private float _tickAccumulator;
    private const float TickInterval = 1f / BombermanCore.TicksPerSecond;

    // Reused each tick to avoid allocating a new list when refreshing power-up bars
    private readonly List<PowerUpSlotData> _powerUpBuffer = new List<PowerUpSlotData>(5);

    private void Awake()
    {
        BindInputActions();
        SubscribeOverlayEvents();
    }

    private void Start()
    {
        StartNewLocalMatch();
    }

    private void OnEnable()
    {
        inputActions?.Enable();
    }

    private void OnDisable()
    {
        inputActions?.Disable();
    }

    private void OnDestroy()
    {
        UnbindInputCallbacks();
        UnsubscribeOverlayEvents();
        UnsubscribeGameEvents();
    }

    // Starts a local 2-player match
    public void StartNewLocalMatch()
    {
        UnsubscribeGameEvents();
        boardView.ClearAllEntities();
        _tickAccumulator = 0f;

        // MaxPausesPerPlayer is null (unlimited pauses)
        var settings = new MatchSettings
        {
            MapMode = MapMode.Classic,
            Seed = useFixedSeed ? (int?)fixedSeed : null,
            PowerUpsEnabled = powerUpsEnabled,
            MaxPausesPerPlayer = null
        };

        // Clamp grid dimensions to [min, BoardView's designed area] and force odd numbers for symmetric pillars
        int clampedW = ClampOddDimension(gridWidth, minGridWidth, boardView.AreaWidth);
        int clampedH = ClampOddDimension(gridHeight, minGridHeight, boardView.AreaHeight);

        Game = new BombermanCore(clampedW, clampedH, settings);

        Player1 = new Player(1, 1, Game);
        Player2 = new Player(clampedW - 2, clampedH - 2, Game);
        Game.AddPlayer(Player1);
        Game.AddPlayer(Player2);

        SubscribeGameEvents();

        // Start() generates the seeded walls + hidden power-ups and switches to Playing
        Game.Start();

        // Draw the generated board and spawn players
        boardView.RenderGrid(Game.GameGrid);
        boardView.SpawnPlayer(0, Player1.X, Player1.Y);
        boardView.SpawnPlayer(1, Player2.X, Player2.Y);

        if (gameHUD != null)
        {
            gameHUD.ResetDisplay();
            gameHUD.SetActivePlayerSlots(Game.Players.Count);
            RefreshHUD();
        }

        matchOverlay?.HideAll();

        Debug.Log($"[LocalMatch] Started! Size: {clampedW}x{clampedH} | Active Seed: {Game.ActiveSeed} | Hidden PowerUps: {Game.PowerUps.Count}");
    }

    // Clamps a grid size between min and max and ensures it stays odd so Bomberman pillars align symmetrically
    private static int ClampOddDimension(int value, int min, int max)
    {
        int clamped = Mathf.Clamp(value, min, Mathf.Max(min, max));
        if (clamped % 2 == 0) clamped = clamped > min ? clamped - 1 : clamped + 1;
        return clamped;
    }

    private void Update()
    {
        if (Game == null) return;

        // Handle held movement keys while the match is actively playing
        if (Game.State == GameState.Playing)
        {
            HandleMovementInput(Player1, 0, _p1Move);
            HandleMovementInput(Player2, 1, _p2Move);
        }

        // Advance the engine at a fixed 12 ticks/sec regardless of monitor FPS
        // Accumulator handles when alt-tab (for example) causes deltaTime spikes.
        _tickAccumulator += Mathf.Min(Time.deltaTime, 0.25f);
        bool ticked = false;
        while (_tickAccumulator >= TickInterval)
        {
            _tickAccumulator -= TickInterval;
            Game.Tick();
            ticked = true;
        }

        if (ticked)
        {
            RefreshTimer();
            RefreshPowerUps();

            if (Game.State == GameState.Paused)
            {
                matchOverlay?.SetPauseInfo(FormatPauseText());
            }
        }
    }

    // Converts a Unity Vector2 input into one cardinal engine step
    private void HandleMovementInput(Player player, int playerIndex, InputAction moveAction)
    {
        if (moveAction == null || !player.IsAlive || player.MoveCooldownTicks > 0) return;

        Vector2 input = moveAction.ReadValue<Vector2>();
        if (input.sqrMagnitude < 0.01f) return;

        int dx = 0;
        int dy = 0;

        // Pick one axis if both are held, because Bomberman only moves horizontally or vertically
        if (Mathf.Abs(input.x) >= Mathf.Abs(input.y))
        {
            dx = input.x > 0 ? 1 : -1;
        }
        else
        {
            // Unity +Y is UP, but engine +Y is DOWN, so invert Y here
            dy = input.y > 0 ? -1 : 1;
        }

        if (player.Move(dx, dy))
        {
            boardView.UpdatePlayerPosition(playerIndex, player.X, player.Y);
        }
    }

    // Looks up both action maps from InputSystem_Actions.inputactions and hooks button callbacks
    private void BindInputActions()
    {

        var p1Map = inputActions.FindActionMap("Game", true);
        _p1Move = p1Map.FindAction("Move", true);
        _p1PlaceBomb = p1Map.FindAction("PlaceBomb", true);
        _p1Remote = p1Map.FindAction("Remote", true);
        _pauseAction = p1Map.FindAction("Settings", true);

        var p2Map = inputActions.FindActionMap("Game (Player 2)", true);
        _p2Move = p2Map.FindAction("Move", true);
        _p2PlaceBomb = p2Map.FindAction("PlaceBomb", true);
        _p2Remote = p2Map.FindAction("Remote", true);

        _p1PlaceBomb.performed += OnP1PlaceBomb;
        _p1Remote.performed += OnP1Remote;
        _pauseAction.performed += OnPausePressed;

        _p2PlaceBomb.performed += OnP2PlaceBomb;
        _p2Remote.performed += OnP2Remote;
    }

    private void UnbindInputCallbacks()
    {
        if (_p1PlaceBomb != null) _p1PlaceBomb.performed -= OnP1PlaceBomb;
        if (_p1Remote != null) _p1Remote.performed -= OnP1Remote;
        if (_pauseAction != null) _pauseAction.performed -= OnPausePressed;

        if (_p2PlaceBomb != null) _p2PlaceBomb.performed -= OnP2PlaceBomb;
        if (_p2Remote != null) _p2Remote.performed -= OnP2Remote;
    }

    private void OnP1PlaceBomb(InputAction.CallbackContext ctx) => Player1?.PlaceBomb();
    private void OnP2PlaceBomb(InputAction.CallbackContext ctx) => Player2?.PlaceBomb();
    private void OnP1Remote(InputAction.CallbackContext ctx) => DetonateOldestBomb(Player1);
    private void OnP2Remote(InputAction.CallbackContext ctx) => DetonateOldestBomb(Player2);

    // Detonates the player's oldest active bomb when they press Remote
    private void DetonateOldestBomb(Player player)
    {
        if (Game == null || player == null) return;

        var bomb = Game.Bombs.FirstOrDefault(b => b.Owner == player && !b.HasExploded);
        if (bomb != null)
        {
            player.Remote(bomb);
        }
    }

    // Pressing Escape toggles Pause in Local mode
    private void OnPausePressed(InputAction.CallbackContext ctx)
    {
        if (Game == null || Player1 == null) return;

        if (Game.State == GameState.Playing)
        {
            Player1.RequestPause();
        }
        else if (Game.State == GameState.Paused)
        {
            Player1.RequestResume();
        }
    }

    // Connects BombermanCore's C# events to BoardView's Unity visuals
    private void SubscribeGameEvents()
    {
        if (Game == null) return;

        Game.BlockDestroyed += OnBlockDestroyed;
        Game.BombPlaced += OnBombPlaced;
        Game.BombExplosion += OnBombExplosion;
        Game.ExplosionEnded += OnExplosionEnded;
        Game.PowerUpRevealed += OnPowerUpRevealed;
        Game.PowerUpCollected += OnPowerUpCollected;
        Game.PowerUpExpired += OnPowerUpExpired;
        Game.PlayerDied += OnPlayerDied;
        Game.GameStateChange += OnGameStateChange;
    }

    private void UnsubscribeGameEvents()
    {
        if (Game == null) return;

        Game.BlockDestroyed -= OnBlockDestroyed;
        Game.BombPlaced -= OnBombPlaced;
        Game.BombExplosion -= OnBombExplosion;
        Game.ExplosionEnded -= OnExplosionEnded;
        Game.PowerUpRevealed -= OnPowerUpRevealed;
        Game.PowerUpCollected -= OnPowerUpCollected;
        Game.PowerUpExpired -= OnPowerUpExpired;
        Game.PlayerDied -= OnPlayerDied;
        Game.GameStateChange -= OnGameStateChange;
    }

    private void OnBlockDestroyed(int x, int y)
    {
        boardView.ClearWall(x, y);
        RefreshScores();
    }

    private void OnBombPlaced(Bomb bomb)
    {
        boardView.SpawnBomb(bomb.X, bomb.Y);
    }

    private void OnBombExplosion(Bomb bomb, IReadOnlyList<(int x, int y)> blastCells)
    {
        boardView.RemoveBomb(bomb.X, bomb.Y);

        // BombermanCore adds the new Explosion right before firing BombExplosion
        if (Game.Explosions.Count > 0)
        {
            var latestExplosion = Game.Explosions[Game.Explosions.Count - 1];
            boardView.SpawnExplosion(latestExplosion);
        }
    }

    private void OnExplosionEnded(Explosion explosion)
    {
        boardView.RemoveExplosion(explosion);
    }

    private void OnPowerUpRevealed(PowerUp powerUp)
    {
        boardView.SpawnPowerUp(powerUp.X, powerUp.Y, powerUp.Type);
    }

    private void OnPowerUpCollected(Player player, PowerUp powerUp, int x, int y)
    {
        boardView.RemovePowerUp(x, y);
        RefreshScores();
        RefreshPowerUps();
        Debug.Log($"[LocalMatch] Player {(player == Player1 ? 1 : 2)} collected {powerUp.Type} (Score: {player.Score})");
    }

    private void OnPowerUpExpired(Player player, PowerUp powerUp)
    {
        RefreshPowerUps();
        Debug.Log($"[LocalMatch] Player {(player == Player1 ? 1 : 2)}'s {powerUp.Type} expired");
    }

    private void OnPlayerDied(Player player)
    {
        int index = player == Player1 ? 0 : 1;
        boardView.RemovePlayer(index);
        RefreshScores();
        RefreshPowerUps();
        Debug.Log($"[LocalMatch] Player {index + 1} died!");
    }

    private void OnGameStateChange(GameState newState)
    {
        Debug.Log($"[LocalMatch] Game state -> {newState}");

        if (matchOverlay == null) return;

        switch (newState)
        {
            case GameState.Playing:
                matchOverlay.HideAll();
                break;

            case GameState.Paused:
                matchOverlay.ShowPause(FormatPauseText(), canResume: true, canRestart: true);
                break;

            case GameState.GameOver:
                RefreshScores();
                matchOverlay.ShowGameOver(GetGameOverTitle(), GetScoresSummary(), canRematch: true);
                break;
        }
    }

    // Overlay callbacks
    private void SubscribeOverlayEvents()
    {
        if (matchOverlay == null) return;

        matchOverlay.ResumeClicked += ResumeMatch;
        matchOverlay.RestartClicked += StartNewLocalMatch;
        matchOverlay.RematchClicked += StartNewLocalMatch;
        matchOverlay.MainMenuClicked += ReturnToMainMenu;
    }

    private void UnsubscribeOverlayEvents()
    {
        if (matchOverlay == null) return;

        matchOverlay.ResumeClicked -= ResumeMatch;
        matchOverlay.RestartClicked -= StartNewLocalMatch;
        matchOverlay.RematchClicked -= StartNewLocalMatch;
        matchOverlay.MainMenuClicked -= ReturnToMainMenu;
    }

    private void ResumeMatch()
    {
        Player1?.RequestResume();
    }

    private void ReturnToMainMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private string FormatPauseText()
    {
        if (Game == null) return "PAUSED";
        int seconds = Mathf.CeilToInt((float)Game.PauseRemainingTicks / BombermanCore.TicksPerSecond);
        return $"PAUSED ({seconds}s)";
    }

    private string GetGameOverTitle()
    {
        if (Player1 == null || Player2 == null) return "";

        bool p1Alive = Player1.IsAlive;
        bool p2Alive = Player2.IsAlive;

        if (p1Alive && !p2Alive) return "Player 1 won!";
        if (p2Alive && !p1Alive) return "Player 2 won!";
        if (!p1Alive && !p2Alive) return "Game ended in a draw!";

        // Both survived until timeout, so break the tie by score
        if (Player1.Score > Player2.Score) return "TIME'S UP... P1 won by score!";
        if (Player2.Score > Player1.Score) return "TIME'S UP... P2 won by score!";
        return "TIME'S UP... and it's a draw!";
    }

    private string GetScoresSummary()
    {
        if (Player1 == null || Player2 == null) return string.Empty;
        return $"P1 . . . . {Player1.Score}\nP2 . . . . {Player2.Score}";
    }

    // HUD
    private void RefreshHUD()
    {
        RefreshTimer();
        RefreshScores();
        RefreshPowerUps();
    }

    private void RefreshTimer()
    {
        if (gameHUD == null || Game == null) return;
        // Ceil so 03:00 holds for the first second and 00:00 hits right on timeout
        int seconds = Mathf.CeilToInt((float)Game.RemainingTicks / BombermanCore.TicksPerSecond);
        gameHUD.SetTimer(seconds);
    }

    private void RefreshScores()
    {
        if (gameHUD == null || Game == null) return;
        for (int i = 0; i < Game.Players.Count; i++)
        {
            gameHUD.SetScore(i, Game.Players[i].Score);
        }
    }

    private void RefreshPowerUps()
    {
        if (gameHUD == null || Game == null) return;

        for (int i = 0; i < Game.Players.Count; i++)
        {
            Player player = Game.Players[i];
            _powerUpBuffer.Clear();

            // Clear HUD right away on death instead of waiting for the next tick
            if (player.IsAlive)
            {
                var active = player.ActivePowerUps;
                for (int j = 0; j < active.Count; j++)
                {
                    PowerUp p = active[j];
                    _powerUpBuffer.Add(new PowerUpSlotData(p.Type, p.RemainingRatio));
                }
            }

            gameHUD.SetActivePowerUps(i, _powerUpBuffer);
        }
    }
}
