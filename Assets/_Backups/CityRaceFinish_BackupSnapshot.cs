// Snapshot before City Car Racing integration changes.
// Original source follows, line-commented to avoid adding duplicate runtime types.
using UnityEngine;
public sealed class CityRaceFinish_BackupSnapshot : MonoBehaviour
{
// using System.Collections.Generic;
// using UnityEngine;
// using UnityEngine.SceneManagement;
// 
// public class CityRaceFinish : MonoBehaviour
// {
//     public GameObject playerCar;
//     private readonly List<string> earlierFinishers = new List<string>();
//     private readonly HashSet<int> registered = new HashSet<int>();
//     private bool playerFinished;
// 
//     public bool RaceFinished => playerFinished;
//     public int PlayerPosition { get; private set; }
//     public string WinnerName { get; private set; }
//     public float FinishTime { get; private set; }
//     public IReadOnlyList<string> Finishers => earlierFinishers;
// 
//     private void Awake()
//     {
//         Finish legacy = GetComponent<Finish>();
//         if (legacy != null) legacy.enabled = false;
// 
//         Collider line = GetComponent<Collider>();
//         if (line != null)
//         {
//             line.enabled = true;
//             line.isTrigger = true;
//         }
// 
//         if (playerCar == null)
//         {
//             PlayerCarControler controller = FindFirstObjectByType<PlayerCarControler>();
//             if (controller != null) playerCar = controller.gameObject;
//         }
//     }
// 
// private void OnTriggerEnter(Collider other)
//     {
//         if (playerFinished || other == null) return;
// 
//         PlayerCarControler player = other.GetComponentInParent<PlayerCarControler>();
//         if (player != null && (playerCar == null || player.gameObject == playerCar))
//         {
//             FinishPlayer();
//             return;
//         }
// 
//         OpponentCar opponent = other.GetComponentInParent<OpponentCar>();
//         if (opponent == null) return;
//         int id = opponent.gameObject.GetHashCode();
//         if (!registered.Add(id)) return;
// 
//         string name = opponent.gameObject.name.ToLowerInvariant();
//         string driver = name.Contains("opponentcar2") ? "Arti Shinde" :
//                         name.Contains("opponentcar1") ? "Girish Sonar" : "Krutika Sonawne";
//         earlierFinishers.Add(driver);
//         Debug.Log(driver + " crossed the finish line.");
//     }
// 
//     private void FinishPlayer()
//     {
//         if (playerFinished) return;
//         playerFinished = true;
//         PlayerPosition = Mathf.Clamp(earlierFinishers.Count + 1, 1, 4);
//         WinnerName = PlayerPosition == 1 ? "Krishna Patil" : earlierFinishers[0];
//         FinishTime = Mathf.Max(0f, Time.timeSinceLevelLoad - 3f);
// 
//         PlayerPrefs.SetInt("LastRacePosition", PlayerPosition);
//         PlayerPrefs.SetFloat("LastRaceTime", FinishTime);
//         PlayerPrefs.SetString("LastRaceWinner", WinnerName);
//         PlayerPrefs.Save();
// 
//         Time.timeScale = 0f;
//         Debug.Log("Player finished " + PlayerPosition + "/4 in " + FinishTime.ToString("F2") + " seconds. Winner: " + WinnerName);
//     }
// 
//     public void RestartRace()
//     {
//         Time.timeScale = 1f;
//         SceneManager.LoadScene(SceneManager.GetActiveScene().name);
//     }
// 
//     public void OpenGarage()
//     {
//         Time.timeScale = 1f;
//         PlayerPrefs.SetInt("OpenGarageOnLoad", 1);
//         SceneManager.LoadScene("Garage");
//     }
// 
//     public void OpenMainMenu()
//     {
//         Time.timeScale = 1f;
//         PlayerPrefs.SetInt("OpenGarageOnLoad", 0);
//         SceneManager.LoadScene("Garage");
//     }
// }
}
