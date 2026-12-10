using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Photon.Pun;

// Modo offline: completa la partida con bots en lugar de esperar a otros jugadores.
// SpawnCharacters lo crea solo con PhotonNetwork.OfflineMode activo. Los bots aparecen
// junto con el jugador, pero no se mueven ni disparan hasta que el jugador elige color;
// en ese momento reciben los lugares (color / equipo) que quedaron libres.
public class OfflineBots : MonoBehaviour
{
    public static OfflineBots Instance { get; private set; }

    static readonly string[] BotNames = { "Bot Alfa", "Bot Bravo", "Bot Charlie", "Bot Delta", "Bot Eco", "Bot Fox", "Bot Golf" };

    [Tooltip("Margen alrededor de los puntos de aparición que cubre la malla de navegación.")]
    public Vector3 navMeshMargin = new Vector3(45f, 15f, 45f);

    private readonly List<BotController> bots = new List<BotController>();
    private Transform[] spawnPoints;
    private NickNamesScript nickNames;
    private Timer matchTimer;
    private bool activated = false;
    private bool winnerShown = false;
    private NavMeshDataInstance navMeshInstance;

    public bool NavMeshReady { get; private set; }
    public bool NoRespawn { get { return nickNames != null && nickNames.noRespawn; } }
    public bool MatchOver { get { return matchTimer != null && matchTimer.timeStop; } }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        if (navMeshInstance.valid)
        {
            navMeshInstance.Remove();
        }
    }

    // Llena los lugares libres de la sala: tantos bots como jugadores admite el modo, menos uno.
    public void Spawn(string prefabName, Transform[] points, int humanSpawnIndex)
    {
        spawnPoints = points;
        GameObject namesObject = GameObject.Find("namesBG");
        nickNames = namesObject.GetComponent<NickNamesScript>();
        matchTimer = namesObject.GetComponent<Timer>();

        PlayerCheck check = FindObjectOfType<PlayerCheck>(true);
        int maxPlayers = check != null ? check.maxPlayersInRoom : points.Length;
        int total = Mathf.Min(maxPlayers, points.Length, nickNames.names.Length);

        BuildNavMesh();

        string humanName = PhotonNetwork.LocalPlayer.NickName;
        int pointIndex = 0;
        for (int i = 0; i < total - 1; i++)
        {
            while (pointIndex == humanSpawnIndex)
            {
                pointIndex++;
            }
            Transform point = points[pointIndex++];
            string botName = BotNames[i % BotNames.Length];
            if (botName == humanName)
            {
                botName += " 2";
            }
            GameObject go = PhotonNetwork.Instantiate(prefabName, point.position, point.rotation, 0, PlayerIdentity.BotData(botName));
            BotController bot = go.AddComponent<BotController>();
            bot.Setup(this, botName);
            bots.Add(bot);
        }
    }

    // Se llama cuando el jugador elige color. Cada bot toma un lugar libre; en el modo por
    // equipos (lugares 0-2 rojo, 3-5 verde) se reparten para que los equipos queden parejos.
    public void AssignSlots(int humanSlot)
    {
        if (activated)
        {
            return;
        }
        activated = true;

        int slotCount = nickNames.names.Length;
        int half = slotCount / 2;
        bool[] taken = new bool[slotCount];
        taken[humanSlot] = true;
        int[] teamSize = new int[2];
        teamSize[humanSlot < half ? 0 : 1]++;

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        foreach (BotController bot in bots)
        {
            int slot = -1;
            if (nickNames.teamMode)
            {
                int team = teamSize[0] <= teamSize[1] ? 0 : 1;
                slot = FirstFree(taken, team * half, team == 0 ? half : slotCount);
                if (slot < 0)
                {
                    slot = FirstFree(taken, 0, slotCount);
                }
            }
            else
            {
                slot = FirstFree(taken, 0, slotCount);
            }
            if (slot < 0)
            {
                break;
            }
            taken[slot] = true;
            teamSize[slot < half ? 0 : 1]++;

            int botViewId = bot.GetComponent<PhotonView>().ViewID;
            foreach (GameObject player in players)
            {
                player.GetComponent<DisplayColor>().viewID[slot] = botViewId;
            }
        }

        // AssignColor colorea y pone en el marcador a cada jugador según su lugar.
        foreach (GameObject player in players)
        {
            player.GetComponent<DisplayColor>().ChooseColor();
        }
        foreach (BotController bot in bots)
        {
            bot.Activate();
        }
    }

    static int FirstFree(bool[] taken, int from, int to)
    {
        for (int i = from; i < to; i++)
        {
            if (!taken[i])
            {
                return i;
            }
        }
        return -1;
    }

    private void Update()
    {
        // Sin reaparición, el jugador gana cuando elimina a todos los bots.
        if (!activated || winnerShown || !NoRespawn)
        {
            return;
        }
        bots.RemoveAll(b => b == null);
        if (bots.Count > 0)
        {
            return;
        }
        GameObject human = LocalHuman();
        if (human != null && !human.GetComponent<PlayerMovement>().isDead)
        {
            winnerShown = true;
            GameObject canvas = GameObject.Find("Canvas");
            if (canvas != null && canvas.GetComponent<KillCount>() != null)
            {
                canvas.GetComponent<KillCount>().NoRespawnWinner(PlayerIdentity.NameOf(human));
            }
        }
    }

    static GameObject LocalHuman()
    {
        foreach (GameObject player in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (PlayerIdentity.IsLocalHuman(player.GetComponent<PhotonView>()))
            {
                return player;
            }
        }
        return null;
    }

    // Lugar (color) del jugador en el marcador, o -1 si aún no tiene.
    public int SlotOf(GameObject player)
    {
        string playerName = PlayerIdentity.NameOf(player);
        for (int i = 0; i < nickNames.names.Length; i++)
        {
            if (nickNames.names[i].text == playerName)
            {
                return i;
            }
        }
        return -1;
    }

    public bool SameTeam(GameObject a, GameObject b)
    {
        if (!nickNames.teamMode)
        {
            return false;
        }
        int slotA = SlotOf(a);
        int slotB = SlotOf(b);
        if (slotA < 0 || slotB < 0)
        {
            return false;
        }
        int half = nickNames.names.Length / 2;
        return (slotA < half) == (slotB < half);
    }

    public Vector3 RandomSpawnPosition()
    {
        return spawnPoints[Random.Range(0, spawnPoints.Length)].position;
    }

    // Las escenas no traen malla de navegación horneada; se genera al cargar el nivel con
    // los colliders del escenario (sin jugadores ni armas) para que los bots rodeen obstáculos.
    // Se construye en segundo plano: mientras tanto los bots caminan en línea recta.
    void BuildNavMesh()
    {
        NavMeshHit existing;
        if (NavMesh.SamplePosition(spawnPoints[0].position, out existing, 2f, NavMesh.AllAreas))
        {
            NavMeshReady = true;
            return;
        }

        Bounds bounds = new Bounds(spawnPoints[0].position, Vector3.zero);
        foreach (Transform point in spawnPoints)
        {
            bounds.Encapsulate(point.position);
        }
        bounds.Expand(navMeshMargin * 2f);

        List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(bounds, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders,
            0, new List<NavMeshBuildMarkup>(), sources);
        sources.RemoveAll(source =>
        {
            Collider col = source.component as Collider;
            return col != null && (col.isTrigger || col.GetComponentInParent<PhotonView>() != null);
        });

        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        NavMeshData data = new NavMeshData(settings.agentTypeID);
        navMeshInstance = NavMesh.AddNavMeshData(data);
        AsyncOperation build = NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, sources, bounds);
        build.completed += op => NavMeshReady = true;
    }
}
