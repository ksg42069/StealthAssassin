using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [SerializeField] GameObject pauseScreen;
    [SerializeField] TextMeshProUGUI messageText;
    [SerializeField] GameObject controlsScreen;
    [Space(5)]
    [SerializeField] GameObject gameOverScreen;
    [SerializeField] TextMeshProUGUI gameOverMessage;
    [SerializeField] GameObject[] stars;
    [SerializeField] Button nextButton;
    [SerializeField] Button restartButton;
    [SerializeField] Button menuButton;

    public static Action OnGameStart;
    public static Action<bool, int> OnGameOver;
    
    public static Action<bool> OnGamePause;
    bool gameRunning;

    public static Action<string> OnMessage;
    
    void Awake()
    {
        FindFirstObjectByType<CameraControl>().ShowKey(() =>
        {
            OnGameStart?.Invoke();
            gameRunning = true;
            
            controlsScreen.SetActive(true);
            MessageRoutine("Find the Key!");
        });

        OnGameOver += GameOver;
        OnMessage += MessageRoutine;
        
        nextButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1));
        restartButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
        menuButton.onClick.AddListener(() => SceneManager.LoadScene(0));
    }

    void GameOver(bool win, int star)
    {
        gameRunning = false;
        
        gameOverScreen.SetActive(true);
        controlsScreen.SetActive(false);
        
        stars[0].SetActive(win);
        stars[1].SetActive(star > 0);
        stars[2].SetActive(star > 1);
        
        gameOverMessage.text = win ? "Level Complete!" : "Caught!";
        gameOverMessage.color = win ? Color.white : Color.red;
        
        nextButton.interactable = win;

        if (SceneManager.GetActiveScene().buildIndex == SceneManager.sceneCountInBuildSettings - 1)
        {
            Debug.Log("Last Level");
            nextButton.gameObject.SetActive(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            gameRunning = !gameRunning;
            pauseScreen.SetActive(!gameRunning);
            controlsScreen.SetActive(gameRunning);
            OnGamePause?.Invoke(gameRunning);
        }
    }
    
    Coroutine messageRoutine;

    void MessageRoutine(string message)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(ShowMessage(message));
    }
    
    IEnumerator ShowMessage(string message)
    {
        messageText.text = message;
        messageText.gameObject.SetActive(true);
        yield return new WaitForSeconds(1.5f);
        messageText.gameObject.SetActive(false);
        messageRoutine = null;
    }
}
