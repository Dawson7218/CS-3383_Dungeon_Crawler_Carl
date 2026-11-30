using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameStateManager : MonoBehaviour
{
    public GameState gameState;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gameState.gameTimer = 0f;
    }

    public static event Action<GameState> OnGameStateChanged;

    // Update is called once per frame
    void Update()
    {
        gameState.gameTimer += Time.deltaTime;

        if (gameState.playerHealth < 0)
        {

        }
    }

    public void ExecuteDeathSequence()
    {
        LoadScene("DeathScene");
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
