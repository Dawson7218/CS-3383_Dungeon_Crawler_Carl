using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameStateManager : MonoBehaviour
{
    public GameState gameState;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gameState.gameTimer = 0f;
        gameState.maxHealth = gameState.playerHealth;
    }

    public static event Action<GameState> OnGameStateChanged;

    // Update is called once per frame
    void Update()
    {
        gameState.gameTimer += Time.deltaTime;

        if (gameState.hasWon)
        {
            ExecuteWinSequence();
        }
    }

    public void ExecuteWinSequence()
    {
        Thread.Sleep(1000);
        gameState.Reset();
        LoadScene("WinScene");
    }

    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
        if(sceneName == "GameScene")
        {
            gameState.isPaused = false;
        }
        OnGameStateChanged?.Invoke(gameState);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
