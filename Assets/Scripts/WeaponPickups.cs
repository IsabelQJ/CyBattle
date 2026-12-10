using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class WeaponPickups : MonoBehaviour
{
    private AudioSource audioPlayer;
    public float respawnTime = 5;
    public int weaponType = 1;
    public int ammoRefillAmt = 60;

    // Start is called before the first frame update
    void Start()
    {
        audioPlayer = GetComponent<AudioSource>();
    }

	private void OnTriggerEnter(Collider other)
	{
        if (!other.CompareTag("Player"))
        {
            return;
        }

        // El trigger se dispara en todos los clientes; solo el cliente del jugador
        // que recogió el arma la procesa, para no duplicar RPCs ni tocar el HUD ajeno.
        PhotonView playerView = other.GetComponent<PhotonView>();
        WeaponChangeAdvanced weapons = other.GetComponent<WeaponChangeAdvanced>();
        if (playerView == null || !playerView.IsMine || weapons == null || weapons.isDead)
        {
            return;
        }

        this.GetComponent<PhotonView>().RPC("PickedUp", RpcTarget.All);
        weapons.ammoAmts[weaponType - 1] += ammoRefillAmt;
        weapons.UpdatePickup();
	}

    [PunRPC]
    void PickedUp()
    {
        audioPlayer.Play();
        SetVisible(false);
        StopAllCoroutines();
        StartCoroutine(WaitToRespawn());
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
		SetVisible(true);
	}
}
