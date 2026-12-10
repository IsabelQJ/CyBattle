using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

public class NickNamesScript : MonoBehaviourPunCallbacks
{
	public Text[] names;
	public Image[] healthbars;
	private GameObject waitObject;
	public GameObject displayPanel;
	public Text messageText;
	public int[] kills;
	public bool teamMode = false;
	public bool noRespawn = false;
	public GameObject eliminationPanel;

	private void Start()
	{
		if (noRespawn == true)
		{
			eliminationPanel.SetActive(false);
		}
		displayPanel.SetActive(false);
		for (int i = 0; i < names.Length; i++)
		{
			names[i].gameObject.SetActive(false);
			healthbars[i].gameObject.SetActive(false);
		}
		waitObject = GameObject.Find("Waiting BG");
	}

	//This is for the Waiting screen

	public void ReturnToLobby()
	{
		waitObject.SetActive(false);
		RoomExit();
	}

	void RoomExit()
	{
		StartCoroutine(ToLobby());
	}

	// Se llama desde el RPC GunDamage, que ya se ejecuta en todos los clientes,
	// así que el mensaje se muestra localmente sin reenviar más RPCs.
	public void RunMessage(string win, string lose)
	{
		DisplayMessage(win, lose);
		UpdateKills(win);
	}

	void UpdateKills(string win)
	{
		for (int i = 0; i < names.Length; i++)
		{
			if (win == names[i].text)
			{
				kills[i]++;
			}
		}
	}

	void DisplayMessage(string win, string lose)
	{
		displayPanel.SetActive(true);
		messageText.text = win + " killed " + lose;
		StopCoroutine("SwitchOffMessage");
		StartCoroutine("SwitchOffMessage");
	}

	IEnumerator SwitchOffMessage()
	{
		yield return new WaitForSeconds(3);
		displayPanel.SetActive(false);
	}

	IEnumerator ToLobby()
	{
		yield return new WaitForSeconds(0.4f);
		PlayerMovement.LockCursor(false);
		PhotonNetwork.LeaveRoom();
	}

	// Para quien se une a una sala existente, OnJoinedRoom llega ya en la escena del juego.
	public override void OnJoinedRoom()
	{
		LobbyScript.EnsureUniqueNickName();
	}

	// Oculta del marcador al jugador que salió o se desconectó.
	public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer)
	{
		for (int i = 0; i < names.Length; i++)
		{
			if (names[i].text == otherPlayer.NickName)
			{
				names[i].gameObject.SetActive(false);
				healthbars[i].gameObject.SetActive(false);
			}
		}
	}

	public override void OnLeftRoom()
	{
		if (PhotonNetwork.IsConnected)
		{
			PhotonNetwork.LoadLevel("Lobby");
		}
	}

	// Si se pierde la conexión durante la partida, se regresa al menú principal
	// en lugar de quedarse en una escena sin red.
	public override void OnDisconnected(Photon.Realtime.DisconnectCause cause)
	{
		Debug.LogWarning("Desconectado durante la partida: " + cause);
		PlayerMovement.LockCursor(false);
		UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
	}
}
