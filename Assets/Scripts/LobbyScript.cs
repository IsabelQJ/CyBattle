using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class LobbyScript : MonoBehaviourPunCallbacks
{
    TypedLobby killCount = new TypedLobby("killCount", LobbyType.Default);
	TypedLobby teamBattle = new TypedLobby("teamBattle", LobbyType.Default);
	TypedLobby noRespawn = new TypedLobby("noRespawn", LobbyType.Default);

	public GameObject roomNumber;

	private string levelName = "";
	private TypedLobby selectedLobby;
	private bool joining = false;
	private static string baseNickName = null;
	private string pendingLevel = null;
	private TypedLobby pendingLobby;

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
		if (PhotonNetwork.IsConnected)
		{
			// OnDisconnected carga el menú principal.
			PhotonNetwork.Disconnect();
		}
		else
		{
			SceneManager.LoadScene("MainMenu");
		}
    }

    public void JoinGameKillCount()
    {
		JoinMode("KillCount", killCount);
    }

	public void JoinGameTeamBattle()
	{
		JoinMode("TeamBattle", teamBattle);
	}

	public void JoinGameNoRespawn()
	{
		JoinMode("NoRespawn", noRespawn);
	}

	// Se busca sala directamente en el lobby del modo, sin depender de OnJoinedLobby.
	// Así se evita entrar a una sala sin nivel si PUN vuelve a unirse a un lobby
	// automáticamente al regresar de una partida.
	void JoinMode(string level, TypedLobby lobby)
	{
		if (joining)
		{
			return;
		}
		if (!PhotonNetwork.IsConnectedAndReady || PhotonNetwork.Server != ServerConnection.MasterServer)
		{
			// Al volver de una partida PUN tarda un momento en reconectar con el servidor
			// maestro. Antes el clic se perdía; ahora se recuerda y se entra al reconectar.
			pendingLevel = level;
			pendingLobby = lobby;
			Debug.Log("Reconectando con el servidor; se entrará a la sala al terminar.");
			return;
		}

		pendingLevel = null;
		joining = true;
		levelName = level;
		selectedLobby = lobby;

		// Limpia el punto de aparición reservado en una partida anterior.
		Hashtable props = new Hashtable();
		props[SpawnCharacters.SpawnKey] = null;
		PhotonNetwork.LocalPlayer.SetCustomProperties(props);

		PhotonNetwork.JoinRandomRoom(null, 0, MatchmakingMode.FillRoom, selectedLobby, null);
	}

	public override void OnConnectedToMaster()
	{
		if (pendingLevel != null)
		{
			JoinMode(pendingLevel, pendingLobby);
		}
	}

	public override void OnJoinRandomFailed(short returnCode, string message)
	{
		RoomOptions roomOptions = new RoomOptions();
		roomOptions.MaxPlayers = 6;
		// Nombre nulo: el servidor asigna uno único y no hay colisiones de nombre.
		PhotonNetwork.CreateRoom(null, roomOptions, selectedLobby);
	}

	public override void OnCreateRoomFailed(short returnCode, string message)
	{
		Debug.LogWarning("No se pudo crear la sala: " + message);
		joining = false;
	}

	public override void OnJoinRoomFailed(short returnCode, string message)
	{
		Debug.LogWarning("No se pudo entrar a la sala: " + message);
		joining = false;
	}

	public override void OnDisconnected(DisconnectCause cause)
	{
		baseNickName = null;
		SceneManager.LoadScene("MainMenu");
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
	// Ojo: en quien se une a una sala existente, PUN entrega OnJoinedRoom después de cargar
	// la escena del juego (este script ya no existe), por eso NickNamesScript también lo llama.
	public static void EnsureUniqueNickName()
	{
		// Se parte del apodo original para no acumular sufijos entre partidas.
		if (string.IsNullOrEmpty(baseNickName))
		{
			baseNickName = PhotonNetwork.LocalPlayer.NickName;
		}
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
