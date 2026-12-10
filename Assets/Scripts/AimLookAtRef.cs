using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class AimLookAtRef : MonoBehaviour
{
    private GameObject LookAtObject;
    public bool isDead = false;

    // Start is called before the first frame update
    void Start()
    {
        LookAtObject = GameObject.Find("AimRef");

	}

    // Update is called once per frame
    void FixedUpdate()
    {
        // Los bots mueven su propia referencia de mira (BotController).
        if (PlayerIdentity.IsLocalHuman(this.gameObject.GetComponentInParent<PhotonView>()) && isDead == false)
        {
            this.transform.position = LookAtObject.transform.position;
        }
    }
}
