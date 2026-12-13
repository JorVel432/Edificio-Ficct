using UnityEngine;
using UnityEngine.AI;

/// <summary>Rutina previa, evacuación por puertas disponibles y acompañamiento de una persona desorientada.</summary>
public sealed class PersonaEvacuando : MonoBehaviour
{
    public enum CategoriaPuntajeNPC { Normal, Rescatable, Decano }

    [Header("Referencias")]
    [SerializeField] NavMeshAgent agente;
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform salidaPrincipal;
    [SerializeField] Transform salidaEmergencia;
    [SerializeField] PuertaFICCT puertaSalidaPrincipal;
    [SerializeField] PuertaFICCT puertaSalidaEmergencia;
    [SerializeField] Transform cuerpo;

    [Header("Actividad previa")]
    [SerializeField] Vector3[] puntosRutina = new Vector3[0];
    [SerializeField, Min(0.5f)] float velocidadRutina = 1.4f;
    [SerializeField] bool desorientada;
    [SerializeField] CategoriaPuntajeNPC categoriaPuntaje = CategoriaPuntajeNPC.Normal;
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    const float DistanciaLlegada = 1.1f;
    Vector3 posicionCuerpo;
    Transform guia;
    Transform salidaEnUso;
    Vector3 destinoActual;
    int indiceRutina = -1;
    float siguienteRevision;
    bool alarmaActiva;
    bool esperandoAyuda;
    bool siguiendoGuia;
    bool salioDelEdificio;
    bool evacuo;
    bool rescateConfirmado;

    public NavMeshAgent Agente => agente;
    public bool EsperandoAyuda => esperandoAyuda;
    public bool EsperaAyuda => desorientada && !evacuo && (esperandoAyuda || !alarmaActiva);
    public bool Evacuo => evacuo;
    public bool RescateConfirmado => rescateConfirmado;
    public float Velocidad => velocidadRutina;
    public CategoriaPuntajeNPC CategoriaPuntaje => categoriaPuntaje;
    public int PuntosAlEvacuar
    {
        get
        {
            switch (categoriaPuntaje)
            {
                case CategoriaPuntajeNPC.Rescatable: return 50;
                case CategoriaPuntajeNPC.Decano: return 100;
                default: return 10;
            }
        }
    }

    public void ConfigurarCategoriaPuntaje(CategoriaPuntajeNPC categoria)
    {
        categoriaPuntaje = categoria;
    }

    public void ConfigurarCuerpo(Transform visual)
    {
        cuerpo = visual;
        if (cuerpo != null) posicionCuerpo = cuerpo.localPosition;
    }

    void Awake()
    {
        if (agente == null) agente = GetComponent<NavMeshAgent>();
        if (cuerpo != null) posicionCuerpo = cuerpo.localPosition;
    }

    void OnEnable() => GestorEmergencia.EmergenciaIniciada += Alarma;
    void OnDisable() => GestorEmergencia.EmergenciaIniciada -= Alarma;

    void Start()
    {
        if (agente == null) agente = GetComponent<NavMeshAgent>();
        if (agente == null) return;
        agente.speed = velocidadRutina;
        agente.autoRepath = true;
        agente.autoTraverseOffMeshLink = true;
        agente.isStopped = false;
        if (!agente.isOnNavMesh)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 1.5f, agente.areaMask)) agente.Warp(hit.position);
        }
        if (desorientada)
        {
            esperandoAyuda = true;
            agente.isStopped = true;
            agente.ResetPath();
        }
        else ElegirSiguientePunto();
    }

    public void Configurar(Transform encuentro, Transform salidaA, Transform salidaB, PuertaFICCT puertaA, PuertaFICCT puertaB, Vector3[] ruta, float velocidad, bool necesitaAyuda)
    {
        puntoEncuentro = encuentro;
        salidaPrincipal = salidaA;
        salidaEmergencia = salidaB;
        puertaSalidaPrincipal = puertaA;
        puertaSalidaEmergencia = puertaB;
        puntosRutina = ruta ?? new Vector3[0];
        velocidadRutina = Mathf.Clamp(velocidad, 0.8f, 2.4f);
        desorientada = necesitaAyuda;
        if (agente == null) agente = GetComponent<NavMeshAgent>();
        if (agente != null) agente.speed = velocidadRutina;
    }

    public void ConfigurarActividadDeAula(Vector3[] ruta, float velocidad, bool esperarOrden)
    {
        puntosRutina = ruta ?? new Vector3[0];
        velocidadRutina = Mathf.Clamp(velocidad, 0.8f, 2.4f);
        desorientada = esperarOrden;
        if (agente == null) agente = GetComponent<NavMeshAgent>();
        if (agente == null) return;
        agente.speed = velocidadRutina;
        if (esperarOrden)
        {
            esperandoAyuda = true;
            agente.isStopped = true;
            if (agente.isOnNavMesh) agente.ResetPath();
        }
        else if (agente.isOnNavMesh && !alarmaActiva)
        {
            esperandoAyuda = false;
            agente.isStopped = false;
            ElegirSiguientePunto();
        }
    }

    public void ConfigurarDestinosEvacuacion(Transform encuentro, Transform salidaA, Transform salidaB, PuertaFICCT puertaA, PuertaFICCT puertaB)
    {
        if (encuentro != null) puntoEncuentro = encuentro;
        if (salidaA != null) salidaPrincipal = salidaA;
        if (salidaB != null) salidaEmergencia = salidaB;
        if (puertaA != null) puertaSalidaPrincipal = puertaA;
        if (puertaB != null) puertaSalidaEmergencia = puertaB;
    }

    public void ColocarEnPuntoSeguro(Vector3 posicion)
    {
        if (agente == null) agente = GetComponent<NavMeshAgent>();
        if (NavMesh.SamplePosition(posicion, out NavMeshHit hit, 1.5f, agente != null ? agente.areaMask : NavMesh.AllAreas))
        {
            if (agente != null && agente.enabled && agente.isOnNavMesh) agente.Warp(hit.position);
            else transform.position = hit.position;
        }
    }

    void Alarma()
    {
        if (evacuo) return;
        alarmaActiva = true;
        siguiendoGuia = false;
        guia = null;
        if (desorientada)
        {
            esperandoAyuda = true;
            agente.isStopped = true;
            agente.ResetPath();
            return;
        }
        esperandoAyuda = false;
        salioDelEdificio = false;
        salidaEnUso = null;
        siguienteRevision = 0f;
        agente.isStopped = false;
        ElegirSalidaDisponible();
    }

    public bool ComenzarGuia(Transform jugador)
    {
        if (!esperandoAyuda || jugador == null || agente == null || !agente.isOnNavMesh) return false;
        esperandoAyuda = false;
        rescateConfirmado = true;
        siguiendoGuia = true;
        alarmaActiva = true;
        guia = jugador;
        agente.isStopped = false;
        agente.speed = Mathf.Max(1.15f, velocidadRutina);
        ActualizarDestinoGuia();
        return true;
    }

    void Update()
    {
        if (cuerpo != null && agente != null)
        {
            float rapidez = agente.speed > 0f ? agente.velocity.magnitude / agente.speed : 0f;
            float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;
            cuerpo.localPosition = posicionCuerpo + Vector3.up * rebote;
        }
        if (agente == null || !agente.enabled) return;
        if (!agente.isOnNavMesh)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 1.5f, agente.areaMask)) agente.Warp(hit.position);
            return;
        }
        if (esperandoAyuda || evacuo) return;

        if (siguiendoGuia)
        {
            if (guia == null) { siguiendoGuia = false; esperandoAyuda = true; agente.isStopped = true; return; }
            if (puntoEncuentro != null && Vector3.Distance(guia.position, puntoEncuentro.position) <= 3f)
            {
                siguiendoGuia = false;
                salioDelEdificio = true;
                agente.speed = Mathf.Max(1.2f, velocidadRutina);
                salidaEnUso = null;
                EstablecerDestino(PosicionPuntoEncuentro());
                return;
            }
            if (Time.time >= siguienteRevision) ActualizarDestinoGuia();
            return;
        }

        if (alarmaActiva)
        {
            if (salioDelEdificio)
            {
                if (puntoEncuentro != null && Llegando())
                {
                    evacuo = true;
                    agente.isStopped = true;
                    return;
                }
                if (Time.time >= siguienteRevision) RevisarDestino(puntoEncuentro != null ? puntoEncuentro.position : transform.position);
            }
            else if (Time.time >= siguienteRevision) ElegirSalidaDisponible();
            if (!salioDelEdificio && salidaEnUso != null && Llegando())
            {
                salioDelEdificio = true;
                salidaEnUso = null;
                siguienteRevision = 0f;
                RevisarDestino(PosicionPuntoEncuentro());
            }
            return;
        }

        if (puntosRutina != null && puntosRutina.Length > 0 && !agente.pathPending && (!agente.hasPath || agente.remainingDistance <= agente.stoppingDistance + 0.25f))
            ElegirSiguientePunto();
    }

    void ActualizarDestinoGuia()
    {
        siguienteRevision = Time.time + 0.4f;
        Vector3 objetivo = guia.position - guia.forward * 1.1f;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(objetivo, out hit, 2f, agente.areaMask)) EstablecerDestino(hit.position);
    }

    void ElegirSiguientePunto()
    {
        if (puntosRutina == null || puntosRutina.Length == 0 || agente == null || !agente.isOnNavMesh) return;
        int nuevo = indiceRutina;
        if (puntosRutina.Length > 1)
            while (nuevo == indiceRutina) nuevo = Random.Range(0, puntosRutina.Length);
        else nuevo = 0;
        indiceRutina = nuevo;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(puntosRutina[indiceRutina], out hit, 1.5f, agente.areaMask)) EstablecerDestino(hit.position);
    }

    void ElegirSalidaDisponible()
    {
        siguienteRevision = Time.time + 0.8f;
        NavMeshPath mejor = new NavMeshPath();
        Vector3 mejorDestino = Vector3.zero;
        Transform mejorSalida = null;
        float mejorDistancia = float.PositiveInfinity;
        Transform[] salidas = { salidaPrincipal, salidaEmergencia };
        PuertaFICCT[] puertas = { puertaSalidaPrincipal, puertaSalidaEmergencia };
        for (int i = 0; i < salidas.Length; i++)
        {
            Transform salida = salidas[i];
            if (puertas[i] != null && !puertas[i].abierta) continue;
            if (salida == null) continue;
            NavMeshPath path = new NavMeshPath();
            if (!NavMesh.CalculatePath(agente.nextPosition, salida.position, agente.areaMask, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            float distancia = Longitud(path);
            if (distancia < mejorDistancia)
            {
                mejorDistancia = distancia;
                mejor = path;
                mejorDestino = salida.position;
                mejorSalida = salida;
            }
        }
        if (mejorDistancia < float.PositiveInfinity)
        {
            salidaEnUso = mejorSalida;
            if (!agente.hasPath || agente.pathStatus != NavMeshPathStatus.PathComplete || Vector3.Distance(destinoActual, mejorDestino) > 0.4f)
                EstablecerDestino(mejorDestino);
            return;
        }
        RevisarDestino(puntoEncuentro != null ? puntoEncuentro.position : transform.position);
    }

    void RevisarDestino(Vector3 destino)
    {
        siguienteRevision = Time.time + 0.8f;
        NavMeshPath path = new NavMeshPath();
        if (NavMesh.CalculatePath(agente.nextPosition, destino, agente.areaMask, path) && path.status == NavMeshPathStatus.PathComplete)
        {
            if (!agente.hasPath || agente.pathStatus != NavMeshPathStatus.PathComplete || Vector3.Distance(destinoActual, destino) > 0.4f)
                EstablecerDestino(destino);
        }
        else if (agente.hasPath && agente.pathStatus != NavMeshPathStatus.PathComplete)
            ElegirSalidaDisponible();
    }

    void EstablecerDestino(Vector3 destino)
    {
        destinoActual = destino;
        agente.isStopped = false;
        agente.SetDestination(destino);
    }

    Vector3 PosicionPuntoEncuentro()
    {
        if (puntoEncuentro == null) return transform.position;
        if (NavMesh.SamplePosition(puntoEncuentro.position, out NavMeshHit hit, 3f, agente.areaMask)) return hit.position;
        return puntoEncuentro.position;
    }

    bool Llegando()
    {
        if (agente.pathPending || !agente.hasPath) return false;
        return agente.remainingDistance <= Mathf.Max(DistanciaLlegada, agente.stoppingDistance + 0.2f);
    }

    static float Longitud(NavMeshPath path)
    {
        float total = 0f;
        for (int i = 1; i < path.corners.Length; i++) total += Vector3.Distance(path.corners[i - 1], path.corners[i]);
        return total;
    }
}
