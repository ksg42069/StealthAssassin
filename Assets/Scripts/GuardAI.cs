using System;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

[RequireComponent(typeof(NavMeshAgent))]
public class GuardAI : MonoBehaviour
{
    public enum State { Patrol, Suspicious, Chase, Search }

    [Header("Current State (Read Only)")]
    [SerializeField] State currentState = State.Patrol;
    [SerializeField] TextMeshProUGUI currentStateText;

    [Header("References")]
    [SerializeField] Transform player;
    [SerializeField] Transform[] waypoints;
    [SerializeField] LayerMask obstacleLayer;
    [SerializeField] LayerMask lowCoverLayer;

    [Header("Vision Cone Mesh")]
    [SerializeField] MeshFilter visionConeFilter;
    [SerializeField] MeshRenderer visionConeRenderer;
    [Range(10, 100)] public int rayCount = 40;
    [SerializeField] Color patrolColor = new Color(1f, 1f, 1f, 0.25f);
    [SerializeField] Color suspiciousColor = new Color(1f, 0.92f, 0.016f, 0.35f);
    [SerializeField] Color alertColor = new Color(1f, 0f, 0f, 0.4f);

    [Header("Movement")]
    [SerializeField] float patrolSpeed = 2.5f;
    [SerializeField] float chaseSpeed = 4.5f;
    [SerializeField] float turnSpeed = 360f;
    [SerializeField] float waypointTolerance = 0.3f;
    [SerializeField] float waypointWaitTime = 1.5f;

    [Header("Vision & Detection")]
    [SerializeField] float viewDistance = 6f;
    [Range(0, 360)] public float viewAngle = 90f;
    [SerializeField] float suspicionFillRate = 1.2f;
    [SerializeField] float suspicionDecayRate = 0.5f;
    [SerializeField] float searchDuration = 3f;
    [SerializeField] Slider suspicionSlider;
    [SerializeField] Transform canvas;

    
    NavMeshAgent agent;
    Animator animator;
    Mesh visionMesh;
    int currentWaypointIndex;
    float waitTimer;
    float searchTimer;
    float suspicionLevel;
    Vector2 lastKnownPlayerPos;
    bool canSeePlayer;
    PlayerControl _player;

    bool gameRunning;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        // Critical for 2D NavMesh: prevents Unity from rotating the sprite into 3D space
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        
        _player = player.GetComponent<PlayerControl>();
        
        if (visionConeFilter != null)
        {
            visionMesh = new Mesh { name = "VisionConeMesh" };
            visionConeFilter.mesh = visionMesh;
        }
    }

    void Start()
    {
        GameManager.OnGameStart += () => gameRunning = true;
        GameManager.OnGameOver += (x,y) =>
        {
            gameRunning = false;
            
            animator.SetFloat("speed", 0);
        };
        GameManager.OnGamePause += (x) => gameRunning = x;
    }

    private void Update()
    {
        if(!gameRunning) return;
        
        canSeePlayer = CheckLineOfSight();
        UpdateSuspicion();
        RunStateMachine();
        UpdateConeColor();
        UpdateStateText();
    }

    private void LateUpdate()
    {
        if(!gameRunning) return;
        
        // Draw the mesh in LateUpdate so it stays synced with the guard's final rotation
        DrawVisionCone();
        RotateSlider();
        animator.SetFloat("speed", agent.velocity.magnitude);
    }

    // --- 1. VISION SYSTEM ---
    private bool CheckLineOfSight()
    {
        if (player == null) return false;

        Vector2 dirToPlayer = player.position - transform.position;
        float distToPlayer = dirToPlayer.magnitude;

        if (distToPlayer > viewDistance) return false;

        Vector2 dirNormalized = dirToPlayer.normalized;
        if (Vector2.Angle(transform.up, dirNormalized) > viewAngle / 2f) return false;

        LayerMask visionBlockers = _player.IsCrouching ? (obstacleLayer | lowCoverLayer) : obstacleLayer;

        RaycastHit2D hit = Physics2D.Raycast(transform.position, dirNormalized, distToPlayer, visionBlockers);
        if (hit.collider != null) return false;

        lastKnownPlayerPos = player.position;
        return true;
    }

    private void UpdateSuspicion()
    {
        float delta = canSeePlayer ? suspicionFillRate : -suspicionDecayRate;
        suspicionLevel = Mathf.Clamp01(suspicionLevel + delta * Time.deltaTime);
        suspicionSlider.value = currentState == State.Suspicious ? suspicionLevel : 0;
    }

    void UpdateStateText()
    {
        currentStateText.text = currentState switch
        {
            State.Suspicious => "?",
            State.Chase => "!",
            _ => ""
        };
    }

    // --- 2. FINITE STATE MACHINE ---
    private void RunStateMachine()
    {
        switch (currentState)
        {
            case State.Patrol:
                HandlePatrol();
                if (canSeePlayer)
                {
                    agent.ResetPath();
                    currentState = State.Suspicious;
                }
                break;

            case State.Suspicious:
                RotateTowards(lastKnownPlayerPos);
                if (suspicionLevel >= 1f) currentState = State.Chase;
                else if (suspicionLevel <= 0f) currentState = State.Patrol;
                break;

            case State.Chase:
                MoveTo(lastKnownPlayerPos, chaseSpeed);
                if (!canSeePlayer && !agent.pathPending && agent.remainingDistance <= waypointTolerance)
                {
                    agent.ResetPath();
                    searchTimer = searchDuration;
                    currentState = State.Search;
                }
                break;

            case State.Search:
                HandleSearch();
                if (canSeePlayer) currentState = State.Chase;
                break;
        }
    }

    // --- 3. STATE BEHAVIORS ---
    private void HandlePatrol()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Vector2 target = waypoints[currentWaypointIndex].position;
        MoveTo(target, patrolSpeed);

        if (!agent.pathPending && agent.remainingDistance <= waypointTolerance)
        {
            waitTimer += Time.deltaTime;
            if (waitTimer >= waypointWaitTime)
            {
                currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                waitTimer = 0f;
            }
        }
    }

    private void HandleSearch()
    {
        float sweepAngle = Mathf.Sin(Time.time * 3f) * 90f * Time.deltaTime;
        transform.Rotate(0, 0, sweepAngle);

        searchTimer -= Time.deltaTime;
        if (searchTimer <= 0f) currentState = State.Patrol;
    }

    // --- 4. NAVMESH MOVEMENT ---
    private void MoveTo(Vector2 target, float speed)
    {
        agent.speed = speed;
        agent.SetDestination(new Vector3(target.x, target.y, transform.position.z));

        if (agent.velocity.sqrMagnitude > 0.05f)
        {
            RotateTowards((Vector2)transform.position + (Vector2)agent.velocity);
        }
    }

    private void RotateTowards(Vector2 target)
    {
        Vector2 dir = (target - (Vector2)transform.position).normalized;
        if (dir == Vector2.zero) return;

        float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        Quaternion targetRotation = Quaternion.Euler(0, 0, targetAngle);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }

    // --- 5. PROCEDURAL VISION CONE MESH ---
    private void DrawVisionCone()
    {
        if (visionMesh == null) return;

        float angleStep = viewAngle / rayCount;
        float startAngle = viewAngle / 2f;

        Vector3[] vertices = new Vector3[rayCount + 2];
        int[] triangles = new int[rayCount * 3];

        vertices[0] = Vector3.zero; // Origin in local space

        for (int i = 0; i <= rayCount; i++)
        {
            float currentAngle = startAngle - (angleStep * i);
            Vector2 worldDir = Quaternion.Euler(0, 0, currentAngle) * transform.up;
            
            LayerMask visionBlockers = _player.IsCrouching ? (obstacleLayer | lowCoverLayer) : obstacleLayer;

            RaycastHit2D hit = Physics2D.Raycast(transform.position, worldDir, viewDistance, visionBlockers);
            Vector3 worldPoint = hit.collider != null
                ? (Vector3)hit.point
                : transform.position + (Vector3)(worldDir * viewDistance);

            // Convert world hit point back to local space for the mesh
            vertices[i + 1] = visionConeFilter.transform.InverseTransformPoint(worldPoint);

            if (i < rayCount)
            {
                int triIndex = i * 3;
                triangles[triIndex] = 0;
                triangles[triIndex + 1] = i + 1;
                triangles[triIndex + 2] = i + 2;
            }
        }

        visionMesh.Clear();
        visionMesh.vertices = vertices;
        visionMesh.triangles = triangles;
        visionMesh.RecalculateNormals();
    }

    void RotateSlider()
    {
        canvas.localEulerAngles = new Vector3(0, 0, -transform.eulerAngles.z);
    }

    private void UpdateConeColor()
    {
        if (visionConeRenderer == null) return;

        visionConeRenderer.material.color = currentState switch
        {
            State.Patrol => patrolColor,
            State.Suspicious => suspiciousColor,
            _ => alertColor
        };
    }
}