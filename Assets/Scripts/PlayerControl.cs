using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerControl : MonoBehaviour
{
    [SerializeField] SpriteRenderer playerSprite;
    [SerializeField] float rotSpeed = 1f;
    
    [Space(5)][Header("Movement")]
    [SerializeField] float crouchSpeed = 0.6f;
    [SerializeField] float walkSpeed = 1f;
    [SerializeField] float runSpeed = 2f;
    [SerializeField][Range(0f,1f)] float runThreshhold = 0.4f;
    [SerializeField] float staminaDecayRate = 1f;
    [SerializeField] float staminaRecoveryRate = 0.5f;
    [SerializeField] Slider staminaSlider;
    bool canSprint;
    
    [Space(3)]
    [SerializeField] Animator animator;

    Rigidbody2D rb;
    int up, right;
    float moveSpeed = 0f;
    
    List<Collectable> collectables;

    bool gameRunning;
    public bool IsCrouching { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        collectables = new List<Collectable>();
    }

    void Start()
    {
        GameManager.OnGameStart += () => gameRunning = true;
        GameManager.OnGameOver += (x,y) =>
        {
            gameRunning = false;
            
            rb.linearVelocity = Vector2.zero;
            animator.SetFloat("moveSpeed", 0);
        };
        GameManager.OnGamePause += (x) => gameRunning = x;
    }

    // Update is called once per frame
    void Update()
    {
        if (!gameRunning) return;
        
        CheckSpeed();
        MoveCharacter();
        RotateTowards();
        UpdateStamina();
    }

    void MoveCharacter()
    {
        up = right = 0;
        
        if (Input.GetKey(KeyCode.A))
        {
            right = -1;
        }
        else if (Input.GetKey(KeyCode.D))
        {
            right = 1;
        }
        
        if (Input.GetKey(KeyCode.W))
        {
            up = 1;
        }
        else if (Input.GetKey(KeyCode.S))
        {
            up = -1;
        }
        rb.linearVelocity = new Vector2(right, up).normalized * moveSpeed;
        
        animator.SetFloat("moveSpeed", rb.linearVelocity.magnitude);
    }

    private void CheckSpeed()
    {
        if (Input.GetKeyDown(KeyCode.LeftControl))
        {
            IsCrouching = !IsCrouching;
        }

        if (Input.GetKey(KeyCode.LeftShift) && canSprint)
        {
            IsCrouching = false; // Auto-stand when sprinting
            moveSpeed = runSpeed;
        }
        else if (IsCrouching)
        {
            moveSpeed = crouchSpeed;
        }
        else
        {
            moveSpeed = walkSpeed;
        }
    }
    
    private void UpdateStamina()
    {
        staminaSlider.value = Mathf.Approximately(moveSpeed, runSpeed) ? Mathf.Clamp01(staminaSlider.value - staminaDecayRate * Time.deltaTime) : Mathf.Clamp01(staminaSlider.value + staminaRecoveryRate * Time.deltaTime);
        staminaSlider.fillRect.transform.GetComponent<Image>().color = canSprint ? Color.yellow : Color.red;
        
        if (!canSprint) canSprint = staminaSlider.value >= runThreshhold;
        if(staminaSlider.value <= 0f)
        {
            canSprint = false;
            GameManager.OnMessage?.Invoke("Out of Stamina");
        }
    }

    private void RotateTowards()
    {
        Vector2 dir = new Vector2(right, up).normalized;
        if (dir == Vector2.zero) return;

        float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        Quaternion targetRotation = Quaternion.Euler(0, 0, targetAngle);
        playerSprite.transform.rotation = Quaternion.RotateTowards(playerSprite.transform.rotation, targetRotation, rotSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            GameManager.OnGameOver?.Invoke(false, 0);
        }
        else if (other.CompareTag("Collectable"))
        {
            var c = other.gameObject.GetComponent<Collectable>();
            
            collectables.Add(c);
            c.OnCollected();
        }
        else if (other.CompareTag("End"))
        {
            if (collectables.Count(x => x.type == CollectibleTpe.Key) > 0)
            {
                GameManager.OnGameOver?.Invoke(true, collectables.Count(x => x.type == CollectibleTpe.Star));
            }
            else
            {
                GameManager.OnMessage?.Invoke("You need a key to enter!");
            }
        }
    }
}
