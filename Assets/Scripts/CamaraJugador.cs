using UnityEngine;

public class CamaraJugador : MonoBehaviour
{
    public Transform jugador;
    public Vector3 distancia = new Vector3(0, 3, -5);
    public float suavidad = 5f;

    private Animator animador;

    void Start()
    {
        animador = jugador.GetComponent<Animator>();
    }

    // La camara sigue al jugador mientras se mueve
    void LateUpdate()
    {
        Vector3 objetivo = jugador.position + Vector3.up;
        if (!animador.enabled)
            objetivo = animador.GetBoneTransform(HumanBodyBones.Hips).position;

        Vector3 posicion = objetivo - Vector3.up + distancia;
        transform.position = Vector3.Lerp(transform.position, posicion, suavidad * Time.deltaTime);
        transform.LookAt(objetivo);
    }
}
