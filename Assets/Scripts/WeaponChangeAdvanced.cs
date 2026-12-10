using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;
using Cinemachine;
using UnityEngine.UI;
using Unity.Burst.CompilerServices;

public class WeaponChangeAdvanced : MonoBehaviour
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
		if (this.gameObject.GetComponent<PhotonView>().IsMine == true)
        {
           // El HUD de munición es compartido: solo el jugador local lo actualiza.
           ammoAmtText.text = ammoAmts[0].ToString();
           cam = camObject.GetComponent<CinemachineVirtualCamera>();
           cam.Follow = this.gameObject.transform;
           cam.LookAt = this.gameObject.transform;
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
        if (Input.GetMouseButtonDown(0) && isDead == false && choosePanel.activeInHierarchy == false)
        {
            if (this.GetComponent<PhotonView>().IsMine == true && ammoAmts[weaponNumber] > 0)
            {
                ammoAmts[weaponNumber]--;
				ammoAmtText.text = ammoAmts[weaponNumber].ToString();
				GetComponent<DisplayColor>().PlayGunShot(GetComponent<PhotonView>().Owner.NickName, weaponNumber);
                this.GetComponent<PhotonView>().RPC("GunMuzzleFlash", RpcTarget.All);
                RaycastHit hit;
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                this.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                if (Physics.Raycast(ray, out hit, 500))
                {
                    if (hit.transform.gameObject.GetComponent<PhotonView>() != null)
                    {
                        gotShotName = hit.transform.gameObject.GetComponent<PhotonView>().Owner.NickName;                        
                    }
                    if (hit.transform.gameObject.GetComponent<DisplayColor>() != null)
                    {
						hit.transform.gameObject.GetComponent<DisplayColor>().DeliverDamage(this.GetComponent<PhotonView>().Owner.NickName, hit.transform.gameObject.GetComponent<PhotonView>().Owner.NickName, damageAmts[weaponNumber]);
					}
					shooterName = GetComponent<PhotonView>().Owner.NickName;		
				}
				this.gameObject.layer = LayerMask.NameToLayer("Default");
			}
        }
            if (Input.GetMouseButtonDown(1) && this.gameObject.GetComponent<PhotonView>().IsMine == true && isDead == false)
            {
            //weaponNumber++;
            this.GetComponent<PhotonView>().RPC("Change", RpcTarget.AllBuffered);
                if (weaponNumber > weapons.Length - 1)
                {
                    weaponIcon.GetComponent<Image>().sprite = weaponIcons[0];
                    ammoAmtText.text = ammoAmts[0].ToString();
				    weaponNumber = 0;
                }
                for (int i = 0; i < weapons.Length; i++)
                {
					weapons[i].SetActive(false);
                }
			    weapons[weaponNumber].SetActive(true);
			    weaponIcon.GetComponent<Image>().sprite = weaponIcons[weaponNumber];
			    ammoAmtText.text = ammoAmts[weaponNumber].ToString();
			    leftHand.data.target = leftTargets[weaponNumber];
                rightHand.data.target = rightTargets[weaponNumber];
                leftThumb.data.target = thumbTargets[weaponNumber];
                rig.Build();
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

	[PunRPC]

	public void Change()
	{
		weaponNumber++;
		if (weaponNumber > weapons.Length - 1)
		{
			weaponNumber = 0;
		}
		for (int i = 0; i < weapons.Length; i++)
		{

			weapons[i].SetActive(false);
		}
		weapons[weaponNumber].SetActive(true);
		leftHand.data.target = leftTargets[weaponNumber];
		rightHand.data.target = rightTargets[weaponNumber];
		leftThumb.data.target = thumbTargets[weaponNumber];
		rig.Build();
	}

    // Cada cliente apaga su propio fogonazo localmente; antes cada receptor
    // reenviaba un RPC a todos (N² mensajes por disparo).
    IEnumerator MuzzleOff(int flashIndex)
    {
        yield return new WaitForSeconds(0.03f);
        muzzleFlash[flashIndex].SetActive(false);
    }

}
