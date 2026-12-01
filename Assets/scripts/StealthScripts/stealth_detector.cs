using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;


public class stealth_detector : MonoBehaviour
{
    public float detectionRange;
    public float detectionRate;
    public float detectionAmount;
    public float crouchMultiplier = 0.5f;
    
    public bool alertsOnlyInDreamState;
    public bool alertsOnlyInReality;

    public GameObject player;

    protected movementController playerController;


    protected virtual void Start()
    {
        playerController = player.GetComponent<movementController>();
        StartCoroutine(OnPlayerDetected());
    }

    IEnumerator OnPlayerDetected()
    {
        while(true)
        {
            // this script slowly increases the detection level of the player when they are detected by the stealth detector
            if (PlayerInRange() && HasLineOfSight() && (!alertsOnlyInDreamState || playerController.inDream) && (!alertsOnlyInReality || !playerController.inDream))
            {
                playerController.isDetected = true; // Initialize detection increment
                if (playerController.crouching)
                {
                    playerController.detectionLevel += detectionAmount * crouchMultiplier;
                }
                else
                {
                    playerController.detectionLevel += detectionAmount;
                }
                playerController.detectionLevel = Mathf.Clamp(playerController.detectionLevel, 0, 100);
                Debug.Log("I SEE YOU" + playerController.detectionLevel);
                OnPlayerSeen();
            }

            // this is what happens when the player is fully detected by the stealth detector, you can change this to whatever you want
            if (playerController.detectionLevel >= 100)
            {
                playerController.detectionLevel = 0;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            yield return new WaitForSeconds(detectionRate);
        }
    }

    // called every detection tick the player is seen, subclasses can override this to react (e.g. a guard going on alert)
    protected virtual void OnPlayerSeen() { }

    // proximity detectors use a simple radius, cameras override this with their view box
    protected virtual bool PlayerInRange()
    {
        return Vector3.Distance(transform.position, player.transform.position) <= detectionRange;
    }

    // Check both directions: imported, single-sided wall meshes must occlude from
    // either room, even when Physics.queriesHitBackfaces is disabled.
    protected bool HasLineOfSight()
    {
        Vector3 origin = transform.position;
        Vector3 target = PlayerCenter();
        bool blocked = HasSightBlocker(origin, target) || HasSightBlocker(target, origin);
        Debug.DrawLine(origin, target, blocked ? Color.yellow : Color.red, detectionRate);
        return !blocked;
    }

    private bool HasSightBlocker(Vector3 origin, Vector3 target)
    {
        Vector3 direction = target - origin;
        // Include all layers: Ignore Raycast is a picking convention, not see-through cover.
        // Trigger volumes still never count as walls.
        RaycastHit[] hits = Physics.RaycastAll(origin, direction.normalized,
            direction.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(player.transform))
                continue;
            return true;
        }
        return false;
    }

    // aim at the middle of the player's body instead of their feet so the ray doesn't clip the floor
    protected Vector3 PlayerCenter()
    {
        Collider playerCollider = player.GetComponent<Collider>();
        return playerCollider != null ? playerCollider.bounds.center : player.transform.position;
    }
}
