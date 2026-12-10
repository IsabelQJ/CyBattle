using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Coloca la referencia de apuntado (AimRef) frente al centro de la pantalla, donde
// está la mira fija. Los brazos del jugador apuntan a esta referencia.
public class LookAt : MonoBehaviour
{
    [Tooltip("Distancia desde la cámara a la que se coloca la referencia de apuntado.")]
    public float aimDistance = 6f;
    public GameObject crosshair;

    private void Start()
    {
        // La mira queda fija en el centro (el ancla del RectTransform ya es el centro).
        RectTransform rect = crosshair.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchoredPosition = Vector2.zero;
        }
    }

    void LateUpdate()
    {
        if (Camera.main == null)
        {
            return;
        }
        transform.position = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, aimDistance));
    }
}
