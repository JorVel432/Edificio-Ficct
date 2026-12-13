using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Botones y atajos de teclado para la alarma y la ayuda al NPC desorientado.</summary>
public sealed class ControlesEvacuacionFICCT : MonoBehaviour
{
    [SerializeField] GestorEmergencia gestor;
    [SerializeField] PoblacionFICCT poblacion;
    [SerializeField] Button botonAlarma;
    [SerializeField] Button botonAyuda;
    [SerializeField] TMP_Text textoEstado;
    [SerializeField] TMP_Text textoBotonAlarma;
    Button botonSeguir;
    GameObject panelPausa;
    bool pausaAbierta;

    float siguienteActualizacion;
    string mensajeTemporal;

    public void Configurar(GestorEmergencia emergencia, PoblacionFICCT npc, Button alarma, Button ayuda, TMP_Text estado, TMP_Text etiquetaAlarma)
    {
        if (botonAlarma != null) botonAlarma.onClick.RemoveListener(IniciarAlarma);
        if (botonAyuda != null) botonAyuda.onClick.RemoveListener(AyudarPersona);
        gestor = emergencia;
        poblacion = npc;
        botonAlarma = alarma;
        botonAyuda = ayuda;
        textoEstado = estado;
        textoBotonAlarma = etiquetaAlarma;
        VincularBotones();
    }

    void Awake() => VincularBotones();

    void OnEnable()
    {
        VincularBotones();
        RectTransform panel = GetComponent<RectTransform>();
        if (panel != null)
        {
            // Deja libre la esquina superior izquierda, donde estaba la barra de salud.
            panel.anchorMin = Vector2.one;
            panel.anchorMax = Vector2.one;
            panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-18f, -18f);
        }
        CrearBotonSeguir();
        CrearMenuPausa();
    }

    void VincularBotones()
    {
        // La escena puede crear este componente antes de asignar sus referencias.
        // Quitar antes de agregar hace que la vinculación sea segura en ambos órdenes.
        if (botonAlarma != null) botonAlarma.onClick.RemoveListener(IniciarAlarma);
        if (botonAyuda != null) botonAyuda.onClick.RemoveListener(AyudarPersona);
        if (botonAlarma != null) botonAlarma.onClick.AddListener(IniciarAlarma);
        if (botonAyuda != null) botonAyuda.onClick.AddListener(AyudarPersona);
    }

    void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado != null)
        {
            if (teclado.escapeKey.wasPressedThisFrame) AlternarPausa();
            if (pausaAbierta) return;
            if (teclado.fKey.wasPressedThisFrame) IniciarAlarma();
            if (teclado.hKey.wasPressedThisFrame) AyudarPersona();
            if (teclado.gKey.wasPressedThisFrame) OrdenarSeguir();
            if (teclado.eKey.wasPressedThisFrame) RecogerExtintorMirado();
        }
        if (Time.unscaledTime >= siguienteActualizacion)
        {
            siguienteActualizacion = Time.unscaledTime + 0.25f;
            ActualizarHUD();
        }
    }

    void CrearMenuPausa()
    {
        if (panelPausa != null) return;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        panelPausa = new GameObject("Menu_Escape_Salir", typeof(RectTransform), typeof(Image));
        panelPausa.transform.SetParent(canvas.transform, false);
        RectTransform fondoRect = panelPausa.GetComponent<RectTransform>();
        fondoRect.anchorMin = Vector2.zero;
        fondoRect.anchorMax = Vector2.one;
        fondoRect.offsetMin = Vector2.zero;
        fondoRect.offsetMax = Vector2.zero;
        Image fondo = panelPausa.GetComponent<Image>();
        fondo.color = new Color(0f, 0f, 0f, 0.72f);
        fondo.raycastTarget = true;

        GameObject caja = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        caja.transform.SetParent(panelPausa.transform, false);
        RectTransform cajaRect = caja.GetComponent<RectTransform>();
        cajaRect.anchorMin = cajaRect.anchorMax = new Vector2(0.5f, 0.5f);
        cajaRect.pivot = new Vector2(0.5f, 0.5f);
        cajaRect.sizeDelta = new Vector2(360f, 250f);
        caja.GetComponent<Image>().color = new Color(0.11f, 0.15f, 0.2f, 1f);

        CrearTextoMenu(caja.transform, "Titulo", "PAUSA", new Vector2(0f, 72f), new Vector2(300f, 48f), 28f);
        CrearBotonMenu(caja.transform, "Continuar", "CONTINUAR", new Vector2(0f, 14f), Continuar);
        CrearBotonMenu(caja.transform, "Salir", "SALIR DEL JUEGO", new Vector2(0f, -54f), SalirDelJuego);
        panelPausa.SetActive(false);
    }

    TMP_Text CrearTextoMenu(Transform padre, string nombre, string texto, Vector2 posicion, Vector2 tamano, float tamanoFuente)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        objeto.transform.SetParent(padre, false);
        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
        TMP_Text tmp = objeto.GetComponent<TMP_Text>();
        TMP_Text referencia = GetComponentInParent<Canvas>()?.GetComponentInChildren<TMP_Text>(true);
        if (referencia != null) tmp.font = referencia.font;
        else if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = texto;
        tmp.fontSize = tamanoFuente;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    void CrearBotonMenu(Transform padre, string nombre, string etiqueta, Vector2 posicion, UnityEngine.Events.UnityAction accion)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        objeto.transform.SetParent(padre, false);
        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = new Vector2(260f, 48f);
        Image image = objeto.GetComponent<Image>();
        image.color = nombre == "Salir" ? new Color(0.65f, 0.12f, 0.1f) : new Color(0.15f, 0.42f, 0.68f);
        Button button = objeto.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(accion);
        CrearTextoMenu(objeto.transform, "Etiqueta", etiqueta, Vector2.zero, new Vector2(250f, 44f), 18f);
    }

    void AlternarPausa()
    {
        if (panelPausa == null) CrearMenuPausa();
        if (panelPausa == null) return;
        pausaAbierta = !pausaAbierta;
        panelPausa.SetActive(pausaAbierta);
        Time.timeScale = pausaAbierta ? 0f : 1f;
        if (pausaAbierta)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            FinalizarEvacuacion final = FindAnyObjectByType<FinalizarEvacuacion>();
            if (final == null || !final.Completada)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    void Continuar() { if (pausaAbierta) AlternarPausa(); }

    void SalirDelJuego()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnDisable()
    {
        if (pausaAbierta) Time.timeScale = 1f;
    }

    public void IniciarAlarma()
    {
        if (gestor == null) return;
        gestor.IniciarEmergencia();
        mensajeTemporal = "Alarma activada. Las personas están evacuando.";
    }

    public void AyudarPersona()
    {
        if (poblacion != null && poblacion.AyudarPersona())
            mensajeTemporal = "La persona te sigue. Guíala por las escaleras hasta el punto de encuentro.";
        else
            mensajeTemporal = "Acércate a la persona desorientada y vuelve a pulsar H.";
        siguienteActualizacion = 0f;
    }

    void CrearBotonSeguir()
    {
        if (botonSeguir != null || GetComponentInParent<Canvas>() == null) return;
        Canvas canvas = GetComponentInParent<Canvas>();
        GameObject objeto = new GameObject("Boton_GuiarTresPersonas", typeof(RectTransform), typeof(Image), typeof(Button));
        objeto.transform.SetParent(canvas.transform, false);
        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.one;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-20f, -112f);
        rect.sizeDelta = new Vector2(260f, 48f);
        Image fondo = objeto.GetComponent<Image>();
        fondo.color = new Color(0.12f, 0.38f, 0.72f, 0.96f);
        botonSeguir = objeto.GetComponent<Button>();
        botonSeguir.targetGraphic = fondo;
        botonSeguir.onClick.AddListener(OrdenarSeguir);
        GameObject etiqueta = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        etiqueta.transform.SetParent(objeto.transform, false);
        RectTransform textoRect = etiqueta.GetComponent<RectTransform>();
        textoRect.anchorMin = Vector2.zero;
        textoRect.anchorMax = Vector2.one;
        textoRect.offsetMin = new Vector2(6f, 2f);
        textoRect.offsetMax = new Vector2(-6f, -2f);
        TMP_Text texto = etiqueta.GetComponent<TMP_Text>();
        texto.text = "GUIAR PERSONAS  [G]";
        texto.fontSize = 17f;
        texto.alignment = TMPro.TextAlignmentOptions.Center;
        texto.color = Color.white;
        texto.raycastTarget = false;
    }

    public void OrdenarSeguir()
    {
        int cantidad = poblacion != null ? poblacion.OrdenarSeguirJugador() : 0;
        mensajeTemporal = cantidad > 0 ? cantidad + " personas comenzaron a seguirte. Llévalas por las escaleras hasta el patio." : "No hay personas esperando la orden.";
        siguienteActualizacion = 0f;
    }

    void RecogerExtintorMirado()
    {
        Camera camara = Camera.main;
        if (camara == null) return;
        RaycastHit[] impactos = Physics.RaycastAll(camara.transform.position, camara.transform.forward,
            3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        System.Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));
        Transform extintor = null;
        foreach (RaycastHit impacto in impactos)
        {
            Transform candidato = impacto.collider.transform;
            while (candidato != null && candidato.name != "PowerUp_Extintor") candidato = candidato.parent;
            if (candidato != null && candidato.gameObject.activeInHierarchy) { extintor = candidato; break; }
        }
        if (extintor == null || !extintor.gameObject.activeInHierarchy) return;
        SaludJugador salud = FindAnyObjectByType<SaludJugador>();
        if (salud == null) return;
        salud.ActivarInvencibilidad(60f);
        extintor.gameObject.SetActive(false);
        mensajeTemporal = "Extintor recogido: 60 segundos de invencibilidad.";
        siguienteActualizacion = 0f;
    }

    void ActualizarHUD()
    {
        bool alarma = gestor != null && gestor.EstaActiva;
        if (botonAlarma != null) botonAlarma.interactable = !alarma;
        if (textoBotonAlarma != null) textoBotonAlarma.text = alarma ? "ALARMA ACTIVADA" : "ACTIVAR ALARMA DE INCENDIO  [F]";
        if (textoEstado == null) return;
        if (!string.IsNullOrEmpty(mensajeTemporal))
        {
            textoEstado.text = mensajeTemporal;
            mensajeTemporal = null;
        }
        else if (poblacion != null && alarma)
            textoEstado.text = "Personas evacuadas: " + poblacion.PersonasEvacuadas + " / " + poblacion.Cantidad +
                               "   |   Personas esperando orden: " + poblacion.PersonasEsperando + "   |   G: guiar 3, H: ayudar";
        else
            textoEstado.text = "Simulacro listo   |   Botón o F: alarma   |   G: guiar 3 personas   |   H: ayudar   |   ESC: cursor";
    }
}
