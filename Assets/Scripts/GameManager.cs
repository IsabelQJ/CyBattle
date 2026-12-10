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
    [Tooltip("Botón para jugar sin conexión contra bots. Si se deja vacío se crea uno al iniciar.")]
    public Button offlineButton;

    // Start is called before the first frame update
    void Start()
    {
        connecting.SetActive(false);
        if (offlineButton == null)
        {
            offlineButton = CreateOfflineButton();
        }
        if (offlineButton != null)
        {
            offlineButton.onClick.AddListener(OfflineButton);
        }
    }

    // Juega sin conexión: Photon simula la sala localmente y los lugares vacíos los
    // ocupan bots (ver OfflineBots). No hace falta esperar a otros jugadores.
    public void OfflineButton()
    {
        if (connecting.activeSelf || PhotonNetwork.IsConnected)
        {
            return;
        }
        string nick = playerNickname.text.Trim();
        PhotonNetwork.LocalPlayer.NickName = nick != "" ? nick : "Jugador";
        connecting.SetActive(true);
        // Activar el modo offline llama de inmediato a OnConnectedToMaster, que carga el Lobby.
        PhotonNetwork.OfflineMode = true;
    }

    // La escena no tiene el botón: se crea entre "Enter Button" y "Exit Button".
    Button CreateOfflineButton()
    {
        GameObject enter = GameObject.Find("Enter Button");
        if (enter == null)
        {
            return null;
        }
        RectTransform enterRect = enter.GetComponent<RectTransform>();
        GameObject exit = GameObject.Find("Exit Button");
        Vector2 position = enterRect.anchoredPosition + new Vector2(0f, -95f);
        if (exit != null)
        {
            position = (enterRect.anchoredPosition + exit.GetComponent<RectTransform>().anchoredPosition) * 0.5f;
        }

        GameObject go = new GameObject("Offline Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.layer = enter.layer;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(enterRect.parent, false);
        rect.SetSiblingIndex(enterRect.GetSiblingIndex() + 1);
        rect.anchorMin = enterRect.anchorMin;
        rect.anchorMax = enterRect.anchorMax;
        rect.pivot = enterRect.pivot;
        rect.sizeDelta = enterRect.sizeDelta;
        rect.anchoredPosition = position;
        go.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.85f);

        GameObject label = new GameObject("Text", typeof(RectTransform), typeof(Text));
        label.layer = enter.layer;
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        Text text = label.GetComponent<Text>();
        Text reference = connecting.GetComponentInChildren<Text>(true);
        text.font = reference != null ? reference.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = "OFFLINE\n<size=14>vs bots</size>";
        text.supportRichText = true;
        text.fontSize = 24;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;

        return go.GetComponent<Button>();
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
