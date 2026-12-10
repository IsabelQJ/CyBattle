using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class SpawnCharacters : MonoBehaviour
{
    public GameObject character;
    public Transform[] spawnPoints;
    public GameObject[] weapons;
    public Transform[] weaponSpawnPoints;
    public float weaponRespawnTime = 10;

    // Start is called before the first frame update
    void Start()
    {
       if (PhotonNetwork.IsConnected)
        {
            
            PhotonNetwork.Instantiate(character.name, spawnPoints[PhotonNetwork.CurrentRoom.PlayerCount - 1].position, spawnPoints[PhotonNetwork.CurrentRoom.PlayerCount - 1].rotation);

            if (PhotonNetwork.IsMasterClient && FindObjectOfType<WeaponPickups>() == null)
            {
                SpawnWeaponsStart();
            }
		}
    }

    // Objetos de sala: pertenecen a la sala y no al host, así que no se
    // destruyen cuando el host abandona la partida.
    public void SpawnWeaponsStart()
    {
        for (int i = 0; i < weapons.Length; i++)
        {
            PhotonNetwork.InstantiateRoomObject(weapons[i].name, weaponSpawnPoints[i].position, weaponSpawnPoints[i].rotation);
        }
    }
    
}
