using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public Color obstacleColor;

    private PlayerController playerCached;
    private float lastZ;
    private bool playerCollisionTriggered = false;

    private static PlayerController playerStaticCached;
    private static CameraController camStaticCached;

    public void Initialize(Color color, Material baseMaterial)
    {
        obstacleColor = color;
        
        // Ensure a clean BoxCollider trigger is used for 100% reliable PhysX raycasting & AABB overlap
        Collider oldCol = GetComponent<Collider>();
        if (oldCol != null && !(oldCol is BoxCollider))
        {
            Destroy(oldCol);
            BoxCollider boxCol = gameObject.AddComponent<BoxCollider>();
            boxCol.isTrigger = true;
        }
        else if (oldCol != null)
        {
            oldCol.isTrigger = true;
        }
        else
        {
            BoxCollider boxCol = gameObject.AddComponent<BoxCollider>();
            boxCol.isTrigger = true;
        }
        
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            Material mat = new Material(baseMaterial);
            Texture2D borderTex = GetOrCreateBorderTexture(color);

            mat.mainTexture = borderTex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", borderTex);
            if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", borderTex);
            if (mat.HasProperty("_EmissiveColorMap")) mat.SetTexture("_EmissiveColorMap", borderTex);
            
            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", Color.white);

            // Enable emission for obstacles so they glow vividly with borders!
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.white * 1.2f);
            }

            renderer.material = mat;

            // Also fade obstacles into background at distance
            gameObject.AddComponent<GroundSpawner.GroundFader>();
        }
    }

    private static System.Collections.Generic.Dictionary<Color, Texture2D> borderTextureCache = new System.Collections.Generic.Dictionary<Color, Texture2D>();

    private static Texture2D GetOrCreateBorderTexture(Color mainColor)
    {
        if (borderTextureCache.TryGetValue(mainColor, out Texture2D cachedTex) && cachedTex != null)
        {
            return cachedTex;
        }

        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        int borderWidth = 4; // Clean, subtle 4-pixel border

        // Bright, crisp glowing border highlight
        Color borderColor = Color.Lerp(mainColor, Color.white, 0.75f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isBorder = (x < borderWidth || x >= size - borderWidth || y < borderWidth || y >= size - borderWidth);
                pixels[y * size + x] = isBorder ? borderColor : mainColor;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        borderTextureCache[mainColor] = tex;
        return tex;
    }

    public void ShatterAndDestroy()
    {
        SpawnShatterEffect();
        Destroy(gameObject);
    }

    public void SpawnShatterEffect()
    {
        int piecesCount = Random.Range(10, 15);
        for (int i = 0; i < piecesCount; i++)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.transform.position = transform.position + new Vector3(
                Random.Range(-0.4f, 0.4f),
                Random.Range(-0.4f, 0.4f),
                Random.Range(-0.4f, 0.4f)
            );
            piece.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);

            Renderer pieceRenderer = piece.GetComponent<Renderer>();
            Renderer myRenderer = GetComponent<Renderer>();
            if (pieceRenderer != null && myRenderer != null)
            {
                Material pieceMat = new Material(myRenderer.sharedMaterial);
                pieceMat.color = obstacleColor;
                if (pieceMat.HasProperty("_BaseColor"))
                    pieceMat.SetColor("_BaseColor", obstacleColor);
                if (pieceMat.HasProperty("_Color"))
                    pieceMat.SetColor("_Color", obstacleColor);
                
                if (pieceMat.HasProperty("_EmissionColor"))
                {
                    pieceMat.EnableKeyword("_EMISSION");
                    pieceMat.SetColor("_EmissionColor", obstacleColor * 1.8f);
                }
                pieceRenderer.material = pieceMat;
            }

            Rigidbody rb = piece.AddComponent<Rigidbody>();
            rb.useGravity = true;

            Vector3 forceDir = Random.onUnitSphere;
            forceDir.y = Mathf.Abs(forceDir.y); // Explosive lift
            float forceMagnitude = Random.Range(3f, 7f);
            rb.linearVelocity = forceDir * forceMagnitude;
            rb.angularVelocity = Random.onUnitSphere * Random.Range(180f, 360f);

            piece.AddComponent<ShatterPiece>().Initialize(0.8f);
        }
    }

    public void HandleBulletHit(Bullet bullet)
    {
        if (bullet == null || bullet.HasHit) return;
        bullet.MarkAsHit();

        bool isMatch = bullet.bulletColor == Color.black || ColorsMatch(bullet.bulletColor, obstacleColor);

        // Verify if colors match or bullet is black (invincibility/power shot)
        if (isMatch)
        {
            // Award +2 balls to player
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                player.AddBalls(2);
                player.PlayShatterSound();
            }

            // Shake camera
            CameraController cam = FindAnyObjectByType<CameraController>();
            if (cam != null)
            {
                cam.TriggerShake(0.2f, 0.15f);
            }

            // Shatter and destroy obstacle, destroy bullet
            ShatterAndDestroy();
            Destroy(bullet.gameObject);
        }
        else
        {
            // Wrong color: destroy bullet but leave obstacle intact
            Destroy(bullet.gameObject);
        }
    }

    void Start()
    {
        lastZ = transform.position.z;
        if (playerStaticCached == null)
        {
            playerStaticCached = FindAnyObjectByType<PlayerController>();
        }
        playerCached = playerStaticCached;
    }

    void Update()
    {
        if (playerCached == null)
        {
            if (playerStaticCached == null)
            {
                playerStaticCached = FindAnyObjectByType<PlayerController>();
            }
            playerCached = playerStaticCached;
        }

        float currentZ = transform.position.z;

        // WebGL-optimized 3D AABB continuous collision detection with Z movement sweep:
        // Catches 100% of obstacle collisions even under WebGL frame drops or high speeds!
        if (playerCached != null && !playerCollisionTriggered && playerCached.IsGameActive)
        {
            float playerZ = playerCached.transform.position.z;
            float playerX = playerCached.transform.position.x;
            float playerY = playerCached.transform.position.y;

            Vector3 obsScale = transform.localScale;
            Vector3 playerScale = playerCached.transform.localScale;

            float zMovementSweep = Mathf.Max(0.6f, Mathf.Abs(lastZ - currentZ) + 0.25f);

            bool overlapZ = Mathf.Abs(currentZ - playerZ) < (obsScale.z / 2f + playerScale.z / 2f + zMovementSweep);
            bool overlapX = Mathf.Abs(transform.position.x - playerX) < (obsScale.x / 2f + playerScale.x / 2f + 0.12f);
            bool overlapY = Mathf.Abs(transform.position.y - playerY) < (obsScale.y / 2f + playerScale.y / 2f + 0.12f);

            if (overlapZ && overlapX && overlapY)
            {
                playerCollisionTriggered = true;
                HandlePlayerCollision(playerCached);
            }
        }

        lastZ = currentZ;
    }

    private void HandlePlayerCollision(PlayerController playerCtrl)
    {
        if (camStaticCached == null)
        {
            camStaticCached = FindAnyObjectByType<CameraController>();
        }
        CameraController cam = camStaticCached;

        if (playerCtrl.IsBlackPowerActive)
        {
            // Powered up: destroy obstacle for free with mild shake and shatter sfx
            if (cam != null)
            {
                cam.TriggerShake(0.25f, 0.2f);
            }
            playerCtrl.PlayShatterSound();
            ShatterAndDestroy();
        }
        else
        {
            // Take damage
            playerCtrl.TakeDamage(20);
            if (cam != null)
            {
                cam.TriggerShake(0.5f, 0.35f);
            }
            playerCtrl.PlayDamageSound();
            ShatterAndDestroy();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Check if hit by a bullet
        Bullet bullet = other.gameObject.GetComponent<Bullet>();
        if (bullet != null)
        {
            HandleBulletHit(bullet);
            return;
        }

        // Check if collided with player
        PlayerController playerCtrl = other.gameObject.GetComponent<PlayerController>();
        if (playerCtrl != null && !playerCollisionTriggered)
        {
            playerCollisionTriggered = true;
            HandlePlayerCollision(playerCtrl);
        }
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

    private void OnDestroy()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null && renderer.material != null)
        {
            Destroy(renderer.material);
        }
    }
}

// Helper component to handle physics shatter piece lifetime and shrinking
public class ShatterPiece : MonoBehaviour
{
    private float lifetime;
    private float timer = 0f;
    private Vector3 initialScale;

    public void Initialize(float duration)
    {
        lifetime = duration;
        initialScale = transform.localScale;

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            // Ignore collisions with player and bullets
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                Collider playerCol = player.GetComponent<Collider>();
                if (playerCol != null) Physics.IgnoreCollision(col, playerCol);
            }
            col.isTrigger = false;
        }
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
        else
        {
            transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, timer / lifetime);
        }
    }

    void OnDestroy()
    {
        Renderer r = GetComponent<Renderer>();
        if (r != null && r.material != null)
        {
            Destroy(r.material);
        }
    }
}
