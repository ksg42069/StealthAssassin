using UnityEngine;
using System;
using System.Collections;
using System.Linq;
using DG.Tweening;

public class CameraControl : MonoBehaviour
{
    Transform player;
    bool gameRunning;
    Camera cam;

    void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        cam = GetComponent<Camera>();
        
        transform.position = new Vector3(player.position.x, player.position.y, transform.position.z);
    }

    void Start()
    {
        GameManager.OnGameStart += () => gameRunning = true;
        GameManager.OnGameOver += (x,y) => gameRunning = false;
        GameManager.OnGamePause += (x) => gameRunning = x;
    }

    public void ShowKey(Action cb)
    {
        StartCoroutine(ShowKeyAnimation(cb));
    }

    IEnumerator ShowKeyAnimation(Action cb)
    {
        yield return new WaitForSeconds(2f);
        
        var key = FindObjectsByType<Collectable>(FindObjectsSortMode.None).First(x => x.name == "Key").transform;
        var keyLocation = new Vector3(key.position.x, key.position.y, transform.position.z);

        var sequence = DOTween.Sequence();
        sequence.Append(transform.DOMove(keyLocation, 2f).SetEase(Ease.Linear));
        sequence.Insert(3f,transform.DOMove(new Vector3(player.position.x, player.position.y, transform.position.z), 2f).SetEase(Ease.Linear));
        
        yield return sequence.WaitForCompletion();
        
        cb?.Invoke();
    }

    // Update is called once per frame
    void LateUpdate()
    {
        if(!gameRunning) return;
        
        transform.position = new Vector3(player.position.x, player.position.y, transform.position.z);
    }
}
