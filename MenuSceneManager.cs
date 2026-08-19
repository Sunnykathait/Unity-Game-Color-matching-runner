using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuSceneManager : MonoBehaviour
{
    private Texture2D dimTex;
    private GUIStyle cachedTitleStyle;
    private GUIStyle cachedTitleShadowStyle;
    private GUIStyle cachedBtnStyle;

    void OnGUI()
    {
        // Draw Main Menu with dim background
        if (dimTex == null)
        {
            dimTex = new Texture2D(1, 1);
            dimTex.SetPixel(0, 0, new Color(0.1f, 0.1f, 0.12f, 1f));
            dimTex.Apply();
        }
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), dimTex);

        // Title Style
        if (cachedTitleStyle == null)
        {
            cachedTitleStyle = new GUIStyle();
            cachedTitleStyle.fontSize = 64;
            cachedTitleStyle.alignment = TextAnchor.MiddleCenter;
            cachedTitleStyle.normal.textColor = new Color(0.9f, 0.85f, 0.2f);
            cachedTitleStyle.fontStyle = FontStyle.Bold;
        }

        // Shadow title
        if (cachedTitleShadowStyle == null)
        {
            cachedTitleShadowStyle = new GUIStyle(cachedTitleStyle);
            cachedTitleShadowStyle.normal.textColor = Color.black;
        }
        
        GUI.Label(new Rect(2, Screen.height * 0.2f + 2, Screen.width, 100), "CUBY RUNNER", cachedTitleShadowStyle);
        GUI.Label(new Rect(0, Screen.height * 0.2f, Screen.width, 100), "CUBY RUNNER", cachedTitleStyle);

        // Button Styles
        if (cachedBtnStyle == null)
        {
            cachedBtnStyle = new GUIStyle(GUI.skin.button);
            cachedBtnStyle.fontSize = 24;
            cachedBtnStyle.fontStyle = FontStyle.Bold;
        }

        // Start & Quit Buttons
        float btnWidth = 200f;
        float btnHeight = 60f;
        float centerX = (Screen.width - btnWidth) / 2f;

        if (GUI.Button(new Rect(centerX, Screen.height * 0.45f, btnWidth, btnHeight), "PLAY", cachedBtnStyle))
        {
            SceneManager.LoadScene("SampleScene");
        }

        if (GUI.Button(new Rect(centerX, Screen.height * 0.6f, btnWidth, btnHeight), "QUIT", cachedBtnStyle))
        {
            Application.Quit();
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #endif
        }

        // Force clear stuck events in WebGL
        if (Event.current != null && Event.current.type == EventType.Used)
        {
            Event.current.Use();
        }
    }

    void OnDestroy()
    {
        if (dimTex != null)
        {
            Destroy(dimTex);
        }
    }
}
