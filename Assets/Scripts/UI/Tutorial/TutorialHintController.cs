using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class TutorialHintController : MonoBehaviour
{

    public static TutorialHintController Instance { get; private set; }
    [Header("UI")]
    [SerializeField] private GameObject tutorialHintObject;
    [SerializeField] private TMP_Text hintTitle;
    [SerializeField] private TMP_Text hintDescription;

    [Header("Animation")]
    [SerializeField] private Animation hintAnimation;
    [SerializeField] private string animationName = "TutorialHint";

    private Coroutine currentHintCoroutine;

    private const string TutorialPlayerPrefRegistry = "tutorial_registered_keys";
    private readonly Queue<TutorialHint> hintQueue = new Queue<TutorialHint>();
    private readonly HashSet<string> queuedHintKeys = new HashSet<string>();
    
    private class TutorialHint
    {
        public string Title { get; }
        public string Description { get; }
        public string PlayerPrefKey { get; }

        public TutorialHint(string title, string description, string playerPrefKey)
        {
            Title = title;
            Description = description;
            PlayerPrefKey = playerPrefKey;
        }
    }

    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if(hintAnimation == null)
        {
            hintAnimation = tutorialHintObject.GetComponent<Animation>();
        }

        if(hintTitle == null || hintDescription == null || hintAnimation == null)
        {
            Debug.LogError("TutorialHintController: A reference is not assigned.");

            enabled = false;
        }
    }

    /// <summary>
    /// Show a tutorial hint and play the animation
    /// </summary>
    /// <param name="title">The headding for the tutorial hint</param>
    /// <param name="description">An explination for the tutorial hint</param>
    /// <param name="playerPrefName">A name to save the hint to stop from showing multiple times</param>
    public void ShowHint(string title, string description, string playerPrefName)
    {
        string playerPrefKey = GetPlayerPrefKey(playerPrefName);

        // Stop if the player has already seen this hint
        if(PlayerPrefs.GetInt(playerPrefKey, 0) == 1)
        {
            return;
        }

        // Stop the same hint from adding multiple times
        if (queuedHintKeys.Contains(playerPrefKey))
        {
            return;
        }

        TutorialHint newHint = new TutorialHint(title, description, playerPrefKey);

        hintQueue.Enqueue(newHint);
        queuedHintKeys.Add(playerPrefKey);

        // Start immediately if no hints are playing
        if(currentHintCoroutine == null)
        {
            PlayNextHint();
        }
    }

    private void PlayNextHint()
    {
        if(hintQueue.Count == 0)
        {
            tutorialHintObject.SetActive(false);
            return;
        }

        TutorialHint nextHint = hintQueue.Dequeue();
        queuedHintKeys.Remove(nextHint.PlayerPrefKey);

        tutorialHintObject.SetActive(true);

        hintTitle.text = nextHint.Title;
        hintDescription.text = nextHint.Description;

        hintAnimation.Stop();

        if (!hintAnimation.Play(animationName))
        {
            Debug.LogError("TutorialHintController: The animation " + animationName + " could not be played.");

            tutorialHintObject.SetActive(false);
            return;
        }

        // Mark the hint as seen
        PlayerPrefs.SetInt(nextHint.PlayerPrefKey, 1);
        RegisterTutorialPlayerPref(nextHint.PlayerPrefKey);
        PlayerPrefs.Save();

        currentHintCoroutine = StartCoroutine(WaitForHintAnimation());
    }

    private IEnumerator WaitForHintAnimation()
    {
        yield return null;

        while (hintAnimation.IsPlaying(animationName))
        {
            yield return null;
        }

        currentHintCoroutine = null;
        tutorialHintObject.SetActive(false);

        PlayNextHint();
    }

    /// <summary>
    /// Immediately stop the hint
    /// </summary>
    public void HideHint()
    {
        if(currentHintCoroutine != null)
        {
            StopCoroutine(currentHintCoroutine);
            currentHintCoroutine = null;
        }

        hintQueue.Clear();
        queuedHintKeys.Clear();

        hintAnimation.Stop();
        tutorialHintObject.SetActive(false);
    }

    private string GetPlayerPrefKey(string playerPrefName)
    {
        if (playerPrefName.StartsWith("tutorial_"))
        {
            return playerPrefName;
        }

        return "tutorial_" + playerPrefName;
    }

    /// <summary>
    /// Save each tutorial key so they can be deleted if required
    /// </summary>
    private void RegisterTutorialPlayerPref(string playerPrefKey)
    {
        string registeredKeys = PlayerPrefs.GetString(TutorialPlayerPrefRegistry, string.Empty);

        string searchableKeys = "|" + registeredKeys + "|";
        string searchableKey = "|" + playerPrefKey + "|";

        if (searchableKeys.Contains(searchableKey))
        {
            return;
        }

        if (string.IsNullOrEmpty(registeredKeys))
        {
            registeredKeys = playerPrefKey;
        }
        else
        {
            registeredKeys += "|" + playerPrefKey;
        }

        PlayerPrefs.SetString(TutorialPlayerPrefRegistry, registeredKeys);
    }

    /// <summary>
    /// Clear every tutorial hint saved
    /// </summary>
    public void ClearTutorialPlayerPrefs()
    {
        string registeredKeys = PlayerPrefs.GetString(TutorialPlayerPrefRegistry, string.Empty);

        string[] tutorialKeys = registeredKeys.Split('|');

        foreach(string tutorialKey in tutorialKeys)
        {
            if (!string.IsNullOrEmpty(tutorialKey))
            {
                PlayerPrefs.DeleteKey(tutorialKey);
            }
        }

        PlayerPrefs.DeleteKey(TutorialPlayerPrefRegistry);
        PlayerPrefs.Save();

        Debug.Log("TutorialHintController: Tutorial PlayerPrefs cleared");
    }

    private void OnDestroy()
    {
        if(Instance == this)
        {
            Instance = null;
        }
    }
}
