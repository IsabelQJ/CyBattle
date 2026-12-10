using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class SpawnCharacters : MonoBehaviour
{
    public const string SpawnKey = "spawn";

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
            
            int spawnIndex = ClaimFreeSpawnIndex();
            PhotonNetwork.Instantiate(character.name, spawnPoints[spawnIndex].position, spawnPoints[spawnIndex].rotation);

            if (PhotonNetwork.IsMasterClient && FindObjectOfType<WeaponPickups>() == null)
            {
                SpawnWeaponsStart();
            }
		}
    }

    // Usar PlayerCount repetía punto si alguien salía y entraba otro jugador.
    // Cada jugador reserva su punto en sus propiedades y se elige el primero libre.
    int ClaimFreeSpawnIndex()
    {
        HashSet<int> used = new HashSet<int>();
        foreach (Player other in PhotonNetwork.PlayerListOthers)
        {
            object claimed;
            if (other.CustomProperties.TryGetValue(SpawnKey, out claimed) && claimed is int)
            {
                used.Add((int)claimed);
            }
        }

        int index = 0;
        while (used.Contains(index) && index < spawnPoints.Length - 1)
        {
            index++;
        }

        Hashtable props = new Hashtable();
        props[SpawnKey] = index;
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        return index;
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
