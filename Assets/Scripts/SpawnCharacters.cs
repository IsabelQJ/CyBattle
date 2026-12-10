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

            // Modo offline: los demás lugares de la partida los ocupan bots.
            if (PhotonNetwork.OfflineMode)
            {
                gameObject.AddComponent<OfflineBots>().Spawn(character.name, spawnPoints, spawnIndex);
            }
		}
    }

    // Usar PlayerCount repetía punto si alguien salía y entraba otro jugador.
    // Cada jugador reserva su punto en sus propiedades. Como dos jugadores pueden entrar
    // casi al mismo tiempo, a quienes entraron antes y aún no reservan se les asigna
    // (de forma simulada y determinista, por ActorNumber) el punto que van a tomar.
    int ClaimFreeSpawnIndex()
    {
        HashSet<int> used = new HashSet<int>();
        foreach (Player other in PhotonNetwork.PlayerListOthers)
        {
            int claimed;
            if (TryGetClaim(other, out claimed))
            {
                used.Add(claimed);
            }
        }

        Player[] players = PhotonNetwork.PlayerList;
        System.Array.Sort(players, (a, b) => a.ActorNumber.CompareTo(b.ActorNumber));

        int index = 0;
        foreach (Player p in players)
        {
            int claimed;
            if (!p.IsLocal && TryGetClaim(p, out claimed))
            {
                continue;
            }
            int free = FirstFree(used);
            if (p.IsLocal)
            {
                index = free;
                break;
            }
            used.Add(free);
        }

        Hashtable props = new Hashtable();
        props[SpawnKey] = index;
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        return index;
    }

    static bool TryGetClaim(Player p, out int index)
    {
        object value;
        if (p.CustomProperties.TryGetValue(SpawnKey, out value) && value is int)
        {
            index = (int)value;
            return true;
        }
        index = -1;
        return false;
    }

    int FirstFree(HashSet<int> used)
    {
        int index = 0;
        while (used.Contains(index) && index < spawnPoints.Length - 1)
        {
            index++;
        }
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
