using UnityEngine;
using System.Collections;
 
// Un foco de fuego. Está apagado hasta que empieza la emergencia.
// Encendido, quema al jugador que entra en su zona.
public class Fuego : MonoBehaviour
{
    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;
 
    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;
    [SerializeField, Min(0f)] float retrasoPropagacion;
    [SerializeField, Min(0.5f)] float radioHumoDanino = 3.25f;
    [SerializeField, Min(10f)] float segundosHastaInhabilitable = 180f;
 
    bool encendido;
    SphereCollider zonaHumo;
    bool encendidoPendiente;
    SaludJugador jugadorDentro;
    float momentoInhabilitable = -1f;
    TextMesh contadorHabitacion;

    public float SegundosRestantes => !encendido ? segundosHastaInhabilitable : Mathf.Max(0f, momentoInhabilitable - Time.time);
    public bool HabitacionInhabilitable => encendido && SegundosRestantes <= 0f;
    public bool Encendido => encendido;   // el jugador, mientras esté dentro de la zona del fuego
 
    void Awake()
    {
        if (luz == null) luz = GetComponentInChildren<Light>(true);
        if (llamas == null || humo == null)
        {
            ParticleSystem[] efectos = GetComponentsInChildren<ParticleSystem>(true);
            if (llamas == null && efectos.Length > 0) llamas = efectos[0];
            if (humo == null && efectos.Length > 1) humo = efectos[1];
        }
        if (sonido == null) sonido = GetComponentInChildren<AudioSource>(true);
        zonaHumo = GetComponent<SphereCollider>();
        if (zonaHumo == null) zonaHumo = gameObject.AddComponent<SphereCollider>();
        zonaHumo.isTrigger = true;
        zonaHumo.radius = radioHumoDanino;
        zonaHumo.center = new Vector3(0f, 0.8f, 0f);
        zonaHumo.enabled = false;
        if (luz != null) luz.enabled = false;
        CrearContadorHabitacion();
    }
 
    // La llama el evento "Al Iniciar Emergencia" del GestorEmergencia.
    public void Encender()
    {
        if (encendido || encendidoPendiente) return;
        if (retrasoPropagacion > 0f)
        {
            encendidoPendiente = true;
            StartCoroutine(EncenderDespues(retrasoPropagacion));
            return;
        }
        ActivarEfectos();
    }

    public void ConfigurarRetrasoPropagacion(float segundos)
    {
        retrasoPropagacion = Mathf.Max(0f, segundos);
    }

    public void ConfigurarTiempoInhabilitable(float segundos)
    {
        segundosHastaInhabilitable = Mathf.Max(10f, segundos);
    }

    IEnumerator EncenderDespues(float segundos)
    {
        yield return new WaitForSeconds(segundos);
        encendidoPendiente = false;
        ActivarEfectos();
    }

    void ActivarEfectos()
    {
        encendido = true;
        momentoInhabilitable = Time.time + segundosHastaInhabilitable;
        if (zonaHumo != null) zonaHumo.enabled = true;
        if (llamas != null) llamas.Play();
        if (humo != null) humo.Play();
        if (luz != null) luz.enabled = true;
        if (sonido != null) sonido.Play();
    }
 
    void Update()
    {
        if (!encendido)
        {
            return;
        }
 
        if (contadorHabitacion != null)
        {
            int segundos = Mathf.CeilToInt(SegundosRestantes);
            contadorHabitacion.text = HabitacionInhabilitable ? "AULA INHABILITABLE" : "AULA INHABILITABLE EN " + (segundos / 60).ToString("00") + ":" + (segundos % 60).ToString("00");
            contadorHabitacion.color = HabitacionInhabilitable ? new Color(1f, 0.15f, 0.05f) : Color.white;
            if (Camera.main != null) contadorHabitacion.transform.rotation = Quaternion.LookRotation(contadorHabitacion.transform.position - Camera.main.transform.position);
        }

        // PerlinNoise da números entre 0 y 1 que cambian suave: la luz titila como una llama.
        float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
        if (luz != null) luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido);
 
        // Mientras el jugador siga dentro, lo mantiene en llamas.
        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }
    }
 
    void CrearContadorHabitacion()
    {
        Transform yaCreado = transform.Find("Contador_Inhabitabilidad");
        if (yaCreado != null) contadorHabitacion = yaCreado.GetComponent<TextMesh>();
        if (contadorHabitacion == null)
        {
            GameObject texto = new GameObject("Contador_Inhabitabilidad");
            texto.transform.SetParent(transform, false);
            texto.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            contadorHabitacion = texto.AddComponent<TextMesh>();
        }
        contadorHabitacion.text = "AULA INHABILITABLE EN 01:00";
        contadorHabitacion.fontSize = 40;
        contadorHabitacion.characterSize = 0.085f;
        contadorHabitacion.anchor = TextAnchor.MiddleCenter;
        contadorHabitacion.alignment = TextAlignment.Center;
        contadorHabitacion.color = Color.white;
    }

    // Unity llama a estas dos funciones cuando algo entra o sale del Box Collider con Is Trigger.
    void OnTriggerEnter(Collider otro)
    {
        SaludJugador salud = otro.GetComponentInParent<SaludJugador>();
        if (salud != null)
        {
            jugadorDentro = salud;
            salud.ExponerseAlHumo(HabitacionInhabilitable);
        }
    }
 
    void OnTriggerStay(Collider otro)
    {
        if (!encendido) return;
        SaludJugador salud = otro.GetComponentInParent<SaludJugador>();
        if (salud != null) salud.ExponerseAlHumo(HabitacionInhabilitable);
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponentInParent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
