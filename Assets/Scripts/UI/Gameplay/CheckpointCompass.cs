using Unity.VisualScripting.FullSerializer;
using UnityEngine;

[DisallowMultipleComponent]
public class CheckpointCompass : MonoBehaviour
{
    [Header("Compass UI")]
    [SerializeField] private GameObject compassUI;
    [SerializeField] private RectTransform compassNeedle;

    [Header("Player")]
    [SerializeField] private Transform playerTransform;

    [Header("Rotation")]
    [SerializeField, Min(0f)] private float rotationSpeed = 360f;
    [SerializeField, Min(0f)] private float searchSpinSpeed = 1080f;

    [Tooltip("Use this if the compass image doesnt point up")]
    [SerializeField] private float imageRotationOffset;

    //[Header("Tutorial")]
    private bool wasPlayerInsideSearchArea;
    private bool hasTriggeredSearchAreaHint;

    // Tutorial end

    private void Start()
    {
        if(playerTransform == null && PlayerController.Instance != null)
        {
            playerTransform = PlayerController.Instance.transform;
        }

        if(GameManager.Instance == null)
        {
            Debug.LogError("CheckpointCompass: GameManager not found");

            enabled = false;
            return;
        }

        if(playerTransform == null)
        {
            Debug.LogError("CheckpointCompass: PlayerTransform not assigned");

            enabled = false;
            return;
        }
        
        if(compassUI == null)
        {
            Debug.LogError("CheckpointCompass: CompassUI not assigned");

            enabled = false;
            return;
        }
        
        if(compassNeedle == null)
        {
            Debug.LogError("CheckpointCompass: CompassNeedle not assigned");

            enabled = false;
            return;
        }
    }

    private void Update()
    {
        if (!GameManager.Instance.IsRoundRunning)
        {
            wasPlayerInsideSearchArea = false;
            SetCompassVisible(false);

            return;
        }

        CheckpointSearchArea closestArea = FindClosestSearchArea(out bool playerInsideArea);

        if(closestArea == null)
        {
            wasPlayerInsideSearchArea = false;
            SetCompassVisible(false);

            return;
        }

        SetCompassVisible(true);

        UpdateSearchAreaTutorialHint(playerInsideArea);

        if (playerInsideArea)
        {
            SpinCompass();
        }
        else
        {
            PointTowardsArea(closestArea);
        }
    }

    private CheckpointSearchArea FindClosestSearchArea(out bool playerInsideArea)
    {
        CheckpointSearchArea closestArea = null;
        float closestDistanceSquared = Mathf.Infinity;

        playerInsideArea = false;

        foreach(MilkCheckpoint checkpoint in GameManager.Instance.Checkpoints)
        {
            if(checkpoint == null || checkpoint.IsCleared || !checkpoint.gameObject.activeInHierarchy)
            {
                continue;
            }

            CheckpointSearchArea searchArea = checkpoint.SearchArea;

            if(searchArea == null || !searchArea.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (searchArea.IsPlayerInside)
            {
                playerInsideArea = true;
            }

            Vector3 areaDirection = searchArea.CompassPosition - playerTransform.position;

            areaDirection.y = 0f;

            float distanceSquared = areaDirection.sqrMagnitude;

            if(distanceSquared < closestDistanceSquared)
            {
                closestDistanceSquared = distanceSquared;
                closestArea = searchArea;
            }
        }

        return closestArea;
    }

    private void PointTowardsArea(CheckpointSearchArea searchArea)
    {
        Vector3 worldDirection = searchArea.CompassPosition - playerTransform.position;

        worldDirection.y = 0f;

        if(worldDirection.sqrMagnitude <= 0.001f)
        {
            return;
        }

        Vector3 localDirection = playerTransform.InverseTransformDirection(worldDirection.normalized);

        float directionAngle = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
        float targetRotation = -directionAngle + imageRotationOffset;
        float currentRotation = compassNeedle.localEulerAngles.z;
        float newRotation = Mathf.MoveTowardsAngle(currentRotation, targetRotation, rotationSpeed * Time.deltaTime);

        compassNeedle.localRotation = Quaternion.Euler(0f, 0f, newRotation);
    }

    private void SpinCompass()
    {
        float newRotation = compassNeedle.localEulerAngles.z - searchSpinSpeed * Time.deltaTime;

        compassNeedle.localRotation = Quaternion.Euler(0f, 0f, newRotation);
    }

    private void SetCompassVisible(bool visibility)
    {
        if(compassUI.activeSelf != visibility)
        {
            compassUI.SetActive(visibility);
        }
    }

    /// <summary>
    /// Show the tutorial hint when the player goes inside a search are and the compass spins
    /// </summary>
    /// <param name="playerInsideArea"></param>
    private void UpdateSearchAreaTutorialHint(bool playerInsideArea)
    {
        bool justEnteredSearchArea = playerInsideArea && !wasPlayerInsideSearchArea;

        wasPlayerInsideSearchArea = playerInsideArea;

        if(!justEnteredSearchArea || hasTriggeredSearchAreaHint)
        {
            return;
        }

        hasTriggeredSearchAreaHint = true;

        if(TutorialHintController.Instance != null)
        {
            TutorialHintController.Instance.ShowHint("Delivery Nearby", "The spinning compass means the delivery point is nearby. Search the surrounding area.", "spinning_compass");
        }
    }
}
