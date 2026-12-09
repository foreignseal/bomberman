using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

public class OnlineLobbyManager : MonoBehaviour
{
    public static OnlineLobbyManager Instance { get; private set; }

    public ISession CurrentSession { get; private set; }
    public string JoinCode => CurrentSession?.Code;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }


    private async void Start()
    {
        await InitializeAsync();
    }

    public async Task InitializeAsync()
    {
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public async Task<string> CreateLobbyAsync()
    {
        await InitializeAsync();

        var options = new SessionOptions
        {
            MaxPlayers = 4,
            IsPrivate = false,
            IsLocked = false
        }.WithRelayNetwork();

        CurrentSession = await MultiplayerService.Instance.CreateSessionAsync(options);
        NetworkManager.Singleton.SceneManager.LoadScene("Lobby", LoadSceneMode.Single);
        return CurrentSession.Code;
    }

    public async Task<bool> JoinLobbyAsync(string code)
    {
        await InitializeAsync();

        try
        {
            CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpper());
            return true;
        }
        catch (SessionException)
        {
            return false;
        }
    }

    public void StartOnlineMatch(string gameSceneName = "Game")
    {
        if (NetworkManager.Singleton.IsHost)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
        }
    }

    public async Task LeaveLobbyAsync()
    {
        if (CurrentSession != null)
        {
            await CurrentSession.LeaveAsync();
            CurrentSession = null;
        }

        SceneManager.LoadScene("MainMenu");
    }
}