using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float rotationSpeed = 300f;
    [SerializeField] private float moveSpeed = 16f;

    [Header("Jumping Settings (Dynamic)")]
    [Tooltip("Target peak height of the jump (in units).")]
    [SerializeField] private float jumpHeight = 2.8f;
    [Tooltip("Time taken to reach the peak height (in seconds).")]
    [SerializeField] private float jumpDuration = 0.35f;
    [Tooltip("Gravity multiplier applied when falling to make jumps feel snappy.")]
    [SerializeField] private float fallMultiplier = 2.5f;

    [SerializeField] private float bulletSpeed = 50f;
    public float BulletSpeed => bulletSpeed;
    [SerializeField] private float bulletLifetime = 3.4f;
    [SerializeField] private int maxHp = 100;
    [SerializeField] private int startBalls = 40;

    private int hp;
    private int balls;
    private int jumpsLeft;

    private float jumpForce;
    private float customGravity;

    private bool isRotating = false;
    private Rigidbody rb;
    private Coroutine rotationCoroutine;
    private Quaternion targetRotation;
    private colorScript colScript;

    // Unified Kinematic Physics State Variables
    private bool isGrounded = true;
    private float verticalVelocity = 0f;
    private float jumpBufferTimer = 0f;
    private float coyoteTimer = 0f;
    private const float JUMP_BUFFER_TIME = 0.2f;
    private const float COYOTE_TIME = 0.12f;

    // Power-up State Variables
    private bool isBlackPowerActive = false;
    private float blackPowerTimer = 0f;
    private Texture originalTexture;
    private Color originalMaterialColor;
    private Renderer playerRenderer;

    public bool IsBlackPowerActive => isBlackPowerActive;

    // Victory State Variable
    private bool isVictory = false;

    public bool IsVictory => isVictory;

    // Audio clips & source
    private AudioClip shootClip;
    private AudioClip jumpClip;
    private AudioClip collectClip;
    private AudioClip damageClip;
    private AudioClip shatterClip;
    private AudioSource sfxSource;

    // HUD Pulse Animation Multipliers
    private float hpPulseScale = 1.0f;
    private float ballsPulseScale = 1.0f;
    private float jumpsPulseScale = 1.0f;
    private int prevHp;
    private int prevBalls;
    private int prevJumps;

    // Notification State
    private string notificationText = "";
    private float notificationTimer = 0f;
    private Color notificationColor = Color.white;

    // Game state tracking
    private bool hasStarted = false;
    private bool isTransitioning = false;
    public bool IsGameActive => hasStarted && !isTransitioning && hp > 0 && !isVictory;

    // Drag to rotate variables (main menu only)
    private Vector3 lastMousePosition;
    private float dragSensitivity = 0.4f;

    // GUI cached textures
    private Texture2D btnNormalTex;
    private Texture2D btnHoverTex;
    private Texture2D gameOverDimTex;
    private Font loadingFont;
    private Font startMenuFont;
    private Font powerLabelFont;
    private Font notifFont;

    // GUI cached styles
    private GUIStyle cachedLogoSStyle;
    private GUIStyle cachedLogoKStyle;
    private GUIStyle cachedLogoTStyle;
    private GUIStyle cachedStartMenuTitleStyle;
    private GUIStyle cachedStartMenuTitleShadow;
    private GUIStyle cachedStartMenuBtnStyle;
    private GUIStyle cachedHudBaseStyle;
    private GUIStyle cachedHudShadowStyle;
    private GUIStyle cachedHudBallStyle;
    private GUIStyle cachedHudBallShadowStyle;
    private GUIStyle cachedHudJumpStyle;
    private GUIStyle cachedHudJumpShadowStyle;
    private GUIStyle cachedPowerLabelStyle;
    private GUIStyle cachedPowerLabelShadow;
    private GUIStyle cachedNotifStyle;
    private GUIStyle cachedNotifShadowStyle;
    private GUIStyle cachedGameOverStyle;
    private GUIStyle cachedGameOverShadow;
    private GUIStyle cachedGameOverBtnStyle;
    private GUIStyle cachedInstHeaderStyle;
    private GUIStyle cachedInstSubHeaderStyle;
    private GUIStyle cachedInstBodyStyle;
    private GUIStyle cachedInstControlKeyStyle;
    private GUIStyle cachedInstPowerNameStyle;

    // Mobile touch control GUI styles and procedural textures
    private GUIStyle cachedTouchMoveStyle;
    private GUIStyle cachedTouchRotStyle;
    private GUIStyle cachedTouchJumpStyle;
    private GUIStyle cachedTouchShootStyle;

    // Score tracking
    private float score = 0f;
    private int highScore = 0;
    private GUIStyle cachedGameOverScoreStyle;
    private GUIStyle cachedHudScoreStyle;
    private GUIStyle cachedHudScoreShadowStyle;
    private GUIStyle cachedStartMenuSubStyle;
    private GroundSpawner cachedSpawner;

    // HUD String Cache to eliminate OnGUI allocations
    private int cachedBallsVal = -1;
    private string cachedBallsStr;
    private string cachedBallsColorStr;
    private int cachedJumpsVal = -1;
    private string cachedJumpsStr;
    private string cachedJumpsColorStr;
    private int cachedScoreVal = -1;
    private int cachedHiScoreVal = -1;
    private string cachedScoreStr;
    private string cachedScoreShadowStr;

    // Smoke trail particles
    private ParticleSystem smokeSystem;

    private AudioSource bgmSource;
    private AudioSource openingAudioSource;
    public static bool hasPlayedIntroSequence = false;
    private bool isLoadingScreen = true;
    private float loadingTimer = 0f;
    private float loadingDuration = 8f;
    private bool hasPlayedOpeningMusic = false;
    private float animStartS = 0f;
    private float animStartK = 0f;
    private float animStartTUDIO = 0f;



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    IEnumerator Start()
    {
        // Lock screen orientation to Landscape Left (ignores phone rotation settings and forces landscape)
        Screen.orientation = ScreenOrientation.LandscapeLeft;

        // Mobile performance optimizations: target 60fps and bypass default 30fps cap
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;

        gameObject.tag = "Player";
        isLoadingScreen = !hasPlayedIntroSequence;
        hasPlayedIntroSequence = true;
        bgmSource = gameObject.AddComponent<AudioSource>();
        AudioClip clip = Resources.Load<AudioClip>("bg");
        if (clip != null)
        {
            bgmSource.clip = clip;
            bgmSource.loop = true; // Endless gameplay like Subway Surfers!
            bgmSource.playOnAwake = false;
        }

        openingAudioSource = gameObject.AddComponent<AudioSource>();
        AudioClip openingClip = Resources.Load<AudioClip>("OpeningMusic");
        if (openingClip != null)
        {
            openingAudioSource.clip = openingClip;
            openingAudioSource.loop = false;
            openingAudioSource.playOnAwake = false;

            // Pre-calculate exact sample-accurate note drop timestamps for OpeningMusic
            float[] beatTimes = new float[3] { 0.0f, 0.72f, 1.44f };

            try
            {
                #if !UNITY_WEBGL
                if (openingClip.loadType == AudioClipLoadType.DecompressOnLoad && openingClip.samples > 0)
                {
                    int samplesToRead = Mathf.Min(openingClip.samples, 15 * openingClip.frequency) * openingClip.channels;
                    float[] samples = new float[samplesToRead];
                    openingClip.GetData(samples, 0);
                    
                    float threshold = 0.2f;
                    int cooldownSamples = (int)(0.6f * openingClip.frequency * openingClip.channels);
                    int beatsFound = 0;
                    
                    for (int i = 0; i < samples.Length && beatsFound < 3; i++)
                    {
                        if (Mathf.Abs(samples[i]) > threshold)
                        {
                            beatTimes[beatsFound] = (float)(i / openingClip.channels) / openingClip.frequency;
                            beatsFound++;
                            i += cooldownSamples;
                        }
                    }
                }
                #endif
            }
            catch (System.Exception)
            {
                // Fallback to exact default note drop timestamps
            }
            
            animStartS = 1.0f + beatTimes[0];
            animStartK = 1.0f + beatTimes[1];
            animStartTUDIO = 1.0f + beatTimes[2];

            loadingDuration = Mathf.Max(6.5f, animStartTUDIO + 3.5f);
        }

        rb = GetComponent<Rigidbody>();
        colScript = GetComponent<colorScript>();
        playerRenderer = GetComponent<Renderer>();
        hp = maxHp;
        balls = startBalls;
        jumpsLeft = 15;
        score = 0f;
        highScore = PlayerPrefs.GetInt("HighScore", 0);
        cachedSpawner = FindAnyObjectByType<GroundSpawner>();

        // Initialize HUD pulse comparison states
        prevHp = hp;
        prevBalls = balls;
        prevJumps = jumpsLeft;

        // Setup procedural sound effects generator
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.volume = 0.85f;
        sfxSource.playOnAwake = false;

        shootClip = CreateLaserClip();
        jumpClip = CreateJumpClip();
        collectClip = CreateCollectClip();
        damageClip = CreateDamageClip();
        shatterClip = CreateShatterClip();

        if (rb != null)
        {
            // Force kinematic to prevent physics solver conflicts with the manually scrolling ground
            rb.isKinematic = true;
            // Freeze rotation to prevent physical tumbling/rolling due to movement friction
            rb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        // Initialize smoke particle system
        CreateSmokeParticleSystem();

        // Loop wait until the GroundSpawner has generated chunks and the physics system initializes their colliders
        Collider col = GetComponent<Collider>();
        float extentsY = 0.5f * transform.localScale.y;
        RaycastHit hit;
        
        while (!Physics.Raycast(transform.position, Vector3.down, out hit, 50f))
        {
            yield return null;
        }

        // Snap flush onto the detected ground surface
        transform.position = new Vector3(transform.position.x, hit.point.y + extentsY, transform.position.z);
    }

    private void CreateSmokeParticleSystem()
    {
        GameObject smokeObj = new GameObject("SmokeParticles");
        // Position it slightly behind the bottom of the cube initially
        smokeObj.transform.position = transform.position + new Vector3(0f, -0.4f, -0.6f);
        smokeObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Point backwards

        smokeSystem = smokeObj.AddComponent<ParticleSystem>();

        // Set Renderer Material to standard particle shader to avoid pink squares
        var psr = smokeObj.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            // Try using a default mobile particle shader, standard particle shader, or sprite default fallback
            Shader shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("UI/Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            
            if (shader != null)
            {
                psr.material = new Material(shader);
            }
        }

        // Configure Particle System Modules *before* starting the system
        smokeSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = smokeSystem.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = 0.6f;
        main.startSpeed = 3f;
        main.startSize = 0.25f;
        main.startRotation = 0f;
        main.gravityModifier = -0.1f; // Rise slightly
        main.simulationSpace = ParticleSystemSimulationSpace.World; // Trailing behavior

        // Soft, semi-transparent grey color
        main.startColor = new Color(0.8f, 0.8f, 0.8f, 0.35f);

        // Emission module
        var emission = smokeSystem.emission;
        emission.rateOverTime = 0f; // Start stopped

        // Shape module: Cone pointing outwards
        var shape = smokeSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 15f;
        shape.radius = 0.1f;

        // Size over lifetime module: Shrink to 0
        var sizeOverLifetime = smokeSystem.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        // Color over lifetime module: Fade transparency to 0
        var colorOverLifetime = smokeSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = gradient;

        smokeSystem.Play();
    }

    private bool CheckGrounded(out RaycastHit groundHit)
    {
        Collider col = GetComponent<Collider>();
        float extentsY = 0.5f * transform.localScale.y;
        float checkDistance = 0.05f; // very small check distance to be precise
        
        // We start raycasts slightly inside the collider to avoid missing collisions
        float startYOffset = extentsY - 0.02f;
        Vector3 origin = transform.position + Vector3.down * startYOffset;
        float distance = 0.02f + checkDistance;
        
        // Multi-raycast for tolerance at corners
        Vector3[] offsets = new Vector3[]
        {
            Vector3.zero,
            new Vector3(0.4f, 0, 0.4f),
            new Vector3(-0.4f, 0, 0.4f),
            new Vector3(0.4f, 0, -0.4f),
            new Vector3(-0.4f, 0, -0.4f)
        };
        
        foreach (var offset in offsets)
        {
            if (Physics.Raycast(origin + offset, Vector3.down, out RaycastHit hit, distance))
            {
                if (!hit.collider.isTrigger)
                {
                    groundHit = hit;
                    return true;
                }
            }
        }
        
        groundHit = default;
        return false;
    }

    private void SnapToGround()
    {
        Collider col = GetComponent<Collider>();
        float extentsY = 0.5f * transform.localScale.y;
        // Shoot a raycast down to detect the ground and snap flush onto it
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 20f))
        {
            transform.position = new Vector3(transform.position.x, hit.point.y + extentsY, transform.position.z);
        }
    }

    private void ExecuteJump()
    {
        if (isGrounded || coyoteTimer > 0f)
        {
            if (jumpsLeft > 0)
            {
                // Normal Jump
                verticalVelocity = jumpForce;
                PlayJumpSound();
                isGrounded = false;
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
                jumpsLeft--;
            }
            else
            {
                ShowNotification("OUT OF JUMPS!", Color.red);
            }
        }
        else
        {
            if (verticalVelocity <= -jumpForce)
            {
                // Already falling fast, so buffer the next jump (only if we have jumps left)
                if (jumpsLeft > 0)
                {
                    jumpBufferTimer = JUMP_BUFFER_TIME;
                }
            }
            else
            {
                // Fast Fall: Player pressed jump while in the air
                verticalVelocity = -jumpForce * 1.8f;
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        // Auto-migrate old non-functional defaults (9.0 and 0.5) to the new snappy defaults
        if (Mathf.Approximately(jumpHeight, 9f) && Mathf.Approximately(jumpDuration, 0.5f))
        {
            jumpHeight = 2.8f;
            jumpDuration = 0.35f;
        }

        // Dynamically compute jump force and gravity for real-time inspector tuning
        customGravity = -(2f * jumpHeight) / (jumpDuration * jumpDuration);
        jumpForce = (2f * jumpHeight) / jumpDuration;

        if (hp <= 0 && bgmSource != null && bgmSource.isPlaying)
        {
            bgmSource.Stop();
        }

        // Toggle particle emission rate depending on game state and update its position/rotation
        if (smokeSystem != null)
        {
            var emission = smokeSystem.emission;
            emission.rateOverTime = IsGameActive ? 25f : 0f;

            // Keep the emitter positioned relative to the player's world coordinates,
            // but completely independent of the player's active physical rotation.
            smokeSystem.transform.position = transform.position + new Vector3(0f, -0.4f, -0.6f);
            smokeSystem.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Fixed pointing backwards
        }

        if (isLoadingScreen)
        {
            loadingTimer += Time.deltaTime;
            
            // Start opening music after 1 second delay
            if (loadingTimer >= 1.0f && !hasPlayedOpeningMusic)
            {
                if (openingAudioSource != null) openingAudioSource.Play();
                hasPlayedOpeningMusic = true;
            }

            if (loadingTimer >= loadingDuration)
            {
                isLoadingScreen = false;
            }
            return;
        }

        // Drag to rotate logic in the main menu
        if (!hasStarted && !isTransitioning)
        {
            HandleMenuDragRotation();
        }

        // Block player interactions if game hasn't started or is over
        if (!IsGameActive) return;



        // Update score flat rate per second (no multiplier)
        score += Time.deltaTime * 10f;

        // Decelerate pulse scales back to 1.0f
        hpPulseScale = Mathf.MoveTowards(hpPulseScale, 1.0f, Time.deltaTime * 1.6f);
        ballsPulseScale = Mathf.MoveTowards(ballsPulseScale, 1.0f, Time.deltaTime * 1.6f);
        jumpsPulseScale = Mathf.MoveTowards(jumpsPulseScale, 1.0f, Time.deltaTime * 1.6f);

        // Detect HP change
        if (hp != prevHp)
        {
            hpPulseScale = 1.4f;
            prevHp = hp;
        }
        // Detect Balls change
        if (balls != prevBalls)
        {
            ballsPulseScale = 1.4f;
            prevBalls = balls;
        }
        // Detect Jumps change
        if (jumpsLeft != prevJumps)
        {
            jumpsPulseScale = 1.4f;
            prevJumps = jumpsLeft;
        }

        // Update Black Power duration
        if (isBlackPowerActive)
        {
            blackPowerTimer -= Time.deltaTime;
            if (blackPowerTimer <= 0f)
            {
                DeactivateBlackPower();
            }
        }

        // Fall detection: if player drops below y = -2.0f (fell through a gap), trigger instant Game Over
        if (transform.position.y < -2.0f)
        {
            TakeDamage(maxHp);
            return;
        }

        // Handle shooting (Q Key)
        if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown("q"))
        {
            Shoot();
        }

        // 1. Handle horizontal translation (always active for Left/Right arrow keys)
        float horizontal = 0f;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey("left"))
        {
            horizontal = -1f;
        }
        else if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey("right"))
        {
            horizontal = 1f;
        }

        if (horizontal != 0f)
        {
            transform.Translate(new Vector3(horizontal * moveSpeed * Time.deltaTime, 0, 0), Space.World);
        }

        // Clamp to path width to prevent hanging off the edges
        Vector3 clampedPos = transform.position;
        clampedPos.x = Mathf.Clamp(clampedPos.x, -2.5f, 2.5f);
        transform.position = clampedPos;

        // Update Timers
        if (jumpBufferTimer > 0f) jumpBufferTimer -= Time.deltaTime;
        if (coyoteTimer > 0f) coyoteTimer -= Time.deltaTime;
        if (notificationTimer > 0f) notificationTimer -= Time.deltaTime;

        // Ground Status
        RaycastHit groundHit;
        bool currentlyGrounded = CheckGrounded(out groundHit);

        if (currentlyGrounded)
        {
            isGrounded = true;
            coyoteTimer = COYOTE_TIME;
        }
        else
        {
            if (coyoteTimer <= 0f)
            {
                isGrounded = false;
            }
        }

        // Handle Jump / Fast Fall
        if (Input.GetKeyDown(KeyCode.Space))
        {
            ExecuteJump();
        }

        // Apply gravity if in the air (or if we are rising)
        if (!isGrounded || verticalVelocity > 0f)
        {
            float gravityMultiplier = (verticalVelocity < 0f) ? fallMultiplier : 1f;
            verticalVelocity += customGravity * gravityMultiplier * Time.deltaTime;
        }
        else
        {
            verticalVelocity = 0f;
        }

        // Move vertically
        float yMovement = verticalVelocity * Time.deltaTime;
        if (yMovement < 0f)
        {
            // Checking if we would land on the ground this frame
            Collider col = GetComponent<Collider>();
            float extentsY = 0.5f * transform.localScale.y;
            float checkDist = extentsY + Mathf.Abs(yMovement) + 0.02f;

            // Robust multi-raycast downward check
            bool landing = false;
            RaycastHit landHit = default;
            Vector3[] raycastOffsets = new Vector3[]
            {
                Vector3.zero,
                new Vector3(0.35f, 0, 0.35f),
                new Vector3(-0.35f, 0, 0.35f),
                new Vector3(0.35f, 0, -0.35f),
                new Vector3(-0.35f, 0, -0.35f)
            };

            foreach (var offset in raycastOffsets)
            {
                if (Physics.Raycast(transform.position + offset, Vector3.down, out RaycastHit hit, checkDist))
                {
                    if (!hit.collider.isTrigger)
                    {
                        landing = true;
                        landHit = hit;
                        break;
                    }
                }
            }

            if (landing)
            {
                // Snap to ground
                transform.position = new Vector3(transform.position.x, landHit.point.y + extentsY, transform.position.z);
                verticalVelocity = 0f;
                isGrounded = true;
                coyoteTimer = COYOTE_TIME;

                // If a jump was buffered, trigger it immediately
                if (jumpBufferTimer > 0f)
                {
                    if (jumpsLeft > 0)
                    {
                        verticalVelocity = jumpForce;
                        PlayJumpSound();
                        isGrounded = false;
                        coyoteTimer = 0f;
                        jumpBufferTimer = 0f;
                        jumpsLeft--;
                    }
                    else
                    {
                        jumpBufferTimer = 0f;
                    }
                }
            }
            else
            {
                transform.position += new Vector3(0, yMovement, 0);
            }
        }
        else if (yMovement > 0f)
        {
            transform.position += new Vector3(0, yMovement, 0);
        }
        else if (isGrounded && currentlyGrounded)
        {
            // Snap to ground when idle on ground to prevent numeric drift
            Collider col = GetComponent<Collider>();
            float extentsY = 0.5f * transform.localScale.y;
            transform.position = new Vector3(transform.position.x, groundHit.point.y + extentsY, transform.position.z);
        }

        // 2. Handle rotation (direct WASD key inputs with interrupt/overlap capability)
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown("w"))
        {
            TriggerRotation(new Vector3(1, 0, 0));
        }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown("s"))
        {
            TriggerRotation(new Vector3(-1, 0, 0));
        }
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown("a"))
        {
            TriggerRotation(new Vector3(0, 0, 1));
        }
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown("d"))
        {
            TriggerRotation(new Vector3(0, 0, -1));
        }
    }

    void FixedUpdate()
    {
        if (rb != null && !rb.isKinematic)
        {
            if (rb.linearVelocity.y < 0)
            {
                rb.linearVelocity += Vector3.up * customGravity * (fallMultiplier - 1) * Time.fixedDeltaTime;
            }
        }
    }

    private void TriggerRotation(Vector3 axis)
    {
        if (isRotating && rotationCoroutine != null)
        {
            StopCoroutine(rotationCoroutine);
        }

        // Calculate nearest grid-aligned rotation to prevent cumulative misalignment
        Vector3 euler = transform.rotation.eulerAngles;
        float rx = Mathf.Round(euler.x / 90f) * 90f;
        float ry = Mathf.Round(euler.y / 90f) * 90f;
        float rz = Mathf.Round(euler.z / 90f) * 90f;
        Quaternion baseRotation = Quaternion.Euler(rx, ry, rz);

        // Calculate target rotation from the aligned base
        targetRotation = Quaternion.AngleAxis(90f, axis) * baseRotation;

        rotationCoroutine = StartCoroutine(RotateCube(axis));
    }

    private IEnumerator RotateCube(Vector3 axis)
    {
        isRotating = true;

        Quaternion startRotation = transform.rotation;
        float duration = 90f / rotationSpeed;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            transform.rotation = Quaternion.Slerp(startRotation, targetRotation, smoothT);
            yield return null;
        }

        transform.rotation = targetRotation;
        isRotating = false;
        rotationCoroutine = null;
    }

    private void HandleMenuDragRotation()
    {
        if (Input.GetMouseButtonDown(0))
        {
            lastMousePosition = Input.mousePosition;
        }
        else if (Input.GetMouseButton(0))
        {
            // Do not rotate if dragging on the left side of the screen where buttons are
            // Buttons occupy leftMargin (80) + btnWidth (260) = 340 width, plus safety padding
            if (Input.mousePosition.x < 360f)
            {
                return;
            }

            Vector3 delta = Input.mousePosition - lastMousePosition;
            lastMousePosition = Input.mousePosition;

            // X drag rotates around world Y axis (yaw)
            // Y drag rotates around world X axis (pitch)
            // Adjust signs so dragging mimics dragging the sphere/cube's surface
            float rotationY = -delta.x * dragSensitivity;
            float rotationX = delta.y * dragSensitivity;

            // Rotate relative to world axes to make camera-relative dragging intuitive
            transform.Rotate(Vector3.up, rotationY, Space.World);
            transform.Rotate(Vector3.right, rotationX, Space.World);
        }
    }

    private IEnumerator SmoothResetRotation(Quaternion targetRot, float duration)
    {
        float elapsed = 0f;
        Quaternion startRot = transform.rotation;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Smooth S-curve transition
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            
            transform.rotation = Quaternion.Slerp(startRot, targetRot, smoothT);
            SnapToGround();
            yield return null;
        }

        transform.rotation = targetRot;
        SnapToGround();
    }

    private void Shoot()
    {
        if (colScript == null || balls <= 0) return;

        PlayShootSound();
        balls--;
        SpawnSingleBullet(Vector3.forward, 0f);
    }

    private void SpawnSingleBullet(Vector3 direction, float angleOffsetDeg)
    {
        Color bulletColor = isBlackPowerActive ? Color.black : colScript.GetFaceColor(Vector3.forward);

        Quaternion rotationOffset = Quaternion.Euler(0, angleOffsetDeg, 0);
        Vector3 finalDirection = rotationOffset * direction;

        // Point-blank / Close range check using SphereCast
        RaycastHit hit;
        Vector3 castOrigin = transform.position + finalDirection * 0.51f;
        if (Physics.SphereCast(castOrigin, 0.45f, finalDirection, out hit, 2.5f))
        {
            Obstacle obstacle = hit.collider.GetComponent<Obstacle>();
            if (obstacle == null)
            {
                obstacle = hit.collider.GetComponentInParent<Obstacle>();
            }
            if (obstacle != null)
            {
                if (bulletColor == Color.black || ColorsMatch(bulletColor, obstacle.obstacleColor))
                {
                    AddBalls(2);
                    PlayShatterSound();

                    CameraController cam = FindAnyObjectByType<CameraController>();
                    if (cam != null)
                    {
                        cam.TriggerShake(0.2f, 0.15f);
                    }

                    obstacle.ShatterAndDestroy();
                }
                return;
            }
        }

        // Instantiate long-range bullet
        GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bullet.transform.position = transform.position + finalDirection * 0.8f;
        bullet.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);

        Bullet bulletComp = bullet.AddComponent<Bullet>();
        bulletComp.Initialize(bulletColor, bullet.transform.position, cachedSpawner, bulletSpeed, finalDirection);

        Renderer cubeRenderer = GetComponent<Renderer>();
        Renderer bulletRenderer = bullet.GetComponent<Renderer>();
        if (bulletRenderer != null && cubeRenderer != null)
        {
            Material bulletMaterial = new Material(cubeRenderer.sharedMaterial);
            bulletMaterial.mainTexture = null;
            if (bulletMaterial.HasProperty("_BaseMap")) bulletMaterial.SetTexture("_BaseMap", null);
            if (bulletMaterial.HasProperty("_EmissionMap")) bulletMaterial.SetTexture("_EmissionMap", null);
            if (bulletMaterial.HasProperty("_EmissiveColorMap")) bulletMaterial.SetTexture("_EmissiveColorMap", null);
            
            bulletMaterial.color = bulletColor;
            if (bulletMaterial.HasProperty("_BaseColor"))
                bulletMaterial.SetColor("_BaseColor", bulletColor);
            if (bulletMaterial.HasProperty("_Color"))
                bulletMaterial.SetColor("_Color", bulletColor);

            if (bulletMaterial.HasProperty("_EmissionColor"))
            {
                bulletMaterial.EnableKeyword("_EMISSION");
                bulletMaterial.SetColor("_EmissionColor", bulletColor * 2.2f);
            }
            
            bulletRenderer.material = bulletMaterial;
        }

        Rigidbody bulletRb = bullet.AddComponent<Rigidbody>();
        bulletRb.isKinematic = true;
        bulletRb.useGravity = false;

        Collider playerCol = GetComponent<Collider>();
        Collider bulletCol = bullet.GetComponent<Collider>();
        if (bulletCol != null) bulletCol.isTrigger = true;
        if (playerCol != null && bulletCol != null) Physics.IgnoreCollision(playerCol, bulletCol);

        Destroy(bullet, bulletLifetime);
    }



    private void TriggerVictory()
    {
        if (isVictory) return;
        isVictory = true;
        CheckAndSaveHighScore();
        ShowNotification("🎉 STAGE COMPLETE! VICTORY! 🎉", new Color(0.95f, 0.85f, 0.3f));
        PlayCollectSound();
    }

    public void AddBalls(int amount)
    {
        balls += amount;
    }

    public void TakeDamage(int damage)
    {
        int oldHp = hp;
        hp = Mathf.Max(hp - damage, 0);
        PlayDamageSound();

        if (hp <= 0 && oldHp > 0)
        {
            CheckAndSaveHighScore();
        }
    }

    private void CheckAndSaveHighScore()
    {
        int currentScoreInt = Mathf.FloorToInt(score);
        int oldHighScore = PlayerPrefs.GetInt("HighScore", 0);
        if (currentScoreInt > oldHighScore)
        {
            PlayerPrefs.SetInt("HighScore", currentScoreInt);
            PlayerPrefs.Save();
            highScore = currentScoreInt;
            ShowNotification("NEW HIGH SCORE!", new Color(0.95f, 0.85f, 0.3f));
        }
    }

    public void CollectPowerUp(PowerUpType type)
    {
        PlayCollectSound();
        if (type == PowerUpType.Health)
        {
            hp = Mathf.Min(hp + 10, maxHp);
            ShowNotification("+10 HEALTH!", Color.green);
        }
        else if (type == PowerUpType.BlackCube)
        {
            ActivateBlackPower();
            ShowNotification("BLACK HOLE POWER!", Color.black);
        }
        else if (type == PowerUpType.Jump)
        {
            jumpsLeft += 3;
            ShowNotification("+3 JUMPS!", Color.cyan);
        }
    }

    private void ActivateBlackPower()
    {
        if (playerRenderer == null) playerRenderer = GetComponent<Renderer>();

        if (!isBlackPowerActive)
        {
            if (playerRenderer != null && playerRenderer.material != null)
            {
                originalTexture = playerRenderer.material.mainTexture;
                originalMaterialColor = playerRenderer.material.HasProperty("_BaseColor") ? 
                    playerRenderer.material.GetColor("_BaseColor") : playerRenderer.material.color;

                playerRenderer.material.mainTexture = null;
                playerRenderer.material.color = new Color(0.05f, 0.05f, 0.05f); // Solid charcoal black
                if (playerRenderer.material.HasProperty("_BaseColor"))
                    playerRenderer.material.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.05f));

                // Disable emission temporarily so the black power state doesn't glow neon
                if (playerRenderer.material.HasProperty("_EmissionColor"))
                {
                    playerRenderer.material.DisableKeyword("_EMISSION");
                }
            }
        }

        isBlackPowerActive = true;
        blackPowerTimer = 10f;
    }

    private void DeactivateBlackPower()
    {
        isBlackPowerActive = false;
        if (playerRenderer != null && playerRenderer.material != null)
        {
            playerRenderer.material.mainTexture = originalTexture;
            playerRenderer.material.color = originalMaterialColor;
            if (playerRenderer.material.HasProperty("_BaseColor"))
                playerRenderer.material.SetColor("_BaseColor", originalMaterialColor);

            // Re-enable emission for glowing neon borders and symbols
            if (playerRenderer.material.HasProperty("_EmissionColor"))
            {
                playerRenderer.material.EnableKeyword("_EMISSION");
            }
        }
    }

    private void ShowNotification(string text, Color color)
    {
        notificationText = text;
        notificationTimer = 2.0f; // Display for 2 seconds
        notificationColor = color;
    }

    void OnGUI()
    {
        // Only draw HUD when the active scene is the actual game scene (SampleScene)
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "SampleScene")
        {
            return;
        }

        if (isLoadingScreen)
        {
            // Draw black background
            Color originalGuiColor = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

            // Timings (driven directly by OpeningMusic audio playback position for 100% sample-exact sync!)
            float alphaS = 0f;
            float alphaK = 0f;
            float alphaTUDIO = 0f;

            if (openingAudioSource != null && openingAudioSource.isPlaying)
            {
                float audioTime = openingAudioSource.time;
                float drop0 = animStartS - 1.0f;
                float drop1 = animStartK - 1.0f;
                float drop2 = animStartTUDIO - 1.0f;

                if (audioTime >= drop0) alphaS = Mathf.Clamp01((audioTime - drop0) / 0.15f);
                if (audioTime >= drop1) alphaK = Mathf.Clamp01((audioTime - drop1) / 0.15f);
                if (audioTime >= drop2) alphaTUDIO = Mathf.Clamp01((audioTime - drop2) / 0.15f);
            }
            else
            {
                if (loadingTimer > animStartS) alphaS = Mathf.Clamp01((loadingTimer - animStartS) / 0.3f);
                if (loadingTimer > animStartK) alphaK = Mathf.Clamp01((loadingTimer - animStartK) / 0.3f);
                if (loadingTimer > animStartTUDIO) alphaTUDIO = Mathf.Clamp01((loadingTimer - animStartTUDIO) / 0.3f);
            }

            // Fade out everyone collectively at the end
            float fadeOutStart = loadingDuration - 1.5f;
            if (loadingTimer > fadeOutStart)
            {
                float fadeOut = Mathf.Clamp01((loadingDuration - loadingTimer) / 1.5f);
                alphaS *= fadeOut;
                alphaK *= fadeOut;
                alphaTUDIO *= fadeOut;
            }

            // Fonts & Styles
            if (cachedLogoSStyle == null)
            {
                cachedLogoSStyle = new GUIStyle();
                cachedLogoSStyle.fontSize = 180;
                cachedLogoSStyle.fontStyle = FontStyle.Bold;
                cachedLogoSStyle.alignment = TextAnchor.MiddleCenter;
                cachedLogoSStyle.normal.textColor = Color.white; // Added to fix black text
            }

            if (cachedLogoKStyle == null)
            {
                cachedLogoKStyle = new GUIStyle(cachedLogoSStyle);
                cachedLogoKStyle.fontSize = 90;
                cachedLogoKStyle.alignment = TextAnchor.MiddleLeft;
                cachedLogoKStyle.normal.textColor = Color.white;
            }

            if (cachedLogoTStyle == null)
            {
                cachedLogoTStyle = new GUIStyle(cachedLogoSStyle);
                cachedLogoTStyle.fontSize = 90;
                cachedLogoTStyle.alignment = TextAnchor.MiddleLeft;
                cachedLogoTStyle.normal.textColor = Color.white;
            }

            float cx = Screen.width / 2f;
            float cy = Screen.height / 2f;
            float shiftX = -80f; // Shifted further left to balance the wider layout

            // Draw K (fades in 1s-2s) - Pushed right to cx + 40, moved up to cy - 80
            GUI.color = new Color(0.7f, 0.05f, 0.05f, alphaK); 
            GUI.Label(new Rect(cx + 40 + shiftX, cy - 80, 100, 100), "K", cachedLogoKStyle);

            // Draw TUDIO (fades in 2s-3s) - Pushed right to cx + 40, moved up to cy + 5
            GUI.color = new Color(1f, 1f, 1f, alphaTUDIO); 
            GUI.Label(new Rect(cx + 40 + shiftX, cy + 5, 300, 100), "TUDIO", cachedLogoTStyle);

            // Draw S (fades in 0s-1s) - Drawn last to be in front
            GUI.color = new Color(0.7f, 0.05f, 0.05f, alphaS); 
            GUI.Label(new Rect(cx - 100 + shiftX, cy - 100, 150, 200), "S", cachedLogoSStyle);

            GUI.color = originalGuiColor;
            return;
        }

        // 1. Draw Wukong-style atmospheric Start Menu
        if (!hasStarted)
        {
            // Title Style (sleek, modern, clean)
            if (cachedStartMenuTitleStyle == null)
            {
                cachedStartMenuTitleStyle = new GUIStyle();
                cachedStartMenuTitleStyle.fontSize = 58;
                cachedStartMenuTitleStyle.fontStyle = FontStyle.Bold;
                cachedStartMenuTitleStyle.normal.textColor = new Color(0.95f, 0.85f, 0.3f, 0.95f); // Premium gold
                cachedStartMenuTitleStyle.alignment = TextAnchor.MiddleLeft;
            }

            if (cachedStartMenuTitleShadow == null)
            {
                cachedStartMenuTitleShadow = new GUIStyle(cachedStartMenuTitleStyle);
                cachedStartMenuTitleShadow.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            }

            // Left-aligned margin
            float leftMargin = 80f;

            // Draw Title
            GUI.Label(new Rect(leftMargin + 3, Screen.height * 0.22f + 3, 500, 80), "CUBY RUNNER", cachedStartMenuTitleShadow);
            GUI.Label(new Rect(leftMargin, Screen.height * 0.22f, 500, 80), "CUBY RUNNER", cachedStartMenuTitleStyle);

            if (cachedStartMenuSubStyle == null)
            {
                cachedStartMenuSubStyle = new GUIStyle();
                cachedStartMenuSubStyle.fontSize = 15;
                cachedStartMenuSubStyle.fontStyle = FontStyle.Bold;
                cachedStartMenuSubStyle.normal.textColor = new Color(0.95f, 0.85f, 0.3f, 0.9f); // Gold
                cachedStartMenuSubStyle.alignment = TextAnchor.MiddleRight;
                cachedStartMenuSubStyle.richText = true;
            }
            GUIStyle smallShadow = new GUIStyle(cachedStartMenuSubStyle);
            smallShadow.normal.textColor = Color.black;
            GUI.Label(new Rect(Screen.width - 272, 32, 240, 30), $"HIGH SCORE: {highScore}", smallShadow);
            GUI.Label(new Rect(Screen.width - 270, 30, 240, 30), $"HIGH SCORE: <color=yellow>{highScore}</color>", cachedStartMenuSubStyle);

            // Use cached textures if they exist, otherwise create them
            if (btnNormalTex == null)
            {
                btnNormalTex = new Texture2D(1, 1);
                btnNormalTex.SetPixel(0, 0, new Color(0.12f, 0.12f, 0.12f, 0.6f)); // Dark semi-transparent
                btnNormalTex.Apply();
            }

            if (btnHoverTex == null)
            {
                btnHoverTex = new Texture2D(1, 1);
                btnHoverTex.SetPixel(0, 0, new Color(0.95f, 0.85f, 0.3f, 0.75f)); // Gold hover color
                btnHoverTex.Apply();
            }

            // Elegant Button Styles
            if (cachedStartMenuBtnStyle == null)
            {
                cachedStartMenuBtnStyle = new GUIStyle();
                cachedStartMenuBtnStyle.fontSize = 18;
                cachedStartMenuBtnStyle.fontStyle = FontStyle.Bold;
                cachedStartMenuBtnStyle.alignment = TextAnchor.MiddleLeft;
                cachedStartMenuBtnStyle.padding = new RectOffset(35, 0, 0, 0);
                
                // Text color normal vs hover
                cachedStartMenuBtnStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f, 0.9f);
                cachedStartMenuBtnStyle.normal.background = btnNormalTex;
                
                cachedStartMenuBtnStyle.hover.textColor = new Color(0.08f, 0.08f, 0.08f, 1.0f);
                cachedStartMenuBtnStyle.hover.background = btnHoverTex;
            }

            float btnWidth = 260f;
            float btnHeight = 50f;

            // PLAY button on the left
            if (GUI.Button(new Rect(leftMargin, Screen.height * 0.44f, btnWidth, btnHeight), "PLAY GAME", cachedStartMenuBtnStyle))
            {
                isTransitioning = true;
                
                // Snap/Slerp the cube rotation smoothly to its nearest 90-degree alignment
                Vector3 euler = transform.rotation.eulerAngles;
                float rx = Mathf.Round(euler.x / 90f) * 90f;
                float ry = Mathf.Round(euler.y / 90f) * 90f;
                float rz = Mathf.Round(euler.z / 90f) * 90f;
                Quaternion flatTargetRotation = Quaternion.Euler(rx, ry, rz);
                StartCoroutine(SmoothResetRotation(flatTargetRotation, 1.8f));

                // Find camera and begin cinematic zoom transition
                CameraController cam = FindAnyObjectByType<CameraController>();
                
                if (openingAudioSource != null && openingAudioSource.isPlaying)
                {
                    openingAudioSource.Stop();
                }

                if (cam != null)
                {
                    cam.StartTransition(() =>
                    {
                        // Transition complete, enable game elements
                        hasStarted = true;
                        isTransitioning = false;
                        hp = maxHp;
                        balls = startBalls;
                        if (bgmSource != null && !bgmSource.isPlaying) bgmSource.Play();
                    });
                }
                    else
                {
                    // Fallback in case camera component is missing
                    hasStarted = true;
                    isTransitioning = false;
                    hp = maxHp;
                    balls = startBalls;
                    if (bgmSource != null && !bgmSource.isPlaying) bgmSource.Play();
                }
            }

            // 2. Draw Instructions Panel on the right
            float rightMargin = 80f;
            float panelWidth = 440f;
            float panelX = Screen.width - panelWidth - rightMargin;
            float panelY = Screen.height * 0.18f;
            float panelHeight = Screen.height * 0.68f;

            // Draw panel background
            Color origColor = GUI.color;
            GUI.color = new Color(0.06f, 0.06f, 0.06f, 0.88f); // Cyberpunk charcoal
            GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, panelHeight), Texture2D.whiteTexture);
            
            // Draw neon border
            GUI.color = new Color(0.95f, 0.85f, 0.3f, 0.8f); // Neon gold border
            float borderThickness = 2f;
            GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, borderThickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(panelX, panelY + panelHeight - borderThickness, panelWidth, borderThickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(panelX, panelY, borderThickness, panelHeight), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(panelX + panelWidth - borderThickness, panelY, borderThickness, panelHeight), Texture2D.whiteTexture);
            GUI.color = origColor;

            // Initialize instruction styles
            if (cachedInstHeaderStyle == null)
            {
                cachedInstHeaderStyle = new GUIStyle();
                cachedInstHeaderStyle.fontSize = 20;
                cachedInstHeaderStyle.fontStyle = FontStyle.Bold;
                cachedInstHeaderStyle.normal.textColor = new Color(0.95f, 0.85f, 0.3f, 0.95f); // Gold
                cachedInstHeaderStyle.alignment = TextAnchor.MiddleCenter;
            }
            if (cachedInstSubHeaderStyle == null)
            {
                cachedInstSubHeaderStyle = new GUIStyle();
                cachedInstSubHeaderStyle.fontSize = 14;
                cachedInstSubHeaderStyle.fontStyle = FontStyle.Bold;
                cachedInstSubHeaderStyle.normal.textColor = new Color(0.2f, 0.9f, 0.9f, 0.95f); // Neon Cyan
                cachedInstSubHeaderStyle.alignment = TextAnchor.MiddleLeft;
            }
            if (cachedInstBodyStyle == null)
            {
                cachedInstBodyStyle = new GUIStyle();
                cachedInstBodyStyle.fontSize = 12;
                cachedInstBodyStyle.wordWrap = true;
                cachedInstBodyStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f, 0.95f); // Light grey
                cachedInstBodyStyle.alignment = TextAnchor.MiddleLeft;
            }
            if (cachedInstControlKeyStyle == null)
            {
                cachedInstControlKeyStyle = new GUIStyle();
                cachedInstControlKeyStyle.fontSize = 12;
                cachedInstControlKeyStyle.fontStyle = FontStyle.Bold;
                cachedInstControlKeyStyle.normal.textColor = new Color(0.95f, 0.85f, 0.3f, 0.95f); // Gold keys
                cachedInstControlKeyStyle.alignment = TextAnchor.MiddleLeft;
            }
            if (cachedInstPowerNameStyle == null)
            {
                cachedInstPowerNameStyle = new GUIStyle();
                cachedInstPowerNameStyle.fontSize = 12;
                cachedInstPowerNameStyle.fontStyle = FontStyle.Bold;
                cachedInstPowerNameStyle.normal.textColor = Color.white;
                cachedInstPowerNameStyle.alignment = TextAnchor.MiddleLeft;
            }

            float yOffset = panelY + 18f;

            // Draw Header
            GUI.Label(new Rect(panelX, yOffset, panelWidth, 25), "HOW TO PLAY", cachedInstHeaderStyle);
            yOffset += 32f;

            // Section 1: Core Game Rules
            GUI.Label(new Rect(panelX + 25, yOffset, panelWidth - 50, 18), "MISSION RULES", cachedInstSubHeaderStyle);
            yOffset += 20f;

            GUI.Label(new Rect(panelX + 25, yOffset, panelWidth - 50, 32), "• Obstacles are only destroyed when shot with the color matching the FRONT FACE of your cube.", cachedInstBodyStyle);
            yOffset += 36f;

            GUI.Label(new Rect(panelX + 25, yOffset, panelWidth - 50, 18), "• Jumps are limited! Keep an eye on your jump meter.", cachedInstBodyStyle);
            yOffset += 24f;

            // Section 2: Controls
            GUI.Label(new Rect(panelX + 25, yOffset, panelWidth - 50, 18), "CUBY CONTROLS", cachedInstSubHeaderStyle);
            yOffset += 20f;

            string[,] controls = new string[,]
            {
                { "Q", "Shoot Projectile" },
                { "Left / Right", "Change Lanes / Strafe" },
                { "W / A / S / D", "Roll Cube (Change Front Color)" },
                { "Space", "Jump (Press in air to Fast Fall)" }
            };

            for (int i = 0; i < 4; i++)
            {
                GUI.Label(new Rect(panelX + 25, yOffset, 120, 18), controls[i, 0], cachedInstControlKeyStyle);
                GUI.Label(new Rect(panelX + 145, yOffset, panelWidth - 170, 18), controls[i, 1], cachedInstBodyStyle);
                yOffset += 18f;
            }
            yOffset += 6f;

            // Section 3: Power-ups
            GUI.Label(new Rect(panelX + 25, yOffset, panelWidth - 50, 18), "POWER CORE INJECTORS", cachedInstSubHeaderStyle);
            yOffset += 20f;

            // Power 1: Health
            Color prevGuiColor = GUI.color;
            GUI.color = new Color(0.9f, 0.15f, 0.15f, 0.95f);
            GUI.Label(new Rect(panelX + 25, yOffset, 30, 18), "[+]", cachedInstControlKeyStyle);
            GUI.color = prevGuiColor;
            GUI.Label(new Rect(panelX + 55, yOffset, 80, 18), "Nano-Repair", cachedInstPowerNameStyle);
            GUI.Label(new Rect(panelX + 145, yOffset, panelWidth - 170, 18), "Restores 10 HP", cachedInstBodyStyle);
            yOffset += 18f;

            // Power 2: Jump
            GUI.color = new Color(0.2f, 0.9f, 0.9f, 0.95f);
            GUI.Label(new Rect(panelX + 25, yOffset, 30, 18), "[^]", cachedInstControlKeyStyle);
            GUI.color = prevGuiColor;
            GUI.Label(new Rect(panelX + 55, yOffset, 80, 18), "Thruster Fuel", cachedInstPowerNameStyle);
            GUI.Label(new Rect(panelX + 145, yOffset, panelWidth - 170, 18), "Adds +3 Jumps", cachedInstBodyStyle);
            yOffset += 18f;



            return;
        }

        // Draw standard HUD only when the transition is finished and gameplay is active
        if (isTransitioning) return;



        // 2. HUD Style
        if (cachedHudBaseStyle == null)
        {
            cachedHudBaseStyle = new GUIStyle();
            cachedHudBaseStyle.fontSize = 24;
            cachedHudBaseStyle.normal.textColor = Color.white;
            cachedHudBaseStyle.fontStyle = FontStyle.Bold;
            cachedHudBaseStyle.alignment = TextAnchor.MiddleLeft;
        }

        // Draw shadow/outline for readability
        if (cachedHudShadowStyle == null)
        {
            cachedHudShadowStyle = new GUIStyle(cachedHudBaseStyle);
            cachedHudShadowStyle.normal.textColor = Color.black;
            cachedHudShadowStyle.alignment = TextAnchor.MiddleLeft;
        }

        // Dark Souls style HP Bar
        float barWidth = 350f; // Long health bar
        float barHeight = 16f; // Relatively thin
        float barX = 30f;
        float barY = 30f;

        // Center pulse the HP bar scale
        float pWidth = barWidth * hpPulseScale;
        float pHeight = barHeight * hpPulseScale;
        float offsetX = (pWidth - barWidth) / 2f;
        float offsetY = (pHeight - barHeight) / 2f;
        float drawX = barX - offsetX;
        float drawY = barY - offsetY;
        
        Color originalColor = GUI.color;

        // Border outline (dark gray/metallic)
        GUI.color = new Color(0.3f, 0.3f, 0.3f, 1f);
        GUI.DrawTexture(new Rect(drawX - 2, drawY - 2, pWidth + 4, pHeight + 4), Texture2D.whiteTexture);

        // Background (empty health)
        GUI.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        GUI.DrawTexture(new Rect(drawX, drawY, pWidth, pHeight), Texture2D.whiteTexture);
        
        // Foreground (current health)
        if (hp > 0)
        {
            float currentBarWidth = pWidth * ((float)hp / maxHp);
            GUI.color = new Color(0.65f, 0.15f, 0.15f, 1f); // Crimson red
            GUI.DrawTexture(new Rect(drawX, drawY, currentBarWidth, pHeight), Texture2D.whiteTexture);
        }
        
        GUI.color = originalColor;

        cachedHudBaseStyle.richText = true;
        cachedHudShadowStyle.richText = true;

        // Ball Count Label (with pulse)
        if (cachedHudBallStyle == null)
        {
            cachedHudBallStyle = new GUIStyle(cachedHudBaseStyle);
        }
        cachedHudBallStyle.fontSize = (int)(cachedHudBaseStyle.fontSize * ballsPulseScale);

        if (cachedHudBallShadowStyle == null)
        {
            cachedHudBallShadowStyle = new GUIStyle(cachedHudShadowStyle);
        }
        cachedHudBallShadowStyle.fontSize = (int)(cachedHudShadowStyle.fontSize * ballsPulseScale);

        if (cachedBallsVal != balls)
        {
            cachedBallsVal = balls;
            cachedBallsStr = "BALLS: " + balls;
            cachedBallsColorStr = "BALLS: <color=" + (balls <= 5 ? "red" : "yellow") + ">" + balls + "</color>";
        }

        GUI.Label(new Rect(32, 72, 350, 50), cachedBallsStr, cachedHudBallShadowStyle);
        GUI.Label(new Rect(30, 70, 350, 50), cachedBallsColorStr, cachedHudBallStyle);

        // Jump Count Label (with pulse)
        if (cachedHudJumpStyle == null)
        {
            cachedHudJumpStyle = new GUIStyle(cachedHudBaseStyle);
        }
        cachedHudJumpStyle.fontSize = (int)(cachedHudBaseStyle.fontSize * jumpsPulseScale);

        if (cachedHudJumpShadowStyle == null)
        {
            cachedHudJumpShadowStyle = new GUIStyle(cachedHudShadowStyle);
        }
        cachedHudJumpShadowStyle.fontSize = (int)(cachedHudShadowStyle.fontSize * jumpsPulseScale);

        if (cachedJumpsVal != jumpsLeft)
        {
            cachedJumpsVal = jumpsLeft;
            cachedJumpsStr = "JUMPS: " + jumpsLeft;
            cachedJumpsColorStr = "JUMPS: <color=" + (jumpsLeft <= 3 ? "red" : "cyan") + ">" + jumpsLeft + "</color>";
        }

        GUI.Label(new Rect(252, 72, 350, 50), cachedJumpsStr, cachedHudJumpShadowStyle);
        GUI.Label(new Rect(250, 70, 250, 50), cachedJumpsColorStr, cachedHudJumpStyle);

        // Score Label in top right
        if (cachedHudScoreStyle == null)
        {
            cachedHudScoreStyle = new GUIStyle(cachedHudBaseStyle);
            cachedHudScoreStyle.alignment = TextAnchor.MiddleRight;
        }
        if (cachedHudScoreShadowStyle == null)
        {
            cachedHudScoreShadowStyle = new GUIStyle(cachedHudShadowStyle);
            cachedHudScoreShadowStyle.alignment = TextAnchor.MiddleRight;
        }
        
        int scoreInt = Mathf.FloorToInt(score);
        if (cachedScoreVal != scoreInt || cachedHiScoreVal != highScore)
        {
            cachedScoreVal = scoreInt;
            cachedHiScoreVal = highScore;
            cachedScoreStr = "SCORE: <color=yellow>" + scoreInt + "</color>  (HI: <color=orange>" + highScore + "</color>)";
            cachedScoreShadowStr = "SCORE: " + scoreInt + "  (HI: " + highScore + ")";
        }
        
        GUI.Label(new Rect(Screen.width - 502, 32, 470, 50), cachedScoreShadowStr, cachedHudScoreShadowStyle);
        GUI.Label(new Rect(Screen.width - 500, 30, 470, 50), cachedScoreStr, cachedHudScoreStyle);



        // Draw Active Power Badges / Indicators
        if (hp > 0)
        {
            float powerBadgeY = 118f;

            if (isBlackPowerActive)
            {
                GUI.Label(new Rect(barX + 1, powerBadgeY + 1, 300, 18), $"[BLACK HOLE] ({blackPowerTimer:F1}s)", cachedPowerLabelShadow);
                GUI.Label(new Rect(barX, powerBadgeY, 300, 18), $"<color=#e030e0>[BLACK HOLE] ({blackPowerTimer:F1}s)</color>", cachedPowerLabelStyle);
                powerBadgeY += 18f;
            }
        }

        // Draw Screen Notifications
        if (notificationTimer > 0f && hp > 0)
        {
            if (cachedNotifStyle == null)
            {
                cachedNotifStyle = new GUIStyle();
                cachedNotifStyle.fontSize = 32;
                cachedNotifStyle.fontStyle = FontStyle.Bold;
                cachedNotifStyle.alignment = TextAnchor.MiddleCenter;
            }
            
            // Fade out effect
            float alpha = Mathf.Clamp01(notificationTimer / 0.5f); // Fade out during the last 0.5s
            cachedNotifStyle.normal.textColor = new Color(notificationColor.r, notificationColor.g, notificationColor.b, alpha);
            
            // Outline shadow for readability
            if (cachedNotifShadowStyle == null)
            {
                cachedNotifShadowStyle = new GUIStyle(cachedNotifStyle);
            }
            cachedNotifShadowStyle.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.7f);
            
            float cx = Screen.width / 2f;
            float cy = Screen.height * 0.4f; // slightly above center
            
            GUI.Label(new Rect(cx - 300 + 2, cy - 25 + 2, 600, 50), notificationText, cachedNotifShadowStyle);
            GUI.Label(new Rect(cx - 300, cy - 25, 600, 50), notificationText, cachedNotifStyle);
        }

        // Mobile Touch Controls overlay removed for PC mode

        // Game Over or Stage Complete Victory screen overlay
        if (hp <= 0 || isVictory)
        {
            // Dim background
            if (gameOverDimTex == null)
            {
                gameOverDimTex = new Texture2D(1, 1);
                Color dimColor = isVictory ? new Color(0.05f, 0.15f, 0.2f, 0.88f) : new Color(0.2f, 0.05f, 0.05f, 0.85f);
                gameOverDimTex.SetPixel(0, 0, dimColor);
                gameOverDimTex.Apply();
            }
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), gameOverDimTex);

            if (cachedGameOverStyle == null)
            {
                cachedGameOverStyle = new GUIStyle();
                cachedGameOverStyle.fontSize = 64;
                cachedGameOverStyle.alignment = TextAnchor.MiddleCenter;
                cachedGameOverStyle.fontStyle = FontStyle.Bold;
            }

            if (cachedGameOverShadow == null)
            {
                cachedGameOverShadow = new GUIStyle(cachedGameOverStyle);
                cachedGameOverShadow.normal.textColor = Color.black;
            }

            string titleText = isVictory ? "STAGE COMPLETE!" : "GAME OVER";
            cachedGameOverStyle.normal.textColor = isVictory ? new Color(0.95f, 0.85f, 0.3f) : Color.red;

            GUI.Label(new Rect(2, Screen.height * 0.25f + 2, Screen.width, 100), titleText, cachedGameOverShadow);
            GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, 100), titleText, cachedGameOverStyle);

            if (cachedGameOverScoreStyle == null)
            {
                cachedGameOverScoreStyle = new GUIStyle(cachedHudBaseStyle);
                cachedGameOverScoreStyle.alignment = TextAnchor.MiddleCenter;
                cachedGameOverScoreStyle.fontSize = 26;
                cachedGameOverScoreStyle.normal.textColor = new Color(0.95f, 0.85f, 0.3f, 0.95f);
            }
            
            GUIStyle scoreShadow = new GUIStyle(cachedGameOverScoreStyle);
            scoreShadow.normal.textColor = Color.black;
            
            int currentScoreInt = Mathf.FloorToInt(score);
            bool isNewHigh = currentScoreInt >= highScore && currentScoreInt > 0;
            string hiScoreText = isNewHigh ? 
                $"NEW HIGH SCORE: <color=yellow>{highScore}</color>" : 
                $"HIGH SCORE: <color=orange>{highScore}</color>";
            string hiScoreShadow = isNewHigh ? 
                $"NEW HIGH SCORE: {highScore}" : 
                $"HIGH SCORE: {highScore}";
            
            GUI.Label(new Rect(2, Screen.height * 0.36f + 2, Screen.width, 40), $"FINAL SCORE: {currentScoreInt}  ({hiScoreShadow})", scoreShadow);
            GUI.Label(new Rect(0, Screen.height * 0.36f, Screen.width, 40), $"FINAL SCORE: <color=yellow>{currentScoreInt}</color>  ({hiScoreText})", cachedGameOverScoreStyle);

            if (cachedGameOverBtnStyle == null)
            {
                cachedGameOverBtnStyle = new GUIStyle(GUI.skin.button);
                cachedGameOverBtnStyle.fontSize = 20;
                cachedGameOverBtnStyle.fontStyle = FontStyle.Bold;
            }

            float btnWidth = 220f;
            float btnHeight = 50f;
            float centerX = (Screen.width - btnWidth) / 2f;

            string retryText = isVictory ? "PLAY AGAIN" : "RETRY";
            if (GUI.Button(new Rect(centerX, Screen.height * 0.45f, btnWidth, btnHeight), retryText, cachedGameOverBtnStyle))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("SampleScene");
            }

            if (GUI.Button(new Rect(centerX, Screen.height * 0.58f, btnWidth, btnHeight), "MAIN MENU", cachedGameOverBtnStyle))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("SampleScene");
            }
        }

        // Force clear stuck events in WebGL
        if (Event.current != null && Event.current.type == EventType.Used)
        {
            Event.current.Use();
        }
    }

    private Texture2D CreateCircleTexture(int size, Color borderColor, Color fillColor, float borderWidth = 3f)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        float center = size / 2f;
        float radius = center - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center, center));

                if (dist > radius)
                {
                    float alpha = Mathf.Clamp01(1f - (dist - radius));
                    pixels[y * size + x] = new Color(0f, 0f, 0f, 0f);
                }
                else
                {
                    bool isBorder = dist > (radius - borderWidth);
                    pixels[y * size + x] = isBorder ? borderColor : fillColor;
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private Texture2D dpadDiskTex;
    private Texture2D moveNormalTex;
    private Texture2D moveActiveTex;
    private Texture2D rotNormalTex;
    private Texture2D rotActiveTex;
    private Texture2D jumpNormalTex;
    private Texture2D jumpActiveTex;
    private Texture2D shootNormalTex;
    private Texture2D shootActiveTex;

    private void DrawMobileTouchControls()
    {
        // On-screen phone touch buttons removed for PC-only mode
    }

    private bool ColorsMatch(Color c1, Color c2)
    {
        if (c1 == Color.clear || c2 == Color.clear)
            return false;

        // Simple tolerance check for RGB color matching (increased to 0.2f to prevent precision issues on mobile/WebGL)
        return Mathf.Abs(c1.r - c2.r) < 0.2f &&
               Mathf.Abs(c1.g - c2.g) < 0.2f &&
               Mathf.Abs(c1.b - c2.b) < 0.2f;
    }

    // Procedural 8-bit Synthesizer Sound Generators
    private AudioClip CreateLaserClip()
    {
        float duration = 0.12f;
        int sampleRate = 22050;
        int sampleCount = (int)(duration * sampleRate);
        float[] data = new float[sampleCount];
        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(1200f, 250f, t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            float envelope = 1f - t;
            float sine = Mathf.Sin(phase);
            float sqr = sine > 0f ? 1f : -1f;
            data[i] = Mathf.Lerp(sine, sqr, 0.3f) * envelope * 0.25f;
        }
        AudioClip clip = AudioClip.Create("ShootSFX", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateJumpClip()
    {
        float duration = 0.16f;
        int sampleRate = 22050;
        int sampleCount = (int)(duration * sampleRate);
        float[] data = new float[sampleCount];
        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(180f, 750f, t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            float envelope = 1f - t;
            float sine = Mathf.Sin(phase);
            data[i] = sine * envelope * 0.3f;
        }
        AudioClip clip = AudioClip.Create("JumpSFX", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateCollectClip()
    {
        float duration = 0.35f;
        int sampleRate = 22050;
        int sampleCount = (int)(duration * sampleRate);
        float[] data = new float[sampleCount];
        float phase = 0f;
        float[] notes = new float[] { 523.25f, 659.25f, 783.99f, 1046.50f };
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            int noteIdx = Mathf.Clamp((int)(t * 4f), 0, 3);
            float freq = notes[noteIdx];
            phase += 2f * Mathf.PI * freq / sampleRate;
            float noteT = (t * 4f) % 1.0f;
            float envelope = Mathf.Max(0f, 1.0f - noteT * 0.5f) * (1f - t * 0.3f);
            float sine = Mathf.Sin(phase);
            float sqr = sine > 0f ? 1f : -1f;
            data[i] = sqr * envelope * 0.12f;
        }
        AudioClip clip = AudioClip.Create("CollectSFX", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateDamageClip()
    {
        float duration = 0.45f;
        int sampleRate = 22050;
        int sampleCount = (int)(duration * sampleRate);
        float[] data = new float[sampleCount];
        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(130f, 30f, t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            float noise = Random.Range(-1.0f, 1.0f);
            float sine = Mathf.Sin(phase);
            float mix = (noise * 0.55f + sine * 0.45f) * (1f - t);
            data[i] = mix * 0.35f;
        }
        AudioClip clip = AudioClip.Create("DamageSFX", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateShatterClip()
    {
        float duration = 0.22f;
        int sampleRate = 22050;
        int sampleCount = (int)(duration * sampleRate);
        float[] data = new float[sampleCount];
        float phase1 = 0f;
        float phase2 = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq1 = Mathf.Lerp(600f, 120f, t);
            float freq2 = Mathf.Lerp(900f, 250f, t);
            phase1 += 2f * Mathf.PI * freq1 / sampleRate;
            phase2 += 2f * Mathf.PI * freq2 / sampleRate;
            float noise = Random.Range(-1.0f, 1.0f);
            float synth = (Mathf.Sin(phase1) + Mathf.Sin(phase2) * 0.5f);
            float mix = (synth * 0.25f + noise * 0.75f) * (1f - t);
            data[i] = mix * 0.35f;
        }
        AudioClip clip = AudioClip.Create("ShatterSFX", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Play SFX triggers
    public void PlayShootSound()
    {
        if (sfxSource != null && shootClip != null)
            sfxSource.PlayOneShot(shootClip);
    }

    public void PlayJumpSound()
    {
        if (sfxSource != null && jumpClip != null)
            sfxSource.PlayOneShot(jumpClip);
    }

    public void PlayCollectSound()
    {
        if (sfxSource != null && collectClip != null)
            sfxSource.PlayOneShot(collectClip);
    }

    public void PlayDamageSound()
    {
        if (sfxSource != null && damageClip != null)
            sfxSource.PlayOneShot(damageClip);
    }

    public void PlayShatterSound()
    {
        if (sfxSource != null && shatterClip != null)
            sfxSource.PlayOneShot(shatterClip);
    }

    private void OnDestroy()
    {

        if (btnNormalTex != null) Destroy(btnNormalTex);
        if (btnHoverTex != null) Destroy(btnHoverTex);
        if (gameOverDimTex != null) Destroy(gameOverDimTex);
        if (loadingFont != null) Destroy(loadingFont);
        if (startMenuFont != null) Destroy(startMenuFont);
        if (powerLabelFont != null) Destroy(powerLabelFont);
        if (notifFont != null) Destroy(notifFont);

        if (shootClip != null) Destroy(shootClip);
        if (jumpClip != null) Destroy(jumpClip);
        if (collectClip != null) Destroy(collectClip);
        if (damageClip != null) Destroy(damageClip);
        if (shatterClip != null) Destroy(shatterClip);
        
        if (smokeSystem != null)
        {
            var psr = smokeSystem.GetComponent<ParticleSystemRenderer>();
            if (psr != null && psr.material != null)
            {
                Destroy(psr.material);
            }
        }
    }
}
