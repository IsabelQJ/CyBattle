using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 3.5f;
    public float rotateSpeed = 100.0f;
    [Tooltip("Velocidad vertical del salto (m/s). 10 equivale al salto anterior a 60 FPS.")]
    public float jumpVelocity = 10f;
    [Tooltip("Distancia bajo los pies a la que se considera que el jugador está en el suelo.")]
    public float groundCheckDistance = 0.2f;
    private Rigidbody rb;
    private Animator anim;
    private bool canJump = true;
    public bool isDead = false;
    private Vector3 startPos;
    private bool respawned = false;
    private GameObject respawnPanel;
    public bool gameOver = false;
    public bool noRespawn;
    private bool startChecking = false;
    private GameObject Canvas;
    private Timer matchTimer;
    // Giro del mouse acumulado en Update y aplicado en el siguiente paso de física.
    private float pendingYaw = 0f;

	private void Awake()
	{
		respawnPanel = GameObject.Find("RespawnPanel");
        Canvas = GameObject.Find("Canvas");
        GameObject namesObject = GameObject.Find("namesBG");
        if (namesObject != null)
        {
            matchTimer = namesObject.GetComponent<Timer>();
        }
	}
	// Start is called before the first frame update
	void Start()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        startPos = transform.position;
	}

    void FixedUpdate()
    {
		if (isDead == false)
        {
            respawnPanel.SetActive(false);
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");
            // Se limita la magnitud a 1 para no avanzar más rápido en diagonal,
            // sin perder la aceleración suave de GetAxis.
            Vector3 input = Vector3.ClampMagnitude(new Vector3(horizontal, 0, vertical), 1f);

            if (input != Vector3.zero)
            {
                rb.MoveRotation(rb.rotation * Quaternion.Euler(0, pendingYaw, 0));
            }
            pendingYaw = 0f;
            rb.MovePosition(rb.position + rb.rotation * input * moveSpeed * Time.fixedDeltaTime);

            anim.SetFloat("BlendV", vertical);
            anim.SetFloat("BlendH", horizontal);
        }
	}

	private void Update()
	{
        if (isDead == false)
        {
            // El movimiento del mouse es por frame: leerlo en FixedUpdate perdía o
            // repetía movimiento según los FPS. Se acumula aquí y se aplica en física.
            // Se escala por el paso fijo para conservar la sensibilidad anterior.
            pendingYaw += Input.GetAxis("Mouse X") * rotateSpeed * Time.fixedDeltaTime;

            if (Input.GetButtonDown("Jump") && canJump == true && IsGrounded())
            {
                canJump = false;
                // VelocityChange es un impulso instantáneo: no debe multiplicarse por
                // Time.deltaTime, o la altura del salto dependería de los FPS.
                rb.AddForce(Vector3.up * jumpVelocity, ForceMode.VelocityChange);
                StartCoroutine(JumpAgain());
            }
        }
        else
        {
            pendingYaw = 0f;
        }
        if (isDead == true && respawned == false && gameOver == false && noRespawn == false)
        {
            respawned = true;
            respawnPanel.SetActive(true);
            respawnPanel.GetComponent<RespawnTimer>().enabled = true;
            StartCoroutine(RespawnWait());
        }
		if (isDead == true && respawned == false && gameOver == false && noRespawn == true)
		{
			respawned = true;
            GetComponent<DisplayColor>().NoRespawnExit();
		}
        // Al salir de la sala CurrentRoom es nulo mientras carga la escena siguiente.
        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.PlayerCount > 1 && startChecking == false)
        {
            startChecking = true;
            InvokeRepeating("CheckForWinner", 3, 3);
        }

	}

    // El pivote del jugador está en los pies. El rayo parte de dentro de su propio
    // collider, que Unity ignora en ese caso, y no cuenta los triggers de las armas.
    bool IsGrounded()
    {
        return Physics.Raycast(rb.position + Vector3.up * 0.1f, Vector3.down, 0.1f + groundCheckDistance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    void CheckForWinner()
    {
        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.PlayerCount == 1 && noRespawn == true)
        {
            Canvas.GetComponent<KillCount>().NoRespawnWinner(GetComponent<PhotonView>().Owner.NickName);
        }
    }

    IEnumerator JumpAgain()
    {
        yield return new WaitForSeconds(1);
        canJump = true;
    }

    IEnumerator RespawnWait()
    {
        yield return new WaitForSeconds(3);
        // Si el partido terminó durante la espera, el jugador no reaparece: antes
        // podía moverse hasta un segundo después del final.
        if (gameOver || (matchTimer != null && matchTimer.timeStop))
        {
            yield break;
        }
        // Se limpia la velocidad que llevaba al morir (caída, salto).
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = startPos;
		transform.position = startPos;
        isDead = false;
        respawned = false;
		GetComponent<DisplayColor>().Respawn(GetComponent<PhotonView>().Owner.NickName);
    }

}
