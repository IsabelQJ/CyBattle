using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using UnityEngine.UI;
using Hashtable = ExitGames.Client.Photon.Hashtable;

// El tiempo de la partida se calcula a partir de una marca de tiempo del servidor
// guardada en la sala, así todos los clientes ven el mismo tiempo restante.
public class Timer : MonoBehaviour
{
    const string MatchStartKey = "matchStart";

    public Text minutesText;
    public Text secondsText;
    public int minutes = 4;
    public int seconds = 59;
    public GameObject Canvas;
    [HideInInspector]
    public bool timeStop = false;

    private int durationMs;
    private bool counting = false;

	private void Start()
	{
		durationMs = (minutes * 60 + seconds) * 1000;
		minutesText.text = minutes.ToString();
		secondsText.text = seconds.ToString("00");
	}

	// Se llama en todos los clientes cuando alguien elige color. Es idempotente:
	// el host guarda la hora de inicio una sola vez y cada cliente cuenta localmente.
	public void BeginTimer()
    {
        if (PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom != null
            && !PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(MatchStartKey))
        {
            Hashtable props = new Hashtable();
            props[MatchStartKey] = PhotonNetwork.ServerTimestamp;
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);
        }

        if (!counting)
        {
            counting = true;
            InvokeRepeating("TimeCountDown", 0, 0.25f);
        }
    }

    void TimeCountDown()
    {
        if (this.gameObject.GetComponent<NickNamesScript>().noRespawn == true)
        {
            minutesText.text = "";
            secondsText.text = "";
            return;
        }

        object startValue = null;
        if (PhotonNetwork.CurrentRoom == null
            || !PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(MatchStartKey, out startValue)
            || !(startValue is int))
        {
            // Aún no llega la hora de inicio del host.
            return;
        }

        int elapsedMs = unchecked(PhotonNetwork.ServerTimestamp - (int)startValue);
        int remainingMs = Mathf.Max(0, durationMs - elapsedMs);
        int remainingSeconds = Mathf.CeilToInt(remainingMs / 1000f);
        minutes = remainingSeconds / 60;
        seconds = remainingSeconds % 60;
        minutesText.text = minutes.ToString();
        secondsText.text = seconds.ToString("00");

        if (remainingMs <= 0)
        {
            // Se detiene para no llamar TimeOver() cada segundo.
            CancelInvoke("TimeCountDown");
            timeStop = true;
            if (this.gameObject.GetComponent<NickNamesScript>().teamMode == false)
            {
                Canvas.GetComponent<KillCount>().countDown = false;
                Canvas.GetComponent<KillCount>().TimeOver();
            }
            else
            {
                Canvas.GetComponent<TeamKillCount>().countDown = false;
                Canvas.GetComponent<TeamKillCount>().TimeOver();
            }
        }
    }
}
