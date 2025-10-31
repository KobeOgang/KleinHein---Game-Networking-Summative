using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;

public class GameTimer : MonoBehaviourPunCallbacks
{
    [Header("Timer Settings")]
    [SerializeField] private float matchDuration = 300f;
    [SerializeField] private TMP_Text timerText;

    [Header("End Game UI")]
    [SerializeField] private GameObject endGamePanel;
    [SerializeField] private TMP_Text winnerText;

    [Header("Scene Settings")]
    [SerializeField] private string lobbySceneName = "LobbyScene";
    [SerializeField] private float endGameDisplayDelay = 2f;
    [SerializeField] private float returnToLobbyDelay = 5f;

    private float timeRemaining;
    private bool timerRunning = true;
    private bool gameEnded = false;

    void Start()
    {
        timeRemaining = matchDuration;

        if (endGamePanel != null)
        {
            endGamePanel.SetActive(false);
        }
    }

    void Update()
    {
        if (!timerRunning || gameEnded) return;

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0)
        {
            timeRemaining = 0;
            timerRunning = false;

            if (PhotonNetwork.IsMasterClient)
            {
                EndGame();
            }
        }

        UpdateTimerDisplay();
    }

    private void UpdateTimerDisplay()
    {
        if (timerText == null) return;

        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);

        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    private void EndGame()
    {
        if (gameEnded) return;

        List<Player> winners = GetWinners();
        string winnerNames = "";
        int winnerKills = 0;

        if (winners.Count == 0)
        {
            winnerNames = "Nobody";
            winnerKills = 0;
        }
        else
        {
            winnerKills = PlayerStats.GetKills(winners[0]);

            for (int i = 0; i < winners.Count; i++)
            {
                winnerNames += winners[i].NickName;
                if (i < winners.Count - 1)
                {
                    winnerNames += "|";
                }
            }
        }

        photonView.RPC("DisplayEndGameScreen", RpcTarget.All, winnerNames, winnerKills);
    }

    private List<Player> GetWinners()
    {
        List<Player> winners = new List<Player>();
        int highestKills = 0;

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            int kills = PlayerStats.GetKills(player);
            if (kills > highestKills)
            {
                highestKills = kills;
                winners.Clear();
                winners.Add(player);
            }
            else if (kills == highestKills && kills > 0)
            {
                winners.Add(player);
            }
        }

        return winners;
    }

    [PunRPC]
    private void DisplayEndGameScreen(string winnerNames, int winnerKills)
    {
        if (gameEnded) return;
        gameEnded = true;

        Time.timeScale = 0f;

        StartCoroutine(ShowEndGameAndReturnToLobby(winnerNames, winnerKills));
    }

    private IEnumerator ShowEndGameAndReturnToLobby(string winnerNames, int winnerKills)
    {
        yield return new WaitForSecondsRealtime(endGameDisplayDelay);

        if (endGamePanel != null)
        {
            endGamePanel.SetActive(true);
        }

        if (winnerText != null)
        {
            if (winnerNames == "Nobody")
            {
                winnerText.text = "No Winner - It's a Draw!";
            }
            else
            {
                string[] names = winnerNames.Split('|');

                if (names.Length == 1)
                {
                    winnerText.text = $"{names[0]} Wins!\n{winnerKills} Kills";
                }
                else
                {
                    winnerText.text = "It's a Tie!\n";
                    for (int i = 0; i < names.Length; i++)
                    {
                        winnerText.text += $"{names[i]} - {winnerKills} Kills";
                        if (i < names.Length - 1)
                        {
                            winnerText.text += "\n";
                        }
                    }
                }
            }
        }

        Debug.Log($"🏆 Game ended! Winner(s): {winnerNames} with {winnerKills} kills");

        yield return new WaitForSecondsRealtime(returnToLobbyDelay);

        Time.timeScale = 1f;

        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.LoadLevel(lobbySceneName);
        }
    }
}
