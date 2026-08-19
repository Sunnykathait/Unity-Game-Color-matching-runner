using System.Collections.Generic;
using UnityEngine;

public class GroundSpawner : MonoBehaviour
{
    [Header("Endless Scroll Settings")]
    [Tooltip("The speed at which the ground moves backward relative to the player.")]
    [SerializeField] private float scrollSpeed = 20f;

    [Tooltip("Number of active ground chunks to keep in the scene.")]
    [SerializeField] private int activeChunksCount = 10;

    [Tooltip("Length of each ground chunk segment.")]
    [SerializeField] private float chunkLength = 30f;

    [Tooltip("Width of the running path.")]
    [SerializeField] private float chunkWidth = 6f;

    [Tooltip("Thickness of the ground path.")]
    [SerializeField] private float chunkHeight = 0.5f;

    [Tooltip("Prefab of the fog particles used to fade out the ground spawning horizon.")]
    [SerializeField] private GameObject fogPrefab;

    [Header("Obstacle Spawning Settings")]
    [Tooltip("Percent chance (0 to 100) to spawn an obstacle on a newly generated segment.")]
    [Range(0f, 100f)]
    [SerializeField] private float obstacleSpawnChance = 75f;



    private readonly List<GameObject> activeChunks = new List<GameObject>();
    private colorScript playerColorScript;
    private Renderer playerRenderer;
    private bool lastChunkHadObstacle = false;
    private int chunksSinceLastPowerUp = 5; // Allow power-up immediately after 15s


    private PlayerController playerController;
    private static PlayerController playerStaticCached;

    // Speed progression state
    private float gameTime = 0f;
    private int currentSpeedPhase = 0;
    public int CurrentSpeedPhase => currentSpeedPhase;
    public float ScrollSpeed => scrollSpeed;
    private readonly float[] phaseDurations = new float[] { 30f, 5f, 5f, 5f, 5f }; // duration in seconds of each phase
    private float baseScrollSpeed;

    private Texture2D gridTexture;

    private void CreateGridTexture()
    {
        int size = 64;
        gridTexture = new Texture2D(size, size);
        gridTexture.wrapMode = TextureWrapMode.Repeat;
        gridTexture.filterMode = FilterMode.Bilinear;

        Color darkCharcoal = new Color(0.14f, 0.14f, 0.16f);
        Color neonCyan = new Color(0f, 0.85f, 1.0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Draw a 3-pixel wide border on all edges to form grid lines when tiled
                if (x < 3 || x >= size - 3 || y < 3 || y >= size - 3)
                {
                    gridTexture.SetPixel(x, y, neonCyan);
                }
                else
                {
                    gridTexture.SetPixel(x, y, darkCharcoal);
                }
            }
        }
        gridTexture.Apply();
    }

    private void OnDestroy()
    {
        if (gridTexture != null)
        {
            Destroy(gridTexture);
        }
    }

    void Start()
    {
        // Force target frame rate to 120 FPS
        Application.targetFrameRate = 120;

        // Create/Ensure a bright Directional Light for WebGL builds
        Light mainLight = FindAnyObjectByType<Light>();
        if (mainLight == null || mainLight.type != LightType.Directional)
        {
            GameObject lightObj = new GameObject("Sun_DirectionalLight");
            mainLight = lightObj.AddComponent<Light>();
            mainLight.type = LightType.Directional;
            mainLight.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
        mainLight.color = new Color(1.0f, 0.96f, 0.90f); // Warm sunlight
        mainLight.intensity = 1.2f; // Balanced sunlight intensity

        // Configure balanced ambient trilight
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.40f, 0.25f, 0.60f);
        RenderSettings.ambientEquatorColor = new Color(0.20f, 0.40f, 0.60f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.20f);
        RenderSettings.ambientIntensity = 1.0f;

        // Remember initial speed
        baseScrollSpeed = scrollSpeed;

        // Cache player references for obstacle coloring and state checking
        FindPlayer();

        // Create the procedural cyberpunk grid texture
        CreateGridTexture();

        // Spawn initial sequence of ground segments sequentially
        // We do NOT spawn obstacles on the first chunk so the player has a safe zone at Start.
        for (int i = 0; i < activeChunksCount; i++)
        {
            SpawnChunkAt(i * chunkLength, spawnObstacles: i > 0);
        }

        // Configure atmospheric fog to smoothly blur/fade out the spawning path at the horizon
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.12f, 0.08f, 0.12f); // Cosmic dark purple-grey matching the background space
        RenderSettings.fogStartDistance = 80f;                    // Start fading closer to show a clear foggy effect
        RenderSettings.fogEndDistance = 180f;                     // Fully faded out before the far spawning boundary

        // Load default fog prefab from Resources if not assigned in Inspector
        if (fogPrefab == null)
        {
            fogPrefab = Resources.Load<GameObject>("FogParticles/Purplish Fog");
        }

        // Instantiate fog particle system at the spawning horizon (if available)
        if (fogPrefab != null)
        {
            float spawnHorizonZ = (activeChunksCount - 1) * chunkLength - 20f;
            Vector3 fogPos = new Vector3(0f, 1f, spawnHorizonZ);
            GameObject fogInstance = Instantiate(fogPrefab, fogPos, fogPrefab.transform.rotation);
            fogInstance.name = "SpawningHorizonFogParticles";
            // Parent it to this object to keep the hierarchy clean
            fogInstance.transform.parent = transform;
        }
    }

    void Update()
    {
        // Cache PlayerController reference if not set
        if (playerController == null)
        {
            if (playerStaticCached == null)
            {
                playerStaticCached = FindAnyObjectByType<PlayerController>();
            }
            playerController = playerStaticCached;
        }

        // Only scroll ground if the game is actively running
        if (playerController != null && !playerController.IsGameActive)
        {
            return;
        }

        // Continuous smooth speed acceleration (Subway Surfers style)
        gameTime += Time.deltaTime;
        float targetSpeed = Mathf.Min(baseScrollSpeed + (gameTime * 0.12f), baseScrollSpeed + 25f);
        scrollSpeed = Mathf.MoveTowards(scrollSpeed, targetSpeed, 1.5f * Time.deltaTime);

        // 1. Move all active ground segments backward along the Z axis
        float effectiveSpeed = scrollSpeed;
        float zDelta = effectiveSpeed * Time.deltaTime;
        for (int i = 0; i < activeChunks.Count; i++)
        {
            activeChunks[i].transform.position -= new Vector3(0f, 0f, zDelta);
        }

        // 2. Recycle segments: check if the oldest segment has moved behind the player
        if (activeChunks.Count > 0)
        {
            GameObject oldest = activeChunks[0];
            
            // If the oldest chunk's front edge has moved completely behind the player (Z = 0 is where the player is)
            if (oldest.transform.position.z + chunkLength / 2f < -15f)
            {
                activeChunks.RemoveAt(0);
                Destroy(oldest);

                // Find the Z position of the front-most chunk in line
                float frontZ = activeChunks[activeChunks.Count - 1].transform.position.z;
                
                // Spawn a new chunk seamlessly aligned right in front of it (with obstacles enabled)
                SpawnChunkAt(frontZ + chunkLength, spawnObstacles: true);
            }
        }
    }



    // Gap progression state
    private int totalChunksSpawned = 0;
    private int chunksSinceLastGap = 99; // Start high to allow a gap as soon as safe threshold is passed

    private void SpawnChunkAt(float zPosition, bool spawnObstacles)
    {
        totalChunksSpawned++;
        chunksSinceLastGap++;

        // Only allow a gap to spawn if:
        // 1. Obstacles are allowed (not the starting safe area)
        // 2. We've spawned more than 10 chunks in total (safe progression start)
        // 3. At least 5 solid chunks have spawned since the last gap chunk (prevents frequent occurrences)
        bool allowGap = spawnObstacles && (totalChunksSpawned > 10) && (chunksSinceLastGap >= 5);
        bool spawnGap = allowGap && (Random.Range(0f, 100f) < 25f);

        // Container object for the chunk segment
        GameObject chunkContainer = new GameObject($"GroundChunkContainer_{zPosition}");
        chunkContainer.transform.position = new Vector3(0f, 0f, zPosition);
        activeChunks.Add(chunkContainer);

        if (spawnGap)
        {
            chunksSinceLastGap = 0; // Reset cooldown

            // Dynamic Jump Physics Calculation:
            // Single jump airtime T_air = jumpDuration + sqrt(2 * jumpHeight / (customGravity * fallMultiplier))
            // T_air = 0.35s + 0.221s = 0.571s
            // Max jump air distance at current scrollSpeed = scrollSpeed * 0.571f
            // Set gapLength to 76% of max single-jump distance so it is achievable with a well-timed single jump,
            // yet remains a tight skill challenge at any game speed progression!
            float maxJumpDistance = scrollSpeed * 0.571f;
            float gapLength = Mathf.Clamp(maxJumpDistance * 0.76f, 3.5f, 16.0f);

            float totalSolid = chunkLength - gapLength;
            float firstLength = totalSolid / 2f;
            float secondLength = totalSolid / 2f;

            // Choose one of three gap layouts:
            // 0 = Full Width Gap (Player must Jump)
            // 1 = Left Side Cut (Hole in Left lane, Solid on Center & Right)
            // 2 = Center Hole (Hole in Center lane, Solid on Left & Right)
            int gapType = Random.Range(0, 3);

            if (gapType == 0)
            {
                // Full Width Gap across all 3 lanes: split Z-wise dynamically
                GameObject plate1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plate1.name = "GroundPlate_Start";
                plate1.transform.localScale = new Vector3(chunkWidth, chunkHeight, firstLength);
                plate1.transform.position = chunkContainer.transform.position + new Vector3(0f, -chunkHeight / 2f, -15f + (firstLength / 2f));
                plate1.transform.parent = chunkContainer.transform;
                ApplyGroundMaterial(plate1);

                GameObject plate2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plate2.name = "GroundPlate_End";
                plate2.transform.localScale = new Vector3(chunkWidth, chunkHeight, secondLength);
                plate2.transform.position = chunkContainer.transform.position + new Vector3(0f, -chunkHeight / 2f, 15f - (secondLength / 2f));
                plate2.transform.parent = chunkContainer.transform;
                ApplyGroundMaterial(plate2);
            }
            else if (gapType == 1)
            {
                // Left Side Cut: Center/Right lanes solid (width = 4f at x = 1.0f), Left lane has dynamic Z gap.
                GameObject rightSolid = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rightSolid.name = "GroundPlate_RightSolid";
                rightSolid.transform.localScale = new Vector3(4.0f, chunkHeight, chunkLength);
                rightSolid.transform.position = chunkContainer.transform.position + new Vector3(1.0f, -chunkHeight / 2f, 0f);
                rightSolid.transform.parent = chunkContainer.transform;
                ApplyGroundMaterial(rightSolid);

                // Left lane split Z-wise dynamically
                GameObject leftPlate1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leftPlate1.name = "GroundPlate_LeftStart";
                leftPlate1.transform.localScale = new Vector3(2.0f, chunkHeight, firstLength);
                leftPlate1.transform.position = chunkContainer.transform.position + new Vector3(-2.0f, -chunkHeight / 2f, -15f + (firstLength / 2f));
                leftPlate1.transform.parent = chunkContainer.transform;
                ApplyGroundMaterial(leftPlate1);

                GameObject leftPlate2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leftPlate2.name = "GroundPlate_LeftEnd";
                leftPlate2.transform.localScale = new Vector3(2.0f, chunkHeight, secondLength);
                leftPlate2.transform.position = chunkContainer.transform.position + new Vector3(-2.0f, -chunkHeight / 2f, 15f - (secondLength / 2f));
                leftPlate2.transform.parent = chunkContainer.transform;
                ApplyGroundMaterial(leftPlate2);
            }
            else
            {
                // Center Hole: Left (x = -2f) and Right (x = 2f) lanes solid, Center lane has dynamic Z gap.
                GameObject leftSolid = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leftSolid.name = "GroundPlate_LeftSolid";
                leftSolid.transform.localScale = new Vector3(2.0f, chunkHeight, chunkLength);
                leftSolid.transform.position = chunkContainer.transform.position + new Vector3(-2.0f, -chunkHeight / 2f, 0f);
                leftSolid.transform.parent = chunkContainer.transform;
                ApplyGroundMaterial(leftSolid);

                GameObject rightSolid = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rightSolid.name = "GroundPlate_RightSolid";
                rightSolid.transform.localScale = new Vector3(2.0f, chunkHeight, chunkLength);
                rightSolid.transform.position = chunkContainer.transform.position + new Vector3(2.0f, -chunkHeight / 2f, 0f);
                rightSolid.transform.parent = chunkContainer.transform;
                ApplyGroundMaterial(rightSolid);

                // Center lane split Z-wise dynamically
                GameObject centerPlate1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                centerPlate1.name = "GroundPlate_CenterStart";
                centerPlate1.transform.localScale = new Vector3(2.0f, chunkHeight, firstLength);
                centerPlate1.transform.position = chunkContainer.transform.position + new Vector3(0.0f, -chunkHeight / 2f, -15f + (firstLength / 2f));
                centerPlate1.transform.parent = chunkContainer.transform;
                ApplyGroundMaterial(centerPlate1);

                GameObject centerPlate2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                centerPlate2.name = "GroundPlate_CenterEnd";
                centerPlate2.transform.localScale = new Vector3(2.0f, chunkHeight, secondLength);
                centerPlate2.transform.position = chunkContainer.transform.position + new Vector3(0.0f, -chunkHeight / 2f, 15f - (secondLength / 2f));
                centerPlate2.transform.parent = chunkContainer.transform;
                ApplyGroundMaterial(centerPlate2);
            }
        }
        else
        {
            // Create a standard solid ground segment
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "GroundPlate_Solid";
            ground.transform.localScale = new Vector3(chunkWidth, chunkHeight, chunkLength);
            ground.transform.position = chunkContainer.transform.position + new Vector3(0f, -chunkHeight / 2f, 0f);
            ground.transform.parent = chunkContainer.transform;
            ApplyGroundMaterial(ground);

            // Spawn obstacles on this solid chunk if requested
            if (spawnObstacles && !lastChunkHadObstacle)
            {
                if (Random.Range(0f, 100f) <= obstacleSpawnChance)
                {
                    SpawnObstacleOnChunk(chunkContainer, zPosition);
                    lastChunkHadObstacle = true;
                }
                else 
                {
                    lastChunkHadObstacle = false;
                    chunksSinceLastPowerUp++;
                    if (gameTime >= 15f && chunksSinceLastPowerUp >= 5 && Random.Range(0f, 100f) <= 40f) // 40% chance of spawning power-up if no obstacle is spawned
                    {
                        SpawnPowerUpOnChunk(chunkContainer, zPosition);
                        chunksSinceLastPowerUp = 0;
                    }
                }
            }
            else
            {
                lastChunkHadObstacle = false;
                chunksSinceLastPowerUp++;
                if (spawnObstacles && gameTime >= 15f && chunksSinceLastPowerUp >= 5 && Random.Range(0f, 100f) <= 40f)
                {
                    SpawnPowerUpOnChunk(chunkContainer, zPosition);
                    chunksSinceLastPowerUp = 0;
                }
            }
        }

    }

    private void ApplyGroundMaterial(GameObject obj)
    {
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
        {
            if (playerRenderer == null) FindPlayer();
            Material baseMat = (playerRenderer != null) ? playerRenderer.sharedMaterial : renderer.sharedMaterial;
            Material groundMat = new Material(baseMat);

            if (gridTexture != null)
            {
                groundMat.mainTexture = gridTexture;
                if (groundMat.HasProperty("_BaseMap"))
                    groundMat.SetTexture("_BaseMap", gridTexture);
            }

            Vector3 scale = obj.transform.localScale;
            Vector2 tiling = new Vector2(scale.x, scale.z);
            
            groundMat.mainTextureScale = tiling;
            if (groundMat.HasProperty("_BaseMap"))
                groundMat.SetTextureScale("_BaseMap", tiling);
            if (groundMat.HasProperty("_MainTex"))
                groundMat.SetTextureScale("_MainTex", tiling);

            groundMat.color = Color.white;
            if (groundMat.HasProperty("_BaseColor"))
                groundMat.SetColor("_BaseColor", Color.white);
            if (groundMat.HasProperty("_Color"))
                groundMat.SetColor("_Color", Color.white);

            if (groundMat.HasProperty("_EmissionColor"))
            {
                groundMat.EnableKeyword("_EMISSION");
                groundMat.SetTexture("_EmissionMap", gridTexture);
                groundMat.SetTextureScale("_EmissionMap", tiling);
                if (groundMat.HasProperty("_EmissiveColorMap"))
                {
                    groundMat.SetTexture("_EmissiveColorMap", gridTexture);
                    groundMat.SetTextureScale("_EmissiveColorMap", tiling);
                }
                groundMat.SetColor("_EmissionColor", new Color(0f, 0.75f, 0.95f) * 0.7f);
            }

            renderer.material = groundMat;

            // Attach dynamic fog fade script to blend with background at distance
            obj.AddComponent<GroundFader>();

            // Add cyberpunk neon guardrails bordering the plate!
            AddGuardrails(obj);
        }
    }

    private void AddGuardrails(GameObject groundPlate)
    {
        Vector3 scale = groundPlate.transform.localScale;
        float railWidth = 0.1f;
        float railHeight = 0.2f;

        // Hot Neon Purple
        Color railColor = new Color(0.85f, 0.1f, 0.95f);

        // Left Guardrail
        GameObject leftRail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leftRail.name = "Guardrail_Left";
        Destroy(leftRail.GetComponent<Collider>());
        leftRail.transform.parent = groundPlate.transform;
        leftRail.transform.localScale = new Vector3(railWidth / scale.x, railHeight / scale.y, 1f);
        leftRail.transform.localPosition = new Vector3(-0.5f + (railWidth / 2f) / scale.x, 0.5f + (railHeight / 2f) / scale.y, 0f);
        leftRail.transform.localRotation = Quaternion.identity;

        // Right Guardrail
        GameObject rightRail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rightRail.name = "Guardrail_Right";
        Destroy(rightRail.GetComponent<Collider>());
        rightRail.transform.parent = groundPlate.transform;
        rightRail.transform.localScale = new Vector3(railWidth / scale.x, railHeight / scale.y, 1f);
        rightRail.transform.localPosition = new Vector3(0.5f - (railWidth / 2f) / scale.x, 0.5f + (railHeight / 2f) / scale.y, 0f);
        rightRail.transform.localRotation = Quaternion.identity;

        ApplyRailMaterial(leftRail, railColor);
        ApplyRailMaterial(rightRail, railColor);
    }

    private void ApplyRailMaterial(GameObject rail, Color color)
    {
        Renderer r = rail.GetComponent<Renderer>();
        if (r != null)
        {
            if (playerRenderer == null) FindPlayer();
            Material baseMat = (playerRenderer != null) ? playerRenderer.sharedMaterial : r.sharedMaterial;
            Material mat = new Material(baseMat);

            mat.mainTexture = null;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", null);
            if (mat.HasProperty("_EmissiveColorMap")) mat.SetTexture("_EmissiveColorMap", null);

            mat.color = color;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);

            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.5f);
            }

            r.material = mat;

            GroundFader fader = rail.AddComponent<GroundFader>();
            fader.keepTransparent = true;
        }
    }

    // Dynamic component that fades the ground plate's alpha to make it smoothly spawn from nothingness
    public class GroundFader : MonoBehaviour
    {
        public bool keepTransparent = false;
        private Renderer r;
        private SpriteRenderer spriteRenderer;
        private MaterialPropertyBlock propBlock;
        private Color originalColor = new Color(0.2f, 0.2f, 0.22f);
        private bool isOpaqueState = false;
        private Transform playerTransform;
        private Material instantiatedMaterial;

        private static Transform cachedPlayerTransform;

        void Start()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            r = GetComponent<Renderer>();
            propBlock = new MaterialPropertyBlock();

            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
                FindPlayer();
            }
            else if (r != null)
            {
                instantiatedMaterial = r.material; // get instance copy
                
                // Read original color safely
                if (instantiatedMaterial.HasProperty("_BaseColor"))
                    originalColor = instantiatedMaterial.GetColor("_BaseColor");
                else if (instantiatedMaterial.HasProperty("_Color"))
                    originalColor = instantiatedMaterial.GetColor("_Color");
                else
                    originalColor = instantiatedMaterial.color;

                FindPlayer();
                float initialZ = 120f;
                if (playerTransform != null)
                {
                    initialZ = transform.position.z - playerTransform.position.z;
                }

                if (initialZ < 90f && !keepTransparent)
                {
                    SetOpaqueState(instantiatedMaterial);
                    isOpaqueState = true;
                }
                else
                {
                    SetTransparentState(instantiatedMaterial);
                    isOpaqueState = false;
                }
            }

            FindPlayer();
        }

        private void SetOpaqueState(Material mat)
        {
            mat.SetFloat("_Surface", 0); // 0 = Opaque
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = 2000;
        }

        private void SetTransparentState(Material mat)
        {
            mat.SetFloat("_Surface", 1); // 1 = Transparent
            mat.SetFloat("_Blend", 0); // 0 = Alpha blend
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
        }

        private void FindPlayer()
        {
            if (cachedPlayerTransform != null)
            {
                playerTransform = cachedPlayerTransform;
                return;
            }
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                cachedPlayerTransform = player.transform;
                playerTransform = cachedPlayerTransform;
            }
        }

        void OnDestroy()
        {
            if (instantiatedMaterial != null)
            {
                Destroy(instantiatedMaterial);
            }
        }

        void Update()
        {
            if (spriteRenderer != null)
            {
                if (playerTransform == null) FindPlayer();
                float relZ = 120f;
                if (playerTransform != null) relZ = transform.position.z - playerTransform.position.z;
                
                float spriteAlpha = 1f;
                if (relZ >= 150f) spriteAlpha = 0f;
                else if (relZ > 90f)
                {
                    float t = (relZ - 90f) / 100f;
                    float smoothT = Mathf.SmoothStep(0f, 1f, t);
                    spriteAlpha = Mathf.Lerp(1f, 0f, smoothT);
                }
                
                spriteRenderer.color = new Color(originalColor.r, originalColor.g, originalColor.b, originalColor.a * spriteAlpha);
                return;
            }

            if (r == null || instantiatedMaterial == null) return;

            if (playerTransform == null)
            {
                FindPlayer();
            }

            float relativeZ = 120f;
            if (playerTransform != null)
            {
                relativeZ = transform.position.z - playerTransform.position.z;
            }

            // State transition logic
            if (relativeZ < 90f && !keepTransparent)
            {
                if (!isOpaqueState)
                {
                    SetOpaqueState(instantiatedMaterial);
                    isOpaqueState = true;
                }
            }
            else
            {
                if (isOpaqueState)
                {
                    SetTransparentState(instantiatedMaterial);
                    isOpaqueState = false;
                }
            }

            // Alpha fade out in the distance!
            float alpha = 1f;
            if (relativeZ >= 190f)
            {
                alpha = 0f; // Completely invisible
            }
            else if (relativeZ > 90f)
            {
                float t = (relativeZ - 90f) / 100f; // 0 at Z=90, 1 at Z=190
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                alpha = Mathf.Lerp(1f, 0f, smoothT);
            }

            // Apply transparency via Property Block, preserving the original material's base alpha
            float finalAlpha = originalColor.a * (isOpaqueState ? 1f : alpha);
            Color fadeColor = new Color(originalColor.r, originalColor.g, originalColor.b, finalAlpha);
            
            r.GetPropertyBlock(propBlock);
            propBlock.SetColor("_BaseColor", fadeColor);
            propBlock.SetColor("_Color", fadeColor);
            r.SetPropertyBlock(propBlock);
        }
    }

    private void SpawnObstacleOnChunk(GameObject chunk, float zPosition)
    {
        if (playerColorScript == null || playerRenderer == null)
        {
            FindPlayer();
            if (playerColorScript == null || playerRenderer == null) return;
        }

        Color[] colors = playerColorScript.GetColors();
        if (colors == null || colors.Length == 0) return;

        // Choose a random color from the player's 6 face colors
        Color obstacleColor = colors[Random.Range(0, colors.Length)];

        // Choose a random lane out of 3 lanes (Left = -2, Center = 0, Right = 2)
        float[] lanes = new float[] { -2f, 0f, 2f };
        float laneX;
        do
        {
            laneX = lanes[Random.Range(0, lanes.Length)];
        } while (laneX == lastSpawnedLane);
        lastSpawnedLane = laneX;

        // Select a random obstacle type from the 8 available layouts
        int obstacleType = Random.Range(0, 8); // 0 to 7 inclusive
        GameObject obstacle = null;
        Vector3 localScale = Vector3.one;
        float yPosition = 0.5f;

        switch (obstacleType)
        {
            case 0: // Standard Cube
                obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obstacle.name = "Obstacle_Cube";
                localScale = new Vector3(2f, 1f, 1f);
                yPosition = 0.5f;
                break;
            case 1: // Tall Wall (un-jumpable, must slide sideways)
                obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obstacle.name = "Obstacle_TallWall";
                localScale = new Vector3(2f, 2.2f, 0.5f);
                yPosition = 1.1f;
                break;
            case 2: // Column (Cylinder)
                obstacle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                obstacle.name = "Obstacle_Cylinder";
                localScale = new Vector3(2f, 1.0f, 2f); // double height in cylinder is 2 units tall, so scale y=1 is height=2
                yPosition = 1.0f;
                break;
            case 3: // Low Wide Barrier (easy to jump)
                obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obstacle.name = "Obstacle_LowBarrier";
                localScale = new Vector3(2f, 0.5f, 0.8f);
                yPosition = 0.25f;
                break;
            case 4: // Full Wall with Random Hole
                // To make these obstacles less frequent, we can randomly fallback to a simpler one
                if (Random.value > 0.35f)
                {
                    // Fallback to Case 0 (standard cube) or Case 3 (low wide barrier)
                    obstacleType = Random.value > 0.5f ? 0 : 3;
                    if (obstacleType == 0)
                    {
                        obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        obstacle.name = "Obstacle_Cube";
                        localScale = new Vector3(2f, 1f, 1f); // Updated width to 2
                        yPosition = 0.5f;
                    }
                    else
                    {
                        obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        obstacle.name = "Obstacle_LowBarrier";
                        localScale = new Vector3(2f, 0.5f, 0.8f); // Updated width to 2
                        yPosition = 0.25f;
                    }
                    break; // Execute standard spawning logic below
                }

                int randomLaneIndex = Random.Range(0, 3);
                if (randomLaneIndex == 0) // Hole on Left (spans -3 to -1)
                {
                    SpawnGateCube(chunk, -4.0f, 0.5f, 1.0f, colors, zPosition, 0f, 2.0f); // Spans -5 to -3
                    SpawnGateCube(chunk, -2f, 1.5f, 1.0f, colors, zPosition, 0f, 2.0f);   // Elevated over hole (spans -3 to -1)
                    SpawnGateCube(chunk, 2.0f, 0.5f, 1.0f, colors, zPosition, 0f, 6.0f);  // Spans -1 to 5
                }
                else if (randomLaneIndex == 1) // Hole in Center (spans -1 to 1)
                {
                    SpawnGateCube(chunk, -3.0f, 0.5f, 1.0f, colors, zPosition, 0f, 4.0f); // Spans -5 to -1
                    SpawnGateCube(chunk, 0f, 1.5f, 1.0f, colors, zPosition, 0f, 2.0f);   // Elevated over hole (spans -1 to 1)
                    SpawnGateCube(chunk, 3.0f, 0.5f, 1.0f, colors, zPosition, 0f, 4.0f);  // Spans 1 to 5
                }
                else // Hole on Right (spans 1 to 3)
                {
                    SpawnGateCube(chunk, -2.0f, 0.5f, 1.0f, colors, zPosition, 0f, 6.0f); // Spans -5 to 1
                    SpawnGateCube(chunk, 2f, 1.5f, 1.0f, colors, zPosition, 0f, 2.0f);   // Elevated over hole (spans 1 to 3)
                    SpawnGateCube(chunk, 4.0f, 0.5f, 1.0f, colors, zPosition, 0f, 2.0f);  // Spans 3 to 5
                }
                return; 
            
            case 5: // Zigzag Checkerboard: Left/Right high & Center low, followed shortly by Left/Right low & Center high
                SpawnGateCube(chunk, -2f, 1.5f, 1.0f, colors, zPosition, -10f); // Left High
                SpawnGateCube(chunk, 0f, 0.5f, 1.0f, colors, zPosition, -10f);  // Center Ground
                SpawnGateCube(chunk, 2f, 1.5f, 1.0f, colors, zPosition, -10f);  // Right High

                SpawnGateCube(chunk, -2f, 0.5f, 1.0f, colors, zPosition, 10f);  // Left Ground
                SpawnGateCube(chunk, 0f, 1.5f, 1.0f, colors, zPosition, 10f);   // Center High
                SpawnGateCube(chunk, 2f, 0.5f, 1.0f, colors, zPosition, 10f);   // Right Ground
                return;

            case 6: // Wave Tunnel: Left/Right low & Center high, followed shortly by Left/Right high & Center low
                SpawnGateCube(chunk, -1.75f, 0.5f, 1.0f, colors, zPosition, -10f, 2.5f); // Left Wide Ground
                SpawnGateCube(chunk, 0f, 1.5f, 1.0f, colors, zPosition, -10f, 2.0f);  // Center High
                SpawnGateCube(chunk, 1.75f, 0.5f, 1.0f, colors, zPosition, -10f, 2.5f);  // Right Wide Ground

                SpawnGateCube(chunk, -2f, 1.5f, 1.0f, colors, zPosition, 10f);  // Left High
                SpawnGateCube(chunk, 0f, 0.5f, 1.0f, colors, zPosition, 10f);   // Center Ground
                SpawnGateCube(chunk, 2f, 1.5f, 1.0f, colors, zPosition, 10f);   // Right High
                return;

            case 7: // Random Arch Puzzle: Two random gates placed on ground, one elevated, staggered along Z
                float zOffsetLeft = Random.Range(-10f, 10f);
                float zOffsetCenter = Random.Range(-10f, 10f);
                float zOffsetRight = Random.Range(-10f, 10f);
                
                // Random height selection (0.5f on ground, 1.5f elevated)
                float hL = Random.value > 0.5f ? 1.5f : 0.5f;
                float hC = Random.value > 0.5f ? 1.5f : 0.5f;
                float hR = Random.value > 0.5f ? 1.5f : 0.5f;

                SpawnGateCube(chunk, -2f, hL, 1.0f, colors, zPosition, zOffsetLeft);
                SpawnGateCube(chunk, 0f, hC, 1.0f, colors, zPosition, zOffsetCenter);
                SpawnGateCube(chunk, 2f, hR, 1.0f, colors, zPosition, zOffsetRight);
                return;
        }

        if (obstacle == null) return;

        // Set dimensions and position
        obstacle.transform.localScale = localScale;
        obstacle.transform.position = new Vector3(laneX, yPosition, zPosition + chunkLength / 2f);

        // Parent to ground chunk for automatic scrolling and recycling
        obstacle.transform.parent = chunk.transform;

        // Setup physics for collision checks (kinematic rigidbody)
        Rigidbody obsRb = obstacle.AddComponent<Rigidbody>();
        obsRb.isKinematic = true;

        // Attach Obstacle controller script and initialize its color
        Obstacle obsComp = obstacle.AddComponent<Obstacle>();
        obsComp.Initialize(obstacleColor, playerRenderer.sharedMaterial);
    }

    private void FindPlayer()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerColorScript = player.GetComponent<colorScript>();
            playerRenderer = player.GetComponent<Renderer>();
        }
        else
        {
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            if (controller != null)
            {
                playerColorScript = controller.GetComponent<colorScript>();
                playerRenderer = controller.GetComponent<Renderer>();
            }
        }
    }

    private void SpawnGateCube(GameObject chunk, float xPos, float yPos, float height, Color[] colors, float zPosition, float zOffset, float xScale = 2.0f)
    {
        // Randomize the color independently for each of the three cubes
        Color obstacleColor = colors[Random.Range(0, colors.Length)];

        GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstacle.name = $"Obstacle_Gate_{xPos}";
        // Tightly cover the lane width (each is 2.0f wide, totaling 6.0f which covers the entire chunkWidth)
        obstacle.transform.localScale = new Vector3(xScale, height, 1f);
        obstacle.transform.position = new Vector3(xPos, yPos, zPosition + chunkLength / 2f + zOffset);
        
        // Parent to ground chunk for automatic scrolling
        obstacle.transform.parent = chunk.transform;

        // Kinematic Rigidbody for collision checks
        Rigidbody obsRb = obstacle.AddComponent<Rigidbody>();
        obsRb.isKinematic = true;

        // Initialize script and material
        Obstacle obsComp = obstacle.AddComponent<Obstacle>();
        obsComp.Initialize(obstacleColor, playerRenderer.sharedMaterial);

        // Add a semi-transparent visual indicator below elevated obstacles
        float gapHeight = yPos - (height / 2f);
        if (gapHeight > 0.1f)
        {
            GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
            indicator.name = $"Obstacle_Indicator_{xPos}";
            indicator.transform.localScale = new Vector3(xScale, gapHeight, 1f);
            indicator.transform.position = new Vector3(xPos, gapHeight / 2f, zPosition + chunkLength / 2f + zOffset);
            indicator.transform.parent = chunk.transform;
            
            // Remove collider so it's purely visual
            Destroy(indicator.GetComponent<Collider>());

            // Apply transparent material with low alpha
            Renderer indRenderer = indicator.GetComponent<Renderer>();
            if (indRenderer != null)
            {
                Material indMat = new Material(playerRenderer.sharedMaterial);
                indMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                indMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                indMat.SetInt("_ZWrite", 1);
                indMat.renderQueue = 3000;
                
                indMat.mainTexture = null;
                if (indMat.HasProperty("_BaseMap")) indMat.SetTexture("_BaseMap", null);
                if (indMat.HasProperty("_EmissionMap")) indMat.SetTexture("_EmissionMap", null);
                if (indMat.HasProperty("_EmissiveColorMap")) indMat.SetTexture("_EmissiveColorMap", null);
                
                Color targetColor = new Color(obstacleColor.r, obstacleColor.g, obstacleColor.b, 0.4f);
                indMat.color = targetColor;
                if (indMat.HasProperty("_BaseColor"))
                    indMat.SetColor("_BaseColor", targetColor);
                
                if (indMat.HasProperty("_EmissionColor"))
                {
                    indMat.SetColor("_EmissionColor", Color.clear);
                    indMat.DisableKeyword("_EMISSION");
                }
                    
                indRenderer.material = indMat;

                // Add fader so it fades in like everything else
                var fader = indicator.AddComponent<GroundFader>();
                fader.keepTransparent = true;
            }
        }
    }



    private PowerUpType lastPowerUpType = PowerUpType.Health;
    private float lastSpawnedLane = 99f;

    private Texture2D CreateProceduralPowerUpTexture(PowerUpType type)
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color mainColor = Color.white;
        if (type == PowerUpType.Health) mainColor = new Color(0.9f, 0.2f, 0.2f);
        else if (type == PowerUpType.BlackCube) mainColor = new Color(0.95f, 0.85f, 0.3f);
        else if (type == PowerUpType.Jump) mainColor = new Color(0.2f, 0.6f, 0.9f);

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size * 0.4f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                if (dist <= radius)
                {
                    float alpha = Mathf.SmoothStep(1f, 0.4f, dist / radius);
                    if (dist > radius * 0.7f || dist < radius * 0.35f)
                    {
                        tex.SetPixel(x, y, new Color(mainColor.r, mainColor.g, mainColor.b, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private void SpawnPowerUpOnChunk(GameObject chunk, float zPosition)
    {
        if (playerRenderer == null)
        {
            FindPlayer();
            if (playerRenderer == null) return;
        }

        // Choose a different type than the last one to prevent consecutive duplicates
        PowerUpType type;
        System.Array allTypes = System.Enum.GetValues(typeof(PowerUpType));
        do
        {
            type = (PowerUpType)allTypes.GetValue(Random.Range(0, allTypes.Length));
        } while (type == lastPowerUpType);
        
        lastPowerUpType = type;

        // Choose a random lane out of 3 lanes (Left = -2, Center = 0, Right = 2)
        float[] lanes = new float[] { -2f, 0f, 2f };
        float laneX;
        do
        {
            laneX = lanes[Random.Range(0, lanes.Length)];
        } while (laneX == lastSpawnedLane);
        lastSpawnedLane = laneX;

        // Create empty game object for 2D Sprite power-up
        GameObject powerUp = new GameObject("PowerUp_" + type.ToString());
        SpriteRenderer sr = powerUp.AddComponent<SpriteRenderer>();

        string spriteName = "";
        Color lightColor = Color.white;

        switch (type)
        {
            case PowerUpType.Health:
                spriteName = "PowerUp_HP";
                lightColor = new Color(0.9f, 0.2f, 0.2f);
                break;
            case PowerUpType.BlackCube:
                spriteName = "PowerUp_Colorless";
                lightColor = new Color(0.95f, 0.85f, 0.3f);
                break;
            case PowerUpType.Jump:
                spriteName = "PowerUp_Jump";
                lightColor = new Color(0.2f, 0.6f, 0.9f);
                break;
        }

        Texture2D tex = Resources.Load<Texture2D>(spriteName);
        if (tex == null)
        {
            tex = CreateProceduralPowerUpTexture(type);
        }

        if (tex != null)
        {
            float targetSize = 1.5f;
            float ppu = tex.width / targetSize;
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
        }

        // Add a trigger BoxCollider matching the sprite size
        BoxCollider col = powerUp.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(1.5f, 1.5f, 0.2f);

        // Add glowing point light
        Light light = powerUp.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = lightColor;
        light.range = 4f;
        light.intensity = 3f;

        // Position it floating at y = 0.6f on the track (offset to center of chunk, matching obstacles)
        powerUp.transform.position = chunk.transform.position + new Vector3(laneX, 0.6f, chunkLength / 2f);
        powerUp.transform.parent = chunk.transform;

        // Add the PowerUp script to rotate/float
        PowerUp powerUpScript = powerUp.AddComponent<PowerUp>();
        powerUpScript.type = type;
    }


    private void ApplyPowerUpMaterial(GameObject obj, Color color)
    {
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = null;
            if (playerRenderer != null)
            {
                mat = new Material(playerRenderer.sharedMaterial);
            }
            else
            {
                mat = new Material(Shader.Find("Standard"));
            }
            
            if (mat != null)
            {
                mat.mainTexture = null;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", null);
                if (mat.HasProperty("_EmissiveColorMap")) mat.SetTexture("_EmissiveColorMap", null);
                
                mat.color = color;
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", color);
                
                // Enable glowing emission for power-ups
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * 1.2f); // Extra bright glow
                }
                
                r.material = mat;
            }
        }
    }
}


