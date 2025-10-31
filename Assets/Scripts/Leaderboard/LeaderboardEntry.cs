using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class LeaderboardEntry : MonoBehaviour
{
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text killCountText;

    public void Setup(string playerName, int killCount)
    {
        if (playerNameText != null)
        {
            playerNameText.text = playerName;
        }

        if (killCountText != null)
        {
            killCountText.text = "Kills: " + killCount.ToString();
        }
    }
}
