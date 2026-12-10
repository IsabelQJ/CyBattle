using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Photon.Pun;

// Inteligencia de un bot del modo offline. Usa los mismos componentes que un jugador
// (DisplayColor para el daño y el marcador, WeaponChangeAdvanced para el fogonazo y el
// daño del arma); solo reemplaza el teclado y el mouse por decisiones propias.
public class BotController : MonoBehaviour
{
    [Header("Movimiento")]
    public float moveSpeed = 6f;
    [Tooltip("Grados por segundo que gira el cuerpo.")]
    public float turnSpeed = 300f;
    [Tooltip("Distancia a la que el bot prefiere pelear.")]
    public float preferredDistance = 12f;

    [Header("Combate")]
    public float sightRange = 50f;
    [Tooltip("Segundos entre que ve a un enemigo y su primer disparo.")]
    public float reactionTime = 0.6f;
    [Tooltip("Segundos entre disparos.")]
    public float fireInterval = 0.45f;
    [Tooltip("Desviación máxima del disparo en grados (más alto = peor puntería).")]
    public float spreadDegrees = 3.5f;

    const float ThinkInterval = 0.2f;
    const float RepathInterval = 0.5f;
    const float ChestHeight = 1.3f;
    const float EyeHeight = 1.5f;

    private OfflineBots manager;
    private string botName;
    private bool active = false;
    private bool handlingDeath = false;

    private PhotonView view;
    private Rigidbody rb;
    private Animator anim;
    private PlayerMovement movement;
    private WeaponChangeAdvanced weapons;
    private DisplayColor display;
    private Transform aimRef;
    private Vector3 startPos;
    private Quaternion startRot;

    private GameObject target;
    private float targetSince;
    private float nextThink;
    private float nextFire;
    private Vector3 lastKnownEnemyPos;
    private bool hasLastKnown = false;

    private NavMeshPath path;
    private Vector3[] corners = new Vector3[0];
    private int corner;
    private Vector3 pathDestination;
    private float nextRepath;
    private Vector3 wanderPoint;
    private float strafeSign = 1f;
    private float nextStrafeSwitch;
    private Vector3 stuckCheckPos;
    private float nextStuckCheck;
    private float unstuckUntil;
    private Vector3 unstuckDir;

    // Lo que decide Update y aplica FixedUpdate.
    private Vector3 desiredMove;
    private Vector3 lookDir;

    private readonly RaycastHit[] hitBuffer = new RaycastHit[16];

    public string BotName { get { return botName; } }

    public void Setup(OfflineBots owner, string name)
    {
        manager = owner;
        botName = name;
    }

    private void Awake()
    {
        view = GetComponent<PhotonView>();
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
        weapons = GetComponent<WeaponChangeAdvanced>();
        display = GetComponent<DisplayColor>();
        AimLookAtRef aim = GetComponentInChildren<AimLookAtRef>();
        aimRef = aim != null ? aim.transform : null;
        path = new NavMeshPath();
        // El movimiento del bot lo controla este script, no el teclado.
        if (movement != null)
        {
            movement.enabled = false;
        }
    }

    private void Start()
    {
        startPos = transform.position;
        startRot = transform.rotation;
        lookDir = transform.forward;
        // El bot camina un poco más lento que el jugador para que la pelea sea justa.
        if (movement != null)
        {
            moveSpeed = Mathf.Min(moveSpeed, movement.moveSpeed * 0.65f);
        }
    }

    public void Activate()
    {
        active = true;
        nextThink = Time.time + Random.Range(0f, ThinkInterval);
        wanderPoint = manager.RandomSpawnPosition();
    }

    private void Update()
    {
        desiredMove = Vector3.zero;
        if (!active || movement.gameOver || manager.MatchOver)
        {
            return;
        }
        if (movement.isDead)
        {
            if (!handlingDeath)
            {
                handlingDeath = true;
                target = null;
                StartCoroutine(HandleDeath());
            }
            return;
        }

        if (Time.time >= nextThink)
        {
            nextThink = Time.time + ThinkInterval;
            Think();
        }

        if (target != null)
        {
            Fight();
        }
        else
        {
            Roam();
        }
        AvoidGettingStuck();
        UpdateAimReference();
    }

    private void FixedUpdate()
    {
        if (!active || movement.isDead || movement.gameOver)
        {
            anim.SetFloat("BlendV", 0f);
            anim.SetFloat("BlendH", 0f);
            return;
        }
        Vector3 flatLook = new Vector3(lookDir.x, 0f, lookDir.z);
        if (flatLook.sqrMagnitude > 0.001f)
        {
            Quaternion wanted = Quaternion.LookRotation(flatLook);
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, wanted, turnSpeed * Time.fixedDeltaTime));
        }
        rb.MovePosition(rb.position + desiredMove * moveSpeed * Time.fixedDeltaTime);

        // La animación usa la dirección de avance relativa al cuerpo, igual que el jugador.
        Vector3 local = Quaternion.Inverse(rb.rotation) * desiredMove;
        anim.SetFloat("BlendV", local.z, 0.1f, Time.fixedDeltaTime);
        anim.SetFloat("BlendH", local.x, 0.1f, Time.fixedDeltaTime);
    }

    // ---------- Decisión ----------

    void Think()
    {
        GameObject best = null;
        float bestDist = float.MaxValue;
        GameObject nearestAny = null;
        float nearestAnyDist = float.MaxValue;

        foreach (GameObject candidate in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (!IsValidEnemy(candidate))
            {
                continue;
            }
            float dist = Vector3.Distance(transform.position, candidate.transform.position);
            if (dist < nearestAnyDist)
            {
                nearestAnyDist = dist;
                nearestAny = candidate;
            }
            if (dist > sightRange || !CanSee(candidate))
            {
                continue;
            }
            // Se prefiere seguir con el mismo objetivo para no cambiar a cada momento.
            if (candidate == target)
            {
                dist *= 0.7f;
            }
            if (dist < bestDist)
            {
                bestDist = dist;
                best = candidate;
            }
        }

        if (best != target)
        {
            targetSince = Time.time;
        }
        target = best;

        if (target != null)
        {
            lastKnownEnemyPos = target.transform.position;
            hasLastKnown = true;
        }
        else if (nearestAny != null && !hasLastKnown)
        {
            // Nadie a la vista: va hacia el enemigo más cercano para buscar pelea.
            lastKnownEnemyPos = nearestAny.transform.position;
            hasLastKnown = true;
        }
    }

    bool IsValidEnemy(GameObject candidate)
    {
        if (candidate == gameObject || !candidate.activeInHierarchy)
        {
            return false;
        }
        PlayerMovement other = candidate.GetComponent<PlayerMovement>();
        if (other == null || other.isDead || candidate.layer == LayerMask.NameToLayer("Ignore Raycast"))
        {
            return false;
        }
        // Solo se pelea con quien ya está en el marcador (eligió color).
        if (manager.SlotOf(candidate) < 0)
        {
            return false;
        }
        return !manager.SameTeam(gameObject, candidate);
    }

    bool CanSee(GameObject candidate)
    {
        Vector3 eye = transform.position + Vector3.up * EyeHeight;
        Vector3 chest = candidate.transform.position + Vector3.up * ChestHeight;
        RaycastHit hit;
        if (!FirstHit(eye, chest - eye, Vector3.Distance(eye, chest) + 0.5f, out hit))
        {
            return true;
        }
        return hit.transform.IsChildOf(candidate.transform);
    }

    // ---------- Pelea ----------

    void Fight()
    {
        Vector3 toTarget = target.transform.position - transform.position;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;
        lookDir = toTarget;

        if (dist > preferredDistance + 4f)
        {
            desiredMove = SteerTowards(target.transform.position);
        }
        else
        {
            if (Time.time >= nextStrafeSwitch)
            {
                nextStrafeSwitch = Time.time + Random.Range(0.8f, 2.2f);
                strafeSign = Random.value < 0.5f ? -1f : 1f;
            }
            Vector3 side = Vector3.Cross(Vector3.up, toTarget.normalized) * strafeSign;
            Vector3 move = side;
            if (dist < preferredDistance - 4f)
            {
                move -= toTarget.normalized;
            }
            move = move.normalized;
            if (!CanMove(move))
            {
                strafeSign = -strafeSign;
                move = -side;
                if (!CanMove(move))
                {
                    move = Vector3.zero;
                }
            }
            desiredMove = move * 0.8f;
        }

        float facing = Vector3.Angle(transform.forward, toTarget);
        if (Time.time - targetSince >= reactionTime && Time.time >= nextFire && facing < 20f)
        {
            nextFire = Time.time + fireInterval * Random.Range(0.8f, 1.3f);
            Shoot();
        }
    }

    void Shoot()
    {
        Vector3 origin = transform.position + Vector3.up * EyeHeight;
        Vector3 dir = (target.transform.position + Vector3.up * ChestHeight - origin).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
        dir = Quaternion.AngleAxis(Random.Range(-spreadDegrees, spreadDegrees), Vector3.up)
            * Quaternion.AngleAxis(Random.Range(-spreadDegrees, spreadDegrees), right) * dir;

        display.PlayGunShot(botName, 0);
        view.RPC("GunMuzzleFlash", RpcTarget.All);

        RaycastHit hit;
        if (FirstHit(origin, dir, 500f, out hit))
        {
            DisplayColor victim = hit.transform.GetComponentInParent<DisplayColor>();
            // Un compañero de equipo que se cruza en la línea de fuego no recibe daño del bot.
            if (victim != null && victim.gameObject != gameObject && !manager.SameTeam(gameObject, victim.gameObject))
            {
                victim.DeliverDamage(botName, PlayerIdentity.NameOf(victim.gameObject), weapons.damageAmts[0]);
            }
        }
    }

    // ---------- Recorrido ----------

    void Roam()
    {
        Vector3 destination;
        if (hasLastKnown)
        {
            destination = lastKnownEnemyPos;
            if (FlatDistance(transform.position, destination) < 2f)
            {
                hasLastKnown = false;
            }
        }
        else
        {
            if (FlatDistance(transform.position, wanderPoint) < 2f)
            {
                wanderPoint = manager.RandomSpawnPosition();
            }
            destination = wanderPoint;
        }
        desiredMove = SteerTowards(destination);
        if (desiredMove.sqrMagnitude > 0.01f)
        {
            lookDir = desiredMove;
        }
    }

    // Sigue la malla de navegación si ya está lista; si no, camina en línea recta.
    Vector3 SteerTowards(Vector3 destination)
    {
        if (manager.NavMeshReady && (Time.time >= nextRepath || (destination - pathDestination).sqrMagnitude > 4f))
        {
            nextRepath = Time.time + RepathInterval;
            pathDestination = destination;
            corners = new Vector3[0];
            corner = 1;
            NavMeshHit from, to;
            if (NavMesh.SamplePosition(transform.position, out from, 2f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(destination, out to, 4f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)
                && path.status != NavMeshPathStatus.PathInvalid)
            {
                corners = path.corners;
            }
        }

        Vector3 next = destination;
        if (corners.Length > 1)
        {
            while (corner < corners.Length - 1 && FlatDistance(transform.position, corners[corner]) < 0.7f)
            {
                corner++;
            }
            next = corners[Mathf.Min(corner, corners.Length - 1)];
        }
        Vector3 dir = next - transform.position;
        dir.y = 0f;
        return dir.sqrMagnitude > 0.04f ? dir.normalized : Vector3.zero;
    }

    // Si lleva un rato sin avanzar (atorado en una esquina) camina unos instantes hacia un lado.
    void AvoidGettingStuck()
    {
        if (Time.time < unstuckUntil)
        {
            desiredMove = unstuckDir;
            return;
        }
        if (Time.time >= nextStuckCheck)
        {
            bool tryingToMove = desiredMove.sqrMagnitude > 0.25f;
            if (tryingToMove && FlatDistance(transform.position, stuckCheckPos) < 0.4f)
            {
                unstuckDir = Quaternion.Euler(0f, Random.value < 0.5f ? 90f : -90f, 0f) * desiredMove.normalized;
                unstuckUntil = Time.time + 0.8f;
                wanderPoint = manager.RandomSpawnPosition();
                nextRepath = 0f;
            }
            stuckCheckPos = transform.position;
            nextStuckCheck = Time.time + 1.2f;
        }
    }

    bool CanMove(Vector3 dir)
    {
        if (dir.sqrMagnitude < 0.001f)
        {
            return false;
        }
        Vector3 origin = transform.position + Vector3.up * 0.5f;
        RaycastHit hit;
        if (FirstHit(origin, dir, 1.2f, out hit))
        {
            return false;
        }
        if (manager.NavMeshReady)
        {
            // No se sale de la malla (bordes, precipicios).
            NavMeshHit here;
            if (NavMesh.SamplePosition(transform.position, out here, 1.5f, NavMesh.AllAreas))
            {
                NavMeshHit edge;
                return !NavMesh.Raycast(here.position, here.position + dir * 1.2f, out edge, NavMesh.AllAreas);
            }
        }
        return true;
    }

    // Los brazos del modelo apuntan a la referencia de mira; el jugador la mueve con el mouse.
    void UpdateAimReference()
    {
        if (aimRef == null)
        {
            return;
        }
        if (target != null)
        {
            aimRef.position = target.transform.position + Vector3.up * ChestHeight;
        }
        else
        {
            aimRef.position = transform.position + Vector3.up * EyeHeight + transform.forward * 6f;
        }
    }

    // Primer impacto que no sea el propio bot (sus colliders hijos) ni un trigger.
    bool FirstHit(Vector3 origin, Vector3 dir, float distance, out RaycastHit result)
    {
        int count = Physics.RaycastNonAlloc(origin, dir.normalized, hitBuffer, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        bool found = false;
        result = default(RaycastHit);
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hitBuffer[i];
            if (h.transform.IsChildOf(transform))
            {
                continue;
            }
            if (!found || h.distance < result.distance)
            {
                result = h;
                found = true;
            }
        }
        return found;
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // ---------- Muerte ----------

    IEnumerator HandleDeath()
    {
        yield return new WaitForSeconds(3);

        if (manager.NoRespawn)
        {
            // Sin reaparición el bot sale de la partida, igual que un jugador eliminado.
            display.RemoveData();
            PhotonNetwork.Destroy(gameObject);
            yield break;
        }
        if (movement.gameOver || manager.MatchOver)
        {
            yield break;
        }

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = startPos;
        rb.rotation = startRot;
        transform.SetPositionAndRotation(startPos, startRot);
        lookDir = startRot * Vector3.forward;
        hasLastKnown = false;
        target = null;
        display.Respawn(botName);
        handlingDeath = false;
    }
}
