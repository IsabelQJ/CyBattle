using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

// Las armas son objetos de sala. El host decide quién recoge cada una: antes, si dos
// jugadores la tocaban casi a la vez, los dos recibían la munición.
public class WeaponPickups : MonoBehaviour
{
    private AudioSource audioPlayer;
    public float respawnTime = 5;
    public int weaponType = 1;
    public int ammoRefillAmt = 60;
    private bool available = true;

    // Start is called before the first frame update
    void Start()
    {
        audioPlayer = GetComponent<AudioSource>();
    }

	private void OnTriggerEnter(Collider other)
	{
        if (!available || !other.CompareTag("Player"))
        {
            return;
        }

        // El trigger se dispara en todos los clientes; solo el cliente del jugador
        // que tocó el arma pide recogerla.
        PhotonView playerView = other.GetComponent<PhotonView>();
        WeaponChangeAdvanced weapons = other.GetComponent<WeaponChangeAdvanced>();
        // Los bots no recogen armas: tienen munición ilimitada del arma inicial.
        if (!PlayerIdentity.IsLocalHuman(playerView) || weapons == null || weapons.isDead)
        {
            return;
        }

        this.GetComponent<PhotonView>().RPC("RequestPickup", RpcTarget.MasterClient);
	}

    // Solo en el host: la primera solicitud se queda con el arma y las demás se ignoran.
    [PunRPC]
    void RequestPickup(PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient || !available)
        {
            return;
        }
        // RpcTarget.All se ejecuta localmente de inmediato y marca el arma como no
        // disponible antes de procesar la siguiente solicitud.
        this.GetComponent<PhotonView>().RPC("PickedUp", RpcTarget.All, info.Sender.ActorNumber);
    }

    [PunRPC]
    void PickedUp(int actorNumber)
    {
        available = false;
        audioPlayer.Play();
        SetVisible(false);
        StopAllCoroutines();
        StartCoroutine(WaitToRespawn());

        if (actorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
        {
            GiveAmmoToLocalPlayer();
        }
    }

    void GiveAmmoToLocalPlayer()
    {
        foreach (GameObject player in GameObject.FindGameObjectsWithTag("Player"))
        {
            PhotonView view = player.GetComponent<PhotonView>();
            WeaponChangeAdvanced weapons = player.GetComponent<WeaponChangeAdvanced>();
            if (PlayerIdentity.IsLocalHuman(view) && weapons != null)
            {
                weapons.ammoAmts[weaponType - 1] += ammoRefillAmt;
                weapons.UpdatePickup();
                return;
            }
        }
    }

    void SetVisible(bool visible)
    {
        if (weaponType == 1)
        {
            this.transform.gameObject.GetComponent<Renderer>().enabled = visible;
        }
        else
        {
            this.transform.GetChild(0).gameObject.SetActive(visible);
        }
        this.transform.gameObject.GetComponent<Collider>().enabled = visible;
    }

	// Cada cliente reactiva el arma por su cuenta al terminar el tiempo,
	// en lugar de que cada uno envíe un RPC "TurnOn" a todos.
	IEnumerator WaitToRespawn()
    {
        yield return new WaitForSeconds(respawnTime);
        available = true;
		SetVisible(true);
	}
}
