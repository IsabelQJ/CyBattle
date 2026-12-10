using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviourPunCallbacks
{
    public InputField playerNickname;
    private string setName = "";
    public GameObject connecting;

    // Start is called before the first frame update
    void Start()
    {
        connecting.SetActive(false);
    }

    // Update is called once per frame
    public void UpdateText()
    {
        setName = playerNickname.text.Trim();
        PhotonNetwork.LocalPlayer.NickName = setName;
    }

    public void EnterButton()
    {
        // Evita iniciar varias conexiones si se pulsa el botón más de una vez.
        if (setName != "" && !connecting.activeSelf && !PhotonNetwork.IsConnected)
        {
			PhotonNetwork.AutomaticallySyncScene = true;
			PhotonNetwork.ConnectUsingSettings();
            connecting.SetActive(true);
		}
	}

    public void ExitButton()
    {
        Application.Quit();
    }

	public override void OnConnectedToMaster()
	{
        SceneManager.LoadScene("Lobby");
	}

	// Si la conexión falla, se oculta "Connecting" para que el jugador pueda reintentar.
	public override void OnDisconnected(DisconnectCause cause)
	{
		Debug.LogWarning("Desconectado de Photon: " + cause);
		connecting.SetActive(false);
	}

	
}
