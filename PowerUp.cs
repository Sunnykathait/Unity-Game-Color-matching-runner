using UnityEngine;

public enum PowerUpType
{
    Health,
    BlackCube,
    Jump
}

public class PowerUp : MonoBehaviour
{
    public PowerUpType type;
    [SerializeField] private float rotationSpeed = 90f;
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField] private float floatAmplitude = 0.15f;

    private Vector3 startLocalPos;

    void Start()
    {
        startLocalPos = transform.localPosition;
        
        // Ensure it is marked as a trigger
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        // Attach fader script to fade out in the distance
        gameObject.AddComponent<GroundSpawner.GroundFader>();
    }

    void OnDestroy()
    {
        Renderer r = GetComponent<Renderer>();
        if (r != null && r.material != null)
        {
            Destroy(r.material);
        }
    }

    void Update()
    {
        // Rotate locally
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.Self);
        
        // Float up/down relative to parent chunk
        float newLocalY = startLocalPos.y + Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        transform.localPosition = new Vector3(startLocalPos.x, newLocalY, startLocalPos.z);
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
        {
            player.CollectPowerUp(type);
            Destroy(gameObject);
        }
    }
}
