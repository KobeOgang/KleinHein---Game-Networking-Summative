using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class PlayerStats : MonoBehaviourPunCallbacks, IPunObservable
{
    private const string KILLS_KEY = "Kills";

    private int kills = 0;

    public int Kills => kills;

    void Start()
    {
        if (photonView.IsMine)
        {
            UpdateCustomProperties();
        }
    }

    public void AddKill()
    {
        if (!photonView.IsMine) return;

        kills++;
        UpdateCustomProperties();

        if (LeaderboardManager.Instance != null)
        {
            LeaderboardManager.Instance.UpdateLeaderboard();
        }

        Debug.Log($"🎯 {photonView.Owner.NickName} now has {kills} kills!");
    }

    private void UpdateCustomProperties()
    {
        ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable
        {
            { KILLS_KEY, kills }
        };
        photonView.Owner.SetCustomProperties(props);
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(kills);
        }
        else
        {
            kills = (int)stream.ReceiveNext();
        }
    }

    public static int GetKills(Player player)
    {
        if (player.CustomProperties.TryGetValue(KILLS_KEY, out object killsObj))
        {
            return (int)killsObj;
        }
        return 0;
    }
}
