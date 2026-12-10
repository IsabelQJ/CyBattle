using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class PlayerCheck : MonoBehaviour
{
    const string StartedKey = "started";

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
        Room room = PhotonNetwork.CurrentRoom;
        int playerCount = room.PlayerCount;
        bool started = room.CustomProperties.ContainsKey(StartedKey);

        if (playerCount >= maxPlayersInRoom)
        {
            if (room.IsOpen)
            {
                room.IsOpen = false;
            }
        }
        else if (!started && !room.IsOpen)
        {
            // Alguien salió antes de empezar: se reabre la sala para completar el cupo.
            room.IsOpen = true;
        }

        // En modo offline los lugares vacíos los ocupan bots: no hay que esperar a nadie.
        bool canStart = PhotonNetwork.OfflineMode || playerCount >= Mathf.Min(minPlayersToStart, maxPlayersInRoom);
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
        // La marca "started" va primero para que ningún otro cliente la reabra.
        Hashtable props = new Hashtable();
        props[StartedKey] = true;
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
        PhotonNetwork.CurrentRoom.IsOpen = false;
		this.gameObject.SetActive(false);
	}
}
