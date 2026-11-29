using UnityEngine;
using System;
using System.Globalization;

/// <summary>
/// Save the final results when a round finishes
/// </summary>
public class ScoreSaveSystem : MonoBehaviour
{
    private const string SavedResultsKey = "SavedRoundResults";
    private const int MaximumSavedResults = 50;

    private bool hasSavedCurrentRound;

    void Start()
    {
        if(GameManager.Instance == null)
        {
            Debug.LogError("ScoreSaveSystem: GameManager could not be found");

            enabled = false;
            return;
        }

        GameManager.Instance.RoundCompleted += SaveCurrentRound;
    }

    /// <summary>
    /// Collect and save the data from the current round
    /// </summary>
    private void SaveCurrentRound()
    {
        if (hasSavedCurrentRound)
        {
            return;
        }

        GameManager gameManager = GameManager.Instance;

        int deliveriesCompleted = gameManager.TotalCheckpoints - gameManager.RemainingCheckpoints;
        bool routeCompleted = gameManager.TotalCheckpoints > 0 && gameManager.RemainingCheckpoints == 0;

        SavedRoundResult result = new SavedRoundResult(DateTime.Now.ToString("dd/MM/yyyy HH:mm"), gameManager.Score, deliveriesCompleted, gameManager.TotalCheckpoints, gameManager.BottlesBroken, gameManager.CompletionTime, gameManager.RouteNumber, routeCompleted);

        SavedRoundResultCollection collection = LoadResults();

        collection.results.Add(result);

        // most recent round - First
        SortResults(collection);

        // Stop the PlayerPrefs value from growing
        if(collection.results.Count > MaximumSavedResults)
        {
            collection.results.RemoveRange(MaximumSavedResults, collection.results.Count - MaximumSavedResults);
        }

        string json = JsonUtility.ToJson(collection);

        PlayerPrefs.SetString(SavedResultsKey, json);
        PlayerPrefs.Save();

        Debug.Log("ScoreSaveSystem: Round results saved");
    }

    /// <summary>
    /// Loads the saved round results
    /// </summary>
    /// <returns></returns>
    public static SavedRoundResultCollection LoadResults()
    {
        string json = PlayerPrefs.GetString(SavedResultsKey, "");

        if (string.IsNullOrEmpty(json))
        {
            return new SavedRoundResultCollection();
        }

        SavedRoundResultCollection collection = JsonUtility.FromJson<SavedRoundResultCollection>(json);

        if(collection == null || collection.results == null)
        {
            return new SavedRoundResultCollection();
        }

        SortResults(collection);

        return collection;
    }

    /// <summary>
    /// Sorts the rounds from newest to oldest
    /// </summary>
    /// <param name="collection"></param>
    private static void SortResults(SavedRoundResultCollection collection)
    {
        collection.results.Sort((first, second) =>
        {
            bool firstDateValid = DateTime.TryParseExact(first.date, "dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime firstDate);
            bool secondDateValid = DateTime.TryParseExact(second.date, "dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime secondDate);

            if(firstDateValid && secondDateValid)
            {
                return secondDate.CompareTo(firstDate);
            }

            if (firstDateValid)
            {
                return -1;
            }

            if (secondDateValid)
            {
                return 1;
            }

            return 0;
        });
    }

    private void OnDestroy()
    {
        if(GameManager.Instance != null)
        {
            GameManager.Instance.RoundCompleted -= SaveCurrentRound;
        }
    }
}
