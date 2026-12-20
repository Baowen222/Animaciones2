using UnityEngine;
using UnityEngine.InputSystem;

public class MovimientoJugador : MonoBehaviour
{
    public float velocidadAndar = 2f;
    public float velocidadCorrer = 5f;
    public float gravedad = -9.81f;
    public float fuerzaSalto = 5.5f;

    // Extremos de la cornisa y lugar donde termina la subida
    public Transform limiteIzquierdo;
    public Transform limiteDerecho;
    public Transform puntoSubida;

    public float distanciaAgarre = 0.6f;
    public float velocidadLateral = 1f;
    public float duracionSubida = 1.5f;

    private CharacterController controller;
    private Animator animator;

    private float velocidadVertical;
    private bool colgado;
    private bool subiendo;
    private float tiempoSinAgarre;
    private float tiempoSubida;
    private Vector3 inicioSubida;
    private Vector3 destinoSubida;

    // Ragdoll
    public Rigidbody cadera;
    public AnimationClip levantarseBocaArriba;
    public AnimationClip levantarseBocaAbajo;

    private Animation levantarse;
    private float tiempoCaida;
    private float tiempoQuieto;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        // Prepara las dos animaciones para levantarse
        levantarse = gameObject.AddComponent<Animation>();
        levantarse.playAutomatically = false;
        levantarse.AddClip(levantarseBocaArriba, "BocaArriba");
        levantarse.AddClip(levantarseBocaAbajo, "BocaAbajo");
    }

    void Update()
    {
        Keyboard teclado = Keyboard.current;

        tiempoSinAgarre -= Time.deltaTime;

        if (levantarse.isPlaying)
            return;

        // Durante el ragdoll solo esperamos a que pueda levantarse
        if (!cadera.isKinematic)
            IntentarLevantarse();
        else if (!animator.enabled)
            TerminarRecuperacion();
        else if (teclado == null)
            return;
        else if (subiendo)
            SubirCornisa();
        else if (colgado)
            MoverCornisa(teclado);
        else
            MoverJugador(teclado);
    }

    void MoverJugador(Keyboard teclado)
    {
        float x = 0;
        float z = 0;

        if (teclado.wKey.isPressed) z = 1;
        if (teclado.sKey.isPressed) z = -1;
        if (teclado.aKey.isPressed) x = -1;
        if (teclado.dKey.isPressed) x = 1;

        // La velocidad es la misma al ir en diagonal
        Vector3 direccion = new Vector3(x, 0, z).normalized;

        if (direccion != Vector3.zero)
            transform.forward = direccion;

        float velocidad = velocidadAndar;
        if (teclado.leftShiftKey.isPressed)
            velocidad = velocidadCorrer;

        bool estabaEnSuelo = controller.isGrounded;
        CalcularSalto(teclado);

        Vector3 movimiento = direccion * velocidad;
        movimiento.y = velocidadVertical;
        controller.Move(movimiento * Time.deltaTime);

        // Al chocar con una pared las piernas no caminan
        Vector3 velocidadReal = controller.velocity;
        velocidadReal.y = 0f;
        animator.SetFloat("Velocidad", velocidadReal.magnitude);
        animator.SetBool("EnSuelo", controller.isGrounded);
        animator.SetFloat("VelocidadVertical", velocidadVertical);

        ComprobarAgarre();

        // Al salir por un borde dejamos de empujar al jugador hacia el suelo
        if (estabaEnSuelo && !controller.isGrounded && velocidadVertical < 0)
            velocidadVertical = 0f;

        // Solo contamos el tiempo que pasa bajando en el aire
        if (!colgado && !controller.isGrounded && velocidadVertical < 0)
            tiempoCaida += Time.deltaTime;
        else
            tiempoCaida = 0f;

        if (tiempoCaida > 1f)
        {
            tiempoCaida = 0f;
            CambiarFisicas(true);
            animator.enabled = false;
            controller.enabled = false;
        }
    }

    void CalcularSalto(Keyboard teclado)
    {
        if (controller.isGrounded)
        {
            // Empuja hacia abajo para tocar suelo
            velocidadVertical = -2f;
            if (teclado.spaceKey.wasPressedThisFrame)
                velocidadVertical = fuerzaSalto;
        }
        else
        {
            velocidadVertical += gravedad * Time.deltaTime;
        }

        // Si no mantenemos el salto el salto sera mas flojo
        if (teclado.spaceKey.wasReleasedThisFrame && velocidadVertical > 0)
            velocidadVertical *= 0.4f;
    }

    float LimitarX(float x)
    {
        return Mathf.Clamp(x, limiteIzquierdo.position.x, limiteDerecho.position.x);
    }

    void ComprobarAgarre()
    {
        if (controller.isGrounded || tiempoSinAgarre > 0)
            return;

        if (limiteIzquierdo == null || limiteDerecho == null)
            return;

        // Busca el punto de la cornisa mas cercano
        Vector3 punto = limiteIzquierdo.position;
        punto.x = LimitarX(transform.position.x);

        float distancia = Vector3.Distance(transform.position, punto);
        float angulo = Vector3.Angle(transform.forward, limiteIzquierdo.forward);

        // Hay que estar cerca y mirando a la cornisa
        if (distancia >= distanciaAgarre || angulo >= 60f)
            return;

        colgado = true;
        controller.enabled = false;
        transform.position = punto;
        transform.rotation = limiteIzquierdo.rotation;
        velocidadVertical = 0f;

        animator.SetFloat("MovimientoLateral", 0f);
        animator.SetFloat("Velocidad", 0f);
        animator.SetFloat("VelocidadVertical", 0f);
        animator.SetBool("Colgado", true);
    }

    void MoverCornisa(Keyboard teclado)
    {
        float lateral = 0f;
        if (teclado.aKey.isPressed) lateral = -1f;
        if (teclado.dKey.isPressed) lateral = 1f;

        Vector3 posicion = transform.position;
        posicion.x += lateral * velocidadLateral * Time.deltaTime;
        posicion.x = LimitarX(posicion.x);

        // La animacion se para al llegar a uno de los puntos de la cornisa
        if (posicion.x == transform.position.x)
            lateral = 0f;

        transform.position = posicion;
        animator.SetFloat("MovimientoLateral", lateral);

        if (teclado.sKey.wasPressedThisFrame)
            SoltarCornisa();
        else if (teclado.spaceKey.wasPressedThisFrame && puntoSubida != null)
            EmpezarSubida();
    }

    void EmpezarSubida()
    {
        subiendo = true;
        tiempoSubida = 0f;
        inicioSubida = transform.position;
        destinoSubida = puntoSubida.position;
        destinoSubida.x = inicioSubida.x;

        animator.SetFloat("MovimientoLateral", 0f);
        animator.SetTrigger("Subir");
    }

    void SubirCornisa()
    {
        tiempoSubida += Time.deltaTime;
        float progreso = Mathf.Clamp01(tiempoSubida / duracionSubida);

        Vector3 puntoAlto = inicioSubida;
        puntoAlto.y = destinoSubida.y;

       
        if (progreso < 0.65f)
        {
            float subida = progreso / 0.65f;
            transform.position = Vector3.Lerp(inicioSubida, puntoAlto, subida);
        }
        else
        {
            float avance = (progreso - 0.65f) / 0.35f;
            transform.position = Vector3.Lerp(puntoAlto, destinoSubida, avance);
        }

        if (progreso >= 1f)
        {
            SoltarCornisa();
            controller.Move(Vector3.down * 0.1f);
            animator.SetBool("EnSuelo", controller.isGrounded);
        }
    }

    void SoltarCornisa()
    {
        colgado = false;
        subiendo = false;
        controller.enabled = true;
        velocidadVertical = -2f;
        animator.SetBool("Colgado", false);

        // Que espere un poco para que no se agarre otra vez al caer
        tiempoSinAgarre = 0.6f;
    }

    void CambiarFisicas(bool activar)
    {
        foreach (Rigidbody hueso in GetComponentsInChildren<Rigidbody>())
        {
            hueso.isKinematic = !activar;
            hueso.GetComponent<Collider>().enabled = activar;
            if (activar)
                hueso.linearVelocity = controller.velocity;
        }
    }

    void IntentarLevantarse()
    {
        // Espera a que la cadera este apoyada y el cuerpo deje de rodar
        bool haySuelo = Physics.Raycast(cadera.position, Vector3.down, out RaycastHit suelo, 0.8f);
        if (!haySuelo || suelo.normal.y < 0.65f || cadera.linearVelocity.magnitude > 0.2f)
        {
            tiempoQuieto = 0f;
            return;
        }

        tiempoQuieto += Time.deltaTime;
        if (tiempoQuieto < 0.5f)
            return;

        // Si hay algo encima, espera para levantarse
        if (Physics.Raycast(suelo.point, Vector3.up, 1.8f))
            return;

        tiempoQuieto = 0f;
        CambiarFisicas(false);

        // Mira si ha caido boca arriba o boca abajo
        bool bocaArriba = cadera.transform.forward.y > 0;
        Vector3 direccion = cadera.transform.up;
        direccion.y = 0;

        transform.position = suelo.point;
        if (bocaArriba)
        {
            direccion = -direccion;
            levantarse.Play("BocaArriba");
        }
        else
            levantarse.Play("BocaAbajo");

        if (direccion != Vector3.zero)
            transform.forward = direccion;

        // Aplica la primera postura para que el cuerpo no se hunda
        levantarse.Sample();
    }

    void TerminarRecuperacion()
    {
        animator.enabled = true;
        controller.enabled = true;
        velocidadVertical = -2f;
        controller.Move(Vector3.down * 0.1f);
        animator.SetBool("EnSuelo", controller.isGrounded);
    }
}
