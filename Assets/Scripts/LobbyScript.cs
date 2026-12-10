using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LobbyScript : MonoBehaviourPunCallbacks
{
    TypedLobby killCount = new TypedLobby("killCount", LobbyType.Default);
	TypedLobby teamBattle = new TypedLobby("teamBattle", LobbyType.Default);
	TypedLobby noRespawn = new TypedLobby("noRespawn", LobbyType.Default);

	public GameObject roomNumber;

	private string levelName = "";
	private static string baseNickName = null;

	private void Start()
	{
		roomNumber.SetActive(false);
		if (string.IsNullOrEmpty(baseNickName))
		{
			baseNickName = PhotonNetwork.LocalPlayer.NickName;
		}
	}
	public void BackToMenu()
    {
		baseNickName = null;
		PhotonNetwork.Disconnect();
        SceneManager.LoadScene("MainMenu");
    }

    public void JoinGameKillCount()
    {
		levelName = "KillCount";
		PhotonNetwork.JoinLobby(killCount);
    }

	public void JoinGameTeamBattle()
	{
		levelName = "TeamBattle";
		PhotonNetwork.JoinLobby(teamBattle);
	}

	public void JoinGameNoRespawn()
	{
		levelName = "NoRespawn";
		PhotonNetwork.JoinLobby(noRespawn);
	}

	public override void OnJoinedLobby()
	{
		PhotonNetwork.JoinRandomRoom();
	}

	public override void OnJoinRandomFailed(short returnCode, string message)
	{
		RoomOptions roomOptions = new RoomOptions();
		roomOptions.MaxPlayers = 6;
		PhotonNetwork.CreateRoom("Arena" + Random.Range(1, 1000), roomOptions);
	}

	public override void OnJoinedRoom()
	{
		roomNumber.SetActive(true);
		EnsureUniqueNickName();

		// Con AutomaticallySyncScene solo el host carga el nivel; los demás
		// clientes lo cargan automáticamente. Cargarlo en todos podía duplicar la carga.
		if (PhotonNetwork.IsMasterClient)
		{
			PhotonNetwork.LoadLevel(levelName);
		}
	}

	// Todo el juego identifica a los jugadores por su apodo, así que debe ser único en la sala.
	void EnsureUniqueNickName()
	{
		// Se parte del apodo original para no acumular sufijos entre partidas.
		string baseName = baseNickName;
		PhotonNetwork.LocalPlayer.NickName = baseName;
		foreach (Player other in PhotonNetwork.PlayerListOthers)
		{
			if (other.NickName == baseName)
			{
				PhotonNetwork.LocalPlayer.NickName = baseName + " " + PhotonNetwork.LocalPlayer.ActorNumber;
				return;
			}
		}
	}
}
