using UnityEngine;

public class Bullet : MonoBehaviour
{
    public Color bulletColor;
    private Vector3 lastPosition;
    private bool lastPositionSet = false;
    private bool hasHit = false;

    private GroundSpawner spawnerCached;
    private float bulletSpeed = 50f;
    public Vector3 moveDirection = Vector3.forward;

    public bool HasHit => hasHit;

    public void Initialize(Color color, Vector3 startPos, GroundSpawner spawner, float speed, Vector3 direction = default)
    {
        bulletColor = color;
        lastPosition = startPos;
        lastPositionSet = true;
        spawnerCached = spawner;
        bulletSpeed = speed;
        if (direction != default)
        {
            moveDirection = direction.normalized;
        }
        else
        {
            moveDirection = Vector3.forward;
        }
    }

    public void MarkAsHit()
    {
        hasHit = true;
    }

    void Update()
    {
        if (hasHit) return;

        if (!lastPositionSet)
        {
            lastPosition = transform.position;
            lastPositionSet = true;
        }

        // Move the bullet forward along its moveDirection vector
        float scrollSpeed = 20f;
        if (spawnerCached != null)
        {
            scrollSpeed = spawnerCached.ScrollSpeed;
        }

        float frameMovement = bulletSpeed * Time.deltaTime;
        transform.position += moveDirection * frameMovement;

        // Calculate sweep distance that covers BOTH the bullet's movement AND the obstacle's scroll movement this frame
        float sweepDistance = frameMovement + (scrollSpeed * Time.deltaTime) + 0.15f;

        if (sweepDistance > 0f)
        {
            // Sweep trace along the trajectory using QueryTriggerInteraction.Collide to guarantee trigger hit detection
            RaycastHit[] hits = Physics.RaycastAll(lastPosition, moveDirection, sweepDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            foreach (var hit in hits)
            {
                if (hit.collider.gameObject == gameObject)
                    continue;

                Obstacle obstacle = hit.collider.GetComponent<Obstacle>();
                if (obstacle == null)
                {
                    obstacle = hit.collider.GetComponentInParent<Obstacle>();
                }
                if (obstacle != null)
                {
                    obstacle.HandleBulletHit(this);
                    break;
                }
            }
        }

        lastPosition = transform.position;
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
