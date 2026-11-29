using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class MilkThrowing : MonoBehaviour
{
    [Header("Throwing")]
    [SerializeField, Min(0f)] private float throwStrength = 12f;
    [SerializeField, Min(0f)] private float playerVelocityMultiplier = 0.75f;
    [SerializeField, Min(0f)] private float throwMaxCooldown = 0.5f;

    [Tooltip("The local position in front of the camera where the milk is created")]
    [SerializeField] private Vector3 projectileSpawnPointOffset = new Vector3(0f, -0.15f, 1f);

    [Header("Randomness")]
    [SerializeField, Min(0f)] private float randomTorqueStrength = 1f;
    
    [Header("Projectile")]
    [Tooltip("Assign the Rigidbody from the MilkCrate prefab")]
    [SerializeField] private Rigidbody projectilePrefab;

    [Header("Player")]
    [Tooltip("Optional: The script will search its parents then create PlayerController.Instance")]
    [SerializeField] private PlayerController playerController;

    [Header("Tutorial")]
    [SerializeField, Min(0f)] private float throwHintDelay = 20f;
    private float throwHintTimer;
    private bool isWaitingForFirstThrow;
    private bool wasInMilkStore;

    // Tutorial end

    private Rigidbody playerRigidbody;
    private Collider[] playerColliders;
    private float throwCooldown;
    private bool waitForMouseRelease;


    private void Start()
    {
        if(playerController == null)
        {
            playerController = PlayerController.Instance;
        }

        if(playerController == null)
        {
            Debug.LogError("MilkThrowing: No PlayerController could be found.");
            
            enabled = false;
            return;
        }

        playerRigidbody = playerController.GetComponent<Rigidbody>();

        if(playerRigidbody == null)
        {
            Debug.LogError("MilkThrowing: The player doesnt have a Rigidbody");

            enabled = false;
            return;
        }

        playerColliders = playerController.GetComponentsInChildren<Collider>();

        wasInMilkStore = playerController.IsInMilkStore;
    }

    private void OnApplicationFocus(bool focus)
    {
        if (!focus)
        {
            waitForMouseRelease = true;
        }
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
        {
            return;
        }

        UpdateThrowing(mouse);
        UpdateThrowTutorialHint();
    }

    /// <summary>
    /// Checks for input and updates the cooldown
    /// </summary>
    /// <param name="mouse">The current mouse input</param>
    private void UpdateThrowing(Mouse mouse)
    {
        if(throwCooldown > 0f)
        {
            throwCooldown -= Time.deltaTime;
        }

        // Handle unfocused mouse control. Do not throw.
        if (!Application.isFocused)
        {
            waitForMouseRelease = true;

            return;
        }

        if (waitForMouseRelease)
        {
            if(!mouse.leftButton.isPressed && !mouse.rightButton.isPressed)
            {
                waitForMouseRelease = false;
            }

            return;
        }

        // Dont allow throwing if the game is paused, the cursor is unlocked for a menu or the player is inside the milk store.
        if (WorldController.isGamePaused || (Cursor.lockState != CursorLockMode.Locked) || playerController.IsInMilkStore)
        {
            return;
        }

        // Dont allow clicks on visible UI
        bool pointOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if(Cursor.visible && pointOverUI)
        {
            return;
        }

        if (throwCooldown > 0f)
        {
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame && throwCooldown <= 0f)
        {
            ThrowMilk();
        }
        else if (mouse.rightButton.wasPressedThisFrame)
        {
            PlaceMilk();
        }
    }

    /// <summary>
    /// Handles the logic for throwing the milk projectile.
    /// </summary>
    private void ThrowMilk()
    {
        // Convert the local offset into a world position
        Vector3 projectileSpawnPoint = transform.TransformPoint(projectileSpawnPointOffset);

        // Match the projectiles start rotation to the camera
        Quaternion projectileRotation = transform.rotation;

        Rigidbody spawnedProjectile = Instantiate(projectilePrefab, projectileSpawnPoint, projectileRotation);

        // The player has thrown
        isWaitingForFirstThrow = false;

        IgnorePlayerCollisions(spawnedProjectile);

        // Get the players movement
        Vector3 inheritedPlayerVelocity = playerRigidbody.linearVelocity * playerVelocityMultiplier;

        // Get the cameras direction
        Vector3 throwVelocity = transform.forward.normalized * throwStrength;

        // Give the crate one starting velocity
        spawnedProjectile.linearVelocity = inheritedPlayerVelocity + throwVelocity;

        // Add random rotation
        Vector3 randomTorque = Random.insideUnitSphere * randomTorqueStrength;

        spawnedProjectile.AddTorque(randomTorque, ForceMode.Impulse);

        throwCooldown = throwMaxCooldown;
    }

    /// <summary>
    /// Places a milk in front of the player without throwing it
    /// </summary>
    private void PlaceMilk()
    {
        Vector3 projectileSpawnPoint = transform.TransformPoint(projectileSpawnPointOffset);

        Quaternion projectileRotation = transform.rotation;

        Rigidbody placedProjectile = Instantiate(projectilePrefab, projectileSpawnPoint, projectileRotation);

        IgnorePlayerCollisions(placedProjectile);

        // No rotation or movement
        placedProjectile.linearVelocity = Vector3.zero;
        placedProjectile.angularVelocity = Vector3.zero;

        MilkCrate milkCrate = placedProjectile.GetComponent<MilkCrate>();

        if (milkCrate != null)
        {
            milkCrate.DisableBouncing();
        }
        else
        {
            Debug.LogWarning(
                "MilkThrowing: The placed projectile has no MilkCrate component.");
        }

        throwCooldown = throwMaxCooldown;
    }

    /// <summary>
    /// Stops a new projectile from colliding with the player
    /// </summary>
    /// <param name="spawnedProjectile">The rigidbody that belongs to the projectile</param>
    private void IgnorePlayerCollisions(Rigidbody spawnedProjectile)
    {
        Collider[] projectileColliders = spawnedProjectile.GetComponentsInChildren<Collider>();

        foreach(Collider projectileCollider in projectileColliders)
        {
            foreach(Collider playerCollider in playerColliders)
            {
                Physics.IgnoreCollision(projectileCollider, playerCollider);
            }
        }
    }

    /// <summary>
    /// Show the throwing hint if no milk has been thrown
    /// </summary>
    private void UpdateThrowTutorialHint()
    {
        bool isCurrentlyInMilkStore = playerController.IsInMilkStore;

        // Remember the player was in the milk store
        if (isCurrentlyInMilkStore)
        {
            wasInMilkStore = true;
            return;
        }

        // Start the timer when the player goes outside
        if (wasInMilkStore)
        {
            wasInMilkStore = false;
            throwHintTimer = 0f;
            isWaitingForFirstThrow = true;
        }

        if (!isWaitingForFirstThrow)
        {
            return;
        }

        if(WorldController.isGamePaused || (GameManager.Instance != null && !GameManager.Instance.IsRoundRunning))
        {
            return;
        }

        throwHintTimer += Time.deltaTime;

        if(throwHintTimer < throwHintDelay)
        {
            return;
        }

        isWaitingForFirstThrow = false;

        if(TutorialHintController.Instance != null)
        {
            TutorialHintController.Instance.ShowHint("Throwing Milk", "Press the LEFT MOUSE BUTTON to throw a milk create.", "throw_milk");
        }
    }
}
