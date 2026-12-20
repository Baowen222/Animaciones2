using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Animations.Rigging;

public class TabletJugador : MonoBehaviour
{
    public Transform tablet;
    public Transform puntoRecogida;
    public Transform posicionBaja;
    public Transform posicionLectura;

    public Rig brazos;
    public TwoBoneIKConstraint manoIzquierda;
    public MultiAimConstraint mirada;

    private Animator animador;
    private CharacterController control;
    private MovimientoJugador movimiento;
    private int capaTablet;

    private bool recogiendo;
    private bool llevaTablet;
    private bool consultando;
    private bool estabaQuieto;

    void Start()
    {
        animador = GetComponent<Animator>();
        control = GetComponent<CharacterController>();
        movimiento = GetComponent<MovimientoJugador>();
        capaTablet = animador.GetLayerIndex("Tablet");
    }

    void Update()
    {
        Keyboard teclado = Keyboard.current;

        if (recogiendo)
            AcercarseALaMesa();
        else if (llevaTablet)
            UsarTablet(teclado);
        else if (teclado != null && teclado.eKey.wasPressedThisFrame)
        {
            float distancia = Vector3.Distance(transform.position, puntoRecogida.position);

            if (control.enabled && control.isGrounded && movimiento.enabled && distancia < 0.85f)
                EmpezarRecogida();
        }

        if (llevaTablet)
            ColocarTablet();

        ActualizarPostura();
    }

    void EmpezarRecogida()
    {
        recogiendo = true;
        movimiento.enabled = false;
        animador.SetFloat("Velocidad", 0f);
        animador.SetTrigger("RecogerTablet");
    }

    void AcercarseALaMesa()
    {
        Vector3 paso = puntoRecogida.position - transform.position;
        paso.y = 0f;
        control.Move(Vector3.ClampMagnitude(paso, 2.5f * Time.deltaTime));
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, puntoRecogida.rotation, 540f * Time.deltaTime);
    }

    // Picking Up llama a estos dos metodos al tocar la tablet y al terminar
    public void AgarrarTablet()
    {
        llevaTablet = true;
        tablet.SetParent(posicionBaja);
    }

    public void TerminarRecogida()
    {
        recogiendo = false;
        movimiento.enabled = true;
    }

    void UsarTablet(Keyboard teclado)
    {
        // Al colgarnos de la cornisa dejamos las manos libres.
        tablet.gameObject.SetActive(control.enabled);
        if (!control.enabled || !control.isGrounded)
        {
            estabaQuieto = false;
            return;
        }

        bool quieto = animador.GetFloat("Velocidad") < 0.1f;

        // Al parar se mira y se puede cambiar la vista con la E
        if (teclado != null && teclado.eKey.wasPressedThisFrame)
            CambiarConsulta(!consultando);
        else if (quieto && !estabaQuieto)
            CambiarConsulta(true);

        estabaQuieto = quieto;
    }

    void CambiarConsulta(bool mirar)
    {
        consultando = mirar;
        animador.SetBool("ConsultarTablet", consultando);

        if (consultando)
            tablet.SetParent(posicionLectura);
        else
            tablet.SetParent(posicionBaja);
    }

  void ColocarTablet()
{
    tablet.localPosition = Vector3.zero;
    tablet.localRotation = Quaternion.identity;
}

    void ActualizarPostura()
    {
        // Un peso de 0 desactiva el gesto y un peso de 1 lo aplica del todo.
        float pesoBrazos = 0f;
        float pesoMano = 0f;
        float pesoMirada = 0f;

        if (control.enabled && (recogiendo || llevaTablet))
            pesoBrazos = 1f;
        if (llevaTablet)
            pesoMano = 1f;
        if (recogiendo || consultando)
            pesoMirada = 1f;

        animador.SetLayerWeight(capaTablet, pesoBrazos);
        float paso = 4f * Time.deltaTime;
        brazos.weight = Mathf.MoveTowards(brazos.weight, pesoBrazos, paso);
        manoIzquierda.weight = Mathf.MoveTowards(manoIzquierda.weight, pesoMano, paso);
        mirada.weight = Mathf.MoveTowards(mirada.weight, pesoMirada, paso);
    }
}
