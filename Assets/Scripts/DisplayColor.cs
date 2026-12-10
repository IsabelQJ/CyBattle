using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using UnityEngine.UI;
using Photon.Realtime;

public class DisplayColor : MonoBehaviourPunCallbacks
{
    public int[] buttonNumbers;
    public int[] viewID;
    public Color32[] colors;
    public Color32[] teamColors;
    private bool teamMode = false;

    private GameObject namesObject;
    private GameObject waitForPlayers;

    public AudioClip[] gunShotSounds;
    private bool isRespawn = false;

	private void Start()
	{
        namesObject = GameObject.Find("namesBG");
        waitForPlayers = GameObject.Find("Waiting BG");
        InvokeRepeating("CheckTime", 1, 1);
        teamMode = namesObject.GetComponent<NickNamesScript>().teamMode;
        isRespawn = namesObject.GetComponent<NickNamesScript>().noRespawn;
        GetComponent<PlayerMovement>().noRespawn = isRespawn;
        // Nombre y vida sobre la cabeza de los demás jugadores (y bots).
        if (!PlayerIdentity.IsLocalHuman(GetComponent<PhotonView>()) && GetComponent<OverheadHealth>() == null)
        {
            gameObject.AddComponent<OverheadHealth>();
        }
	}

	private void Update()
	{
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (PlayerIdentity.IsLocalHuman(GetComponent<PhotonView>()) && waitForPlayers.activeInHierarchy == false)
            {
                RemoveData();
                RoomExit();
            }
        }
        if (this.GetComponent<Animator>().GetBool("Hit") == true)
        {
            StartCoroutine(Recover());
        }
	}

    public void NoRespawnExit()
    {
        namesObject.GetComponent<NickNamesScript>().eliminationPanel.SetActive(true);
        StartCoroutine(WaitToExit());
    }

    void CheckTime()
    {
        if (namesObject.GetComponent<Timer>().timeStop == true)
        {
			this.gameObject.GetComponent<PlayerMovement>().isDead = true;
            this.gameObject.GetComponent<PlayerMovement>().gameOver = true;
			this.gameObject.GetComponent<WeaponChangeAdvanced>().isDead = true;
			this.gameObject.GetComponentInChildren<AimLookAtRef>().isDead = true;
			this.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
		}
    }

    public void Respawn(string name)
    {
        GetComponent<PhotonView>().RPC("ResetForReplay", RpcTarget.All, name);
    }

    [PunRPC]
    void ResetForReplay(string name)
    {
        for (int i = 0; i < namesObject.GetComponent<NickNamesScript>().names.Length; i++)
        {
            if (name == namesObject.GetComponent<NickNamesScript>().names[i].text)
            {
				this.GetComponent<Animator>().SetBool("Dead", false);
				// En los clientes remotos isDead solo se reiniciaba en el dueño; se sincroniza aquí.
				this.gameObject.GetComponent<PlayerMovement>().isDead = false;
				this.gameObject.GetComponent<WeaponChangeAdvanced>().isDead = false;
				this.gameObject.GetComponentInChildren<AimLookAtRef>().isDead = false;
				this.gameObject.layer = LayerMask.NameToLayer("Default");
                namesObject.GetComponent<NickNamesScript>().healthbars[i].gameObject.GetComponent<Image>().fillAmount = 1;
			}
        }
    }

    // El daño se envía solo al dueño del jugador herido, que es la única autoridad
    // sobre su vida. Antes cada cliente calculaba el daño por su cuenta y, como los
    // disparos de distintos tiradores llegan en distinto orden a cada cliente, la
    // muerte se podía atribuir a tiradores distintos y el marcador no coincidía.
    public void DeliverDamage(string shooterName, string name, float damageAmt)
    {
        PhotonView view = GetComponent<PhotonView>();
        view.RPC("GunDamage", view.Owner, shooterName, name, damageAmt);
    }

    // Se ejecuta solo en el cliente dueño de este jugador.
    [PunRPC]
    void GunDamage(string shooterName, string name, float damageAmt)
    {
        // Disparos que llegan cuando el jugador ya murió (aún en vuelo por la red)
        // no deben volver a contar la muerte.
        if (!GetComponent<PhotonView>().IsMine || this.gameObject.GetComponent<PlayerMovement>().isDead)
        {
            return;
        }
        int slot = FindSlot(name);
        if (slot < 0)
        {
            return;
        }
        // En TeamBattle no hay fuego amigo. Se revisa aquí, en el dueño del herido, para
        // que valga igual para disparos de jugadores en línea y de bots.
        if (SameTeam(FindSlot(shooterName), slot))
        {
            return;
        }
        float health =namesObject.GetComponent<NickNamesScript>().healthbars[slot].fillAmount - damageAmt;
        // RpcTarget.All se ejecuta localmente de inmediato, así que el siguiente
        // disparo que procese este cliente ya ve la vida actualizada.
        if (health <= 0.001f)
        {
            GetComponent<PhotonView>().RPC("ApplyDeath", RpcTarget.All, shooterName, name);
        }
        else
        {
            GetComponent<PhotonView>().RPC("ApplyHealth", RpcTarget.All, name, health);
        }
    }

    [PunRPC]
    void ApplyHealth(string name, float health)
    {
        int slot = FindSlot(name);
        if (slot < 0)
        {
            return;
        }
        this.GetComponent<Animator>().SetBool("Hit", true);
        namesObject.GetComponent<NickNamesScript>().healthbars[slot].fillAmount = health;
    }

    [PunRPC]
    void ApplyDeath(string shooterName, string name)
    {
        int slot = FindSlot(name);
        if (slot < 0)
        {
            return;
        }
        namesObject.GetComponent<NickNamesScript>().healthbars[slot].fillAmount = 0;
        this.GetComponent<Animator>().SetBool("Dead", true);
        this.gameObject.GetComponent<PlayerMovement>().isDead = true;
        this.gameObject.GetComponent<WeaponChangeAdvanced>().isDead = true;
        this.gameObject.GetComponentInChildren<AimLookAtRef>().isDead = true;
        namesObject.GetComponent<NickNamesScript>().RunMessage(shooterName, name);
        this.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
    }

    // Lugares 0-2 son el equipo rojo y 3-5 el verde (igual que TeamKillCount).
    bool SameTeam(int slotA, int slotB)
    {
        if (!teamMode || slotA < 0 || slotB < 0 || slotA == slotB)
        {
            return false;
        }
        int half = namesObject.GetComponent<NickNamesScript>().names.Length / 2;
        return (slotA < half) == (slotB < half);
    }

    int FindSlot(string name)
    {
        Text[] names = namesObject.GetComponent<NickNamesScript>().names;
        for (int i = 0; i < names.Length; i++)
        {
            if (name == names[i].text)
            {
                return i;
            }
        }
        return -1;
    }

    public void RemoveData()
    {
        GetComponent<PhotonView>().RPC("RemoveMe", RpcTarget.All);
    }

    void RoomExit()
    {
        StartCoroutine(GetReadyToLeave());
    }

	// Se llama desde el RPC SelectedColor, que ya corre en todos los clientes;
	// antes cada cliente reenviaba AssignColor a todos (N² RPCs guardados en buffer).
	public void ChooseColor()
    {
		AssignColor();
    }

    public void PlayGunShot(string name, int weaponNumber)
    {
        GetComponent<PhotonView>().RPC("PlaySound", RpcTarget.All, name, weaponNumber);
    }

    [PunRPC]
    void PlaySound(string name, int weaponNumber)
    {
        for (int i = 0; i < namesObject.GetComponent<NickNamesScript>().names.Length; i++)
        {
            if (name == namesObject.GetComponent<NickNamesScript>().names[i].text)
            {
                GetComponent<AudioSource>().clip = gunShotSounds[weaponNumber];
                GetComponent<AudioSource>().Play();
            }
        }
    }

	[PunRPC]
    void AssignColor()
    {
		for (int i = 0; i < viewID.Length; i++)
        {
            if (teamMode == false)
            {
                if (this.GetComponent<PhotonView>().ViewID == viewID[i])
                {
                    this.transform.GetChild(1).GetComponent<Renderer>().material.color = colors[i];
                    namesObject.GetComponent<NickNamesScript>().names[i].gameObject.SetActive(true);
                    namesObject.GetComponent<NickNamesScript>().healthbars[i].gameObject.SetActive(true);
                    namesObject.GetComponent<NickNamesScript>().names[i].text = PlayerIdentity.NameOf(this.GetComponent<PhotonView>());
                }
            }
			else if (teamMode == true)
			{
				if (this.GetComponent<PhotonView>().ViewID == viewID[i])
				{
					this.transform.GetChild(1).GetComponent<Renderer>().material.color = teamColors[i];
					namesObject.GetComponent<NickNamesScript>().names[i].gameObject.SetActive(true);
					namesObject.GetComponent<NickNamesScript>().healthbars[i].gameObject.SetActive(true);
					namesObject.GetComponent<NickNamesScript>().names[i].text = PlayerIdentity.NameOf(this.GetComponent<PhotonView>());
				}
			}
		}
	}

    [PunRPC]
    void RemoveMe()
    {
        for (int i = 0; i < namesObject.gameObject.GetComponent<NickNamesScript>().names.Length; i++)
        {
            if (PlayerIdentity.NameOf(this.GetComponent<PhotonView>()) == namesObject.GetComponent<NickNamesScript>().names[i].text)
            {
                namesObject.GetComponent<NickNamesScript>().names[i].gameObject.SetActive(false);
				namesObject.GetComponent<NickNamesScript>().healthbars[i].gameObject.SetActive(false);
			}
        }
    }

    IEnumerator GetReadyToLeave()
    {
        yield return new WaitForSeconds(1);
        // NickNamesScript.OnLeftRoom carga el Lobby una vez que se salió de la sala.
        // Cargarlo aquí también podía cambiar la escena de toda la sala si el host salía.
        PlayerMovement.LockCursor(false);
		PhotonNetwork.LeaveRoom();
	}

    IEnumerator Recover()
    {
        yield return new WaitForSeconds(0.03f);
        this.GetComponent<Animator>().SetBool("Hit", false);
    }

    IEnumerator WaitToExit()
    {
        yield return new WaitForSeconds(3);
        RemoveMe();
        RoomExit();
    }

}
