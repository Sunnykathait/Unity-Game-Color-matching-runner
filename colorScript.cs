using UnityEngine;

public class colorScript : MonoBehaviour
{
    private Color[] colors = new Color[6];
    private bool colorsInitialized = false;
    
    private readonly Vector3[] faceDirections = new Vector3[6]
    {
        Vector3.forward,
        Vector3.back,
        Vector3.left,
        Vector3.right,
        Vector3.up,
        Vector3.down
    };

    public Color[] GetColors()
    {
        if (!colorsInitialized)
        {
            InitializeColors();
        }
        return colors;
    }

    private void InitializeColors()
    {
        // Generate 6 random, vibrant, and distinct colors using HSV
        for (int i = 0; i < 6; i++)
        {
            colors[i] = Color.HSVToRGB((float)i / 6f, 0.95f, 1.0f);
        }

        // Shuffle the colors randomly so they are unique every play session
        for (int i = 0; i < colors.Length; i++)
        {
            Color temp = colors[i];
            int randomIndex = Random.Range(i, colors.Length);
            colors[i] = colors[randomIndex];
            colors[randomIndex] = temp;
        }

        colorsInitialized = true;
    }

    void Start()
    {
        // Ensure colors are generated
        if (!colorsInitialized)
        {
            InitializeColors();
        }

        // 1. Get mesh components
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        if (meshFilter == null || meshRenderer == null) return;

        // 2. Instantiate the mesh to avoid modifying the shared project asset
        Mesh mesh = meshFilter.mesh;
        Vector2[] uvs = mesh.uv;
        Vector3[] normals = mesh.normals;

        // 3. Map each vertex's default UV to the bounds of its corresponding cell
        for (int i = 0; i < uvs.Length; i++)
        {
            Vector3 normal = normals[i];
            int bestFace = 0;
            float maxDot = -1f;

            for (int f = 0; f < 6; f++)
            {
                float dot = Vector3.Dot(normal, faceDirections[f]);
                if (dot > maxDot)
                {
                    maxDot = dot;
                    bestFace = f;
                }
            }

            int colIdx = bestFace % 3;
            int rowIdx = bestFace / 3;

            // Get default uv coordinates (standard cube face uv is in [0, 1])
            float u = Mathf.Clamp01(uvs[i].x);
            float v = Mathf.Clamp01(uvs[i].y);

            // Remap into the 3x2 grid cell
            uvs[i] = new Vector2((colIdx + u) / 3f, (rowIdx + v) / 2f);
        }
        mesh.uv = uvs;

        // 4. Generate the high-tech glowing neon texture
        Texture2D texture = GenerateNeonCubeTexture();

        // 5. Apply the texture to a runtime instance of the material
        Material mat = new Material(meshRenderer.sharedMaterial);
        mat.mainTexture = texture;
        
        // Enable emission for glowing neon effects (supports both URP and Standard shaders)
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.white);
            
            // Try standard and URP emission map names
            if (mat.HasProperty("_EmissionMap"))
                mat.SetTexture("_EmissionMap", texture);
            else if (mat.HasProperty("_EmissiveColorMap"))
                mat.SetTexture("_EmissiveColorMap", texture);
        }

        meshRenderer.material = mat;
    }

    private Texture2D GenerateNeonCubeTexture()
    {
        int cellWidth = 256;
        int cellHeight = 256;
        int texWidth = cellWidth * 3;
        int texHeight = cellHeight * 2;

        Texture2D tex = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear; // Bilinear filtering for smooth glows
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[texWidth * texHeight];

        for (int f = 0; f < 6; f++)
        {
            Color faceColor = colors[f];
            int startX = (f % 3) * cellWidth;
            int startY = (f / 3) * cellHeight;

            for (int py = 0; py < cellHeight; py++)
            {
                for (int px = 0; px < cellWidth; px++)
                {
                    // Normalized cell coordinates [-1, 1]
                    float x = (px - 128f) / 128f;
                    float y = (py - 128f) / 128f;

                    // 1. Completely fill the face with the selected color
                    Color pixelColor = faceColor;

                    // 2. Fancy glowing edges to keep it looking premium
                    float edgeDist = 1.0f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                    float border = Mathf.Exp(-Mathf.Pow((edgeDist - 0.05f) / 0.03f, 2f));
                    pixelColor += Color.white * border * 0.5f;

                    // Clamp to make sure we don't overflow HDR values
                    pixelColor.r = Mathf.Clamp01(pixelColor.r);
                    pixelColor.g = Mathf.Clamp01(pixelColor.g);
                    pixelColor.b = Mathf.Clamp01(pixelColor.b);
                    pixelColor.a = 1f;

                    // Store pixel in the global array
                    int globalX = startX + px;
                    int globalY = startY + py;
                    pixels[globalY * texWidth + globalX] = pixelColor;
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>
    /// Gets the current color of the face pointing closest to a world space direction.
    /// </summary>
    public Color GetFaceColor(Vector3 worldDirection)
    {
        if (!colorsInitialized)
        {
            InitializeColors();
        }

        // Convert world direction to local direction relative to the cube's current rotation
        Vector3 localDir = transform.InverseTransformDirection(worldDirection);
        
        int bestFace = 0;
        float maxDot = -1f;

        for (int i = 0; i < 6; i++)
        {
            float dot = Vector3.Dot(localDir, faceDirections[i]);
            if (dot > maxDot)
            {
                maxDot = dot;
                bestFace = i;
            }
        }

        return colors[bestFace];
    }

    private void OnDestroy()
    {
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer != null && meshRenderer.material != null)
        {
            if (meshRenderer.material.mainTexture != null)
            {
                Destroy(meshRenderer.material.mainTexture);
            }
            Destroy(meshRenderer.material);
        }
    }
}
