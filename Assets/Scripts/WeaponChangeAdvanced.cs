using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;
using Cinemachine;
using UnityEngine.UI;
using Unity.Burst.CompilerServices;

public class WeaponChangeAdvanced : MonoBehaviourPunCallbacks
{
	public TwoBoneIKConstraint leftHand;
	public TwoBoneIKConstraint rightHand;
	public TwoBoneIKConstraint leftThumb;

    private CinemachineVirtualCamera cam;
    private GameObject camObject;
    public MultiAimConstraint[] aimObjects;
    private Transform aimTarget;

	public RigBuilder rig;
    public Transform[] leftTargets;
    public Transform[] rightTargets;
	public Transform[] thumbTargets;
	public GameObject[] weapons;
    private int weaponNumber = 0;
    private Image weaponIcon;
    private Text ammoAmtText;
    public Sprite[] weaponIcons;
    public int[] ammoAmts;
    public GameObject[] muzzleFlash;
    private string shooterName;
    private string gotShotName;
    public float[] damageAmts;
    public bool isDead = false;
    private GameObject choosePanel;

	// Start is called before the first frame update
	void Start()
	{
        choosePanel = GameObject.Find("ChoosePanel");
		weaponIcon = GameObject.Find("WeaponUI").GetComponent<Image>();
        ammoAmtText = GameObject.Find("AmmoAmt").GetComponent <Text>();
		camObject = GameObject.Find("PlayerCam");
		ammoAmts[0] = 60;
		ammoAmts[1] = 0;
		ammoAmts[2] = 0;
		//aimTarget = GameObject.Find("AimRef").transform;
		// Los bots del modo offline también son "IsMine", pero no usan la cámara ni el HUD.
		if (PlayerIdentity.IsLocalHuman(this.gameObject.GetComponent<PhotonView>()))
        {
           // El HUD de munición es compartido: solo el jugador local lo actualiza.
           ammoAmtText.text = ammoAmts[0].ToString();
           cam = camObject.GetComponent<CinemachineVirtualCamera>();
           // La cámara sigue al objetivo que gira con el mouse (incluye inclinación
           // vertical), no al cuerpo del jugador.
           Transform cameraTarget = GetComponent<PlayerMovement>().cameraTarget;
           cam.Follow = cameraTarget;
           cam.LookAt = cameraTarget;
           //Invoke("SetLookAt", 0.1f);
        }
        else
        {
            this.gameObject.GetComponent<PlayerMovement>().enabled = false;
        }
        // Las armas recogibles ahora las crea SpawnCharacters como objetos de sala.
	}


    // Update is called once per frame
    void Update()
    {
        if (Input.GetMouseButtonDown(0) && isDead == false && choosePanel.activeInHierarchy == false && PlayerMovement.AimActive())
        {
            if (PlayerIdentity.IsLocalHuman(this.GetComponent<PhotonView>()) && ammoAmts[weaponNumber] > 0)
            {
                ammoAmts[weaponNumber]--;
				ammoAmtText.text = ammoAmts[weaponNumber].ToString();
				string myName = PlayerIdentity.NameOf(GetComponent<PhotonView>());
				GetComponent<DisplayColor>().PlayGunShot(myName, weaponNumber);
                this.GetComponent<PhotonView>().RPC("GunMuzzleFlash", RpcTarget.All);
                RaycastHit hit;
                // El disparo sale por el centro de la pantalla, donde está la mira.
                Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                this.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                if (Physics.Raycast(ray, out hit, 500))
                {
                    if (hit.transform.gameObject.GetComponent<PhotonView>() != null)
                    {
                        gotShotName = PlayerIdentity.NameOf(hit.transform.gameObject.GetComponent<PhotonView>());
                    }
                    if (hit.transform.gameObject.GetComponent<DisplayColor>() != null)
                    {
						hit.transform.gameObject.GetComponent<DisplayColor>().DeliverDamage(myName, PlayerIdentity.NameOf(hit.transform.gameObject.GetComponent<PhotonView>()), damageAmts[weaponNumber]);
					}
					shooterName = myName;
				}
				this.gameObject.layer = LayerMask.NameToLayer("Default");
			}
        }
        if (Input.GetMouseButtonDown(1) && PlayerIdentity.IsLocalHuman(this.gameObject.GetComponent<PhotonView>()) && isDead == false)
        {
            int next = (weaponNumber + 1) % weapons.Length;
            this.GetComponent<PhotonView>().RPC("SetWeapon", RpcTarget.All, next);
        }
    }

    // Quien entra a la sala después recibe el arma actual de este jugador. Antes cada
    // cambio de arma se guardaba en el buffer del servidor durante toda la partida.
    public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
    {
        if (photonView.IsMine && weaponNumber != 0)
        {
            photonView.RPC("SetWeapon", newPlayer, weaponNumber);
        }
    }

    public void UpdatePickup()
    {
		ammoAmtText.text = ammoAmts[weaponNumber].ToString();
	}
   

    [PunRPC]
    void GunMuzzleFlash()
    {
		int flashIndex = weaponNumber;
		muzzleFlash[flashIndex].SetActive(true);
		StartCoroutine(MuzzleOff(flashIndex));
	}

	// Recibe el índice del arma en lugar de "siguiente arma", así el resultado no
	// depende de cuántos cambios haya recibido antes cada cliente.
	[PunRPC]
	void SetWeapon(int index)
	{
		weaponNumber = Mathf.Clamp(index, 0, weapons.Length - 1);
		for (int i = 0; i < weapons.Length; i++)
		{
			weapons[i].SetActive(false);
		}
		weapons[weaponNumber].SetActive(true);
		leftHand.data.target = leftTargets[weaponNumber];
		rightHand.data.target = rightTargets[weaponNumber];
		leftThumb.data.target = thumbTargets[weaponNumber];
		rig.Build();

		if (PlayerIdentity.IsLocalHuman(photonView))
		{
			weaponIcon.sprite = weaponIcons[weaponNumber];
			ammoAmtText.text = ammoAmts[weaponNumber].ToString();
		}
	}

    // Cada cliente apaga su propio fogonazo localmente; antes cada receptor
    // reenviaba un RPC a todos (N² mensajes por disparo).
    IEnumerator MuzzleOff(int flashIndex)
    {
        yield return new WaitForSeconds(0.03f);
        muzzleFlash[flashIndex].SetActive(false);
    }

}
