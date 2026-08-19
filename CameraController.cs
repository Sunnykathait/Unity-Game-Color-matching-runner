using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Target Settings")]
    [Tooltip("The player transform to follow. If left blank, it will automatically find the object tagged 'Player'.")]
    [SerializeField] private Transform target;

    [Header("Position & Offset")]
    [Tooltip("Position offset relative to the player (height, distance behind).")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.66f, -1.35f);

    [Tooltip("Approximate time in seconds it takes to reach the target position (lower values follow faster).")]
    [SerializeField] private float smoothTime = 0.15f;

    [Header("Look At Settings")]
    [Tooltip("Height offset of the look-at target so the camera looks slightly above the ground/feet.")]
    [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1f, 0f);

    private Vector3 currentVelocity = Vector3.zero;

    // Camera states for cinematic menu transition
    public enum CameraState { Menu, Transitioning, Gameplay }
    private CameraState currentState = CameraState.Menu;

    // Cinematic menu positions
    private Vector3 menuOffset = new Vector3(2.5f, 0.4f, 2.0f); // Low cinematic angle, viewing from front right side
    private Vector3 transitionStartPosition;
    private Quaternion transitionStartRotation;

    void Start()
    {
        // Disable VSync to allow custom targetFrameRate to take effect
        QualitySettings.vSyncCount = 0;
        // Force the application to target a high frame rate (120 FPS) for buttery smooth rendering
        Application.targetFrameRate = 120;

        // Configure Camera properties for proper fog and sky dome rendering
        Camera cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.farClipPlane = 350f;
            cam.backgroundColor = new Color(0.12f, 0.08f, 0.12f);
        }

        // Auto-find player if not assigned
        if (target == null)
        {
            FindPlayer();
        }

        // Initialize camera at the menu position offset
        if (target != null)
        {
            transform.position = target.position + menuOffset;
            transform.LookAt(target.position + lookAtOffset);
        }
    }

    private float shakeIntensity = 0f;
    private float shakeTimeRemaining = 0f;
    private float totalShakeDuration = 0f;
    private Vector3 shakeOffset = Vector3.zero;

    public void TriggerShake(float intensity, float duration)
    {
        shakeIntensity = intensity;
        shakeTimeRemaining = duration;
        totalShakeDuration = duration;
    }

    private float targetGroundY = 0.5f;

    void LateUpdate()
    {
        if (target == null)
        {
            FindPlayer();
            if (target == null) return;
        }

        if (currentState == CameraState.Menu)
        {
            // Stay at the static cinematic close-up side angle relative to the player
            transform.position = target.position + menuOffset;
            transform.LookAt(target.position + lookAtOffset);
        }
        else if (currentState == CameraState.Gameplay)
        {
            Vector3 targetPos = target.position;
            
            // Camera position: track player X smoothly, lock Y to ground height (0.5f), lock Z to player Z offset
            Vector3 desiredPosition = new Vector3(targetPos.x, 0.5f, 0f) + offset;
            Vector3 smoothedPosition = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothTime);
            
            // Add shake offset if active (triggered by collisions)
            if (shakeTimeRemaining > 0f)
            {
                shakeTimeRemaining -= Time.deltaTime;
                Vector3 randPoint = Random.insideUnitSphere * shakeIntensity;
                float t = totalShakeDuration > 0f ? Mathf.Clamp01(shakeTimeRemaining / totalShakeDuration) : 0f;
                shakeOffset = Vector3.Lerp(Vector3.zero, randPoint, t);
            }
            else
            {
                shakeOffset = Vector3.zero;
            }

            transform.position = smoothedPosition + shakeOffset;

            // Fixed camera look-at orientation straight down the track: 100% steady, 0 wobble during rotation/jump/steering!
            Vector3 lookTarget = new Vector3(smoothedPosition.x, 0.5f + lookAtOffset.y, smoothedPosition.z + 10f);
            transform.LookAt(lookTarget + shakeOffset);
        }
    }

    public void StartTransition(System.Action onComplete)
    {
        if (currentState == CameraState.Menu)
        {
            currentState = CameraState.Transitioning;
            transitionStartPosition = transform.position;
            transitionStartRotation = transform.rotation;
            StartCoroutine(TransitionCoroutine(onComplete));
        }
    }

    private System.Collections.IEnumerator TransitionCoroutine(System.Action onComplete)
    {
        float duration = 1.8f; // 1.8 seconds of smooth zooming-in transition
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Smooth step (S-curve) interpolation for fluid zoom speed profile
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            // Calculate exact target position and rotation at this frame matching Gameplay mode
            Vector3 targetPos = target.position;
            Vector3 targetGameplayPosition = new Vector3(targetPos.x, 0.5f, 0f) + offset;
            Vector3 lookTarget = new Vector3(targetGameplayPosition.x, 0.5f + lookAtOffset.y, targetGameplayPosition.z + 10f);
            Quaternion targetGameplayRotation = Quaternion.LookRotation(lookTarget - targetGameplayPosition);

            transform.position = Vector3.Lerp(transitionStartPosition, targetGameplayPosition, smoothT);
            transform.rotation = Quaternion.Slerp(transitionStartRotation, targetGameplayRotation, smoothT);

            yield return null;
        }

        // Set to final state and notify completion
        currentState = CameraState.Gameplay;
        onComplete?.Invoke();
    }

    private void FindPlayer()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            target = player.transform;
        }
        else
        {
            // Fallback: search for PlayerController script if tag is not set
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            if (controller != null)
            {
                target = controller.transform;
            }
        }
    }
}
