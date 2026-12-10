using UnityEngine;

// La rotación es solo visual: cada cliente la calcula localmente, sin tráfico de red.
public class WeaponRotate : MonoBehaviour
{
    public float speed = 20;

    void Update()
    {
        transform.Rotate(0, speed * Time.deltaTime, 0);
    }
}
