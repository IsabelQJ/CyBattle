using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using UnityEngine.UI;

public class PlayerCheck : MonoBehaviour
{
    public int maxPlayersInRoom = 2;
    [Tooltip("Jugadores mínimos para poder entrar a la arena.")]
    public int minPlayersToStart = 2;
    public Text currentPlayers;
    public GameObject hint1, hint2;
    public GameObject enterButton;

    // Update is called once per frame
    void Update()
    {
        // Al salir de la sala CurrentRoom es nulo mientras carga la escena siguiente.
        if (!PhotonNetwork.InRoom)
        {
            return;
        }
        int playerCount = PhotonNetwork.CurrentRoom.PlayerCount;

        if (playerCount >= maxPlayersInRoom)
        {
            PhotonNetwork.CurrentRoom.IsOpen = false;
        }

        bool canStart = playerCount >= Mathf.Min(minPlayersToStart, maxPlayersInRoom);
        hint1.SetActive(!canStart);
        hint2.SetActive(!canStart);
        enterButton.SetActive(canStart);

        if (enterButton.activeInHierarchy != true)
        {
            currentPlayers.text = playerCount.ToString() + "/" + maxPlayersInRoom.ToString();
        }
        else
        {
			currentPlayers.text = "";
		}
    }

    public void EnterTheArena()
    {
        // Al empezar la partida se cierra la sala para que nadie entre a media ronda.
        PhotonNetwork.CurrentRoom.IsOpen = false;
		this.gameObject.SetActive(false);
	}
}
