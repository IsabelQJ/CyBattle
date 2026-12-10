using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using System.Runtime.CompilerServices;

public class ButtonScript : MonoBehaviour
{
    private GameObject[] players;
    private int myID;
    private GameObject panel;
    private GameObject namesObject;


	private void Start()
	{
        PlayerMovement.LockCursor(false);
        panel = GameObject.Find("ChoosePanel");
        namesObject = GameObject.Find("namesBG");
	}

	public void SelectButton(int buttonNumber)
    {
        players = GameObject.FindGameObjectsWithTag("Player");
        for (int i = 0; i < players.Length; i++)
        {
            if (PlayerIdentity.IsLocalHuman(players[i].GetComponent<PhotonView>()))
            {
                myID = players[i].GetComponent<PhotonView>().ViewID; 
                break;
            }
        }
        GetComponent<PhotonView>().RPC("SelectedColor", RpcTarget.AllBuffered, buttonNumber, myID);
        PlayerMovement.LockCursor(true);
        panel.SetActive(false);
    }

    [PunRPC]
    void SelectedColor(int buttonNumber, int myID)
    {
		players = GameObject.FindGameObjectsWithTag("Player");
        for (int i = 0; i < players.Length; i++)
        {
            players[i].GetComponent<DisplayColor>().viewID[buttonNumber] = myID;
            players[i].GetComponent<DisplayColor>().ChooseColor();
        }
        // En modo offline los bots toman los colores que quedaron libres.
        if (PhotonNetwork.OfflineMode && OfflineBots.Instance != null)
        {
            OfflineBots.Instance.AssignSlots(buttonNumber);
        }
        namesObject.GetComponent<Timer>().BeginTimer();
        this.transform.gameObject.SetActive(false);
	}
}
