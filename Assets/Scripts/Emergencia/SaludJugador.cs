using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] float vidaMaxima = 100f;
    [SerializeField] float danoPorSegundo = 20f;
    [SerializeField] float segundosEnLlamas = 2f;
    [SerializeField, Min(0f)] float danoPorHumoSegundo = 7f;
    [SerializeField, Min(1f)] float multiplicadorHumoEnHabitacionInhabilitable = 2f;

    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
    [SerializeField] Image pantallaRoja;
    [SerializeField] ParticleSystem llamasEnVista;
    [SerializeField] AudioSource sonidoQuemadura;
    [SerializeField] GameObject mensajeFinal;
    TMP_Text textoInvencibilidad;

    float vida;
    float tiempoEnLlamas;
    float tiempoEnHumo;
    bool derrotado;
    bool habitacionInhabilitable;
    float invencibleHasta;

    public bool EsInvencible => Time.time < invencibleHasta;

    void Start()
    {
        vida = vidaMaxima;
        if (barraVida != null) { barraVida.maxValue = vidaMaxima; barraVida.value = vida; }
        if (mensajeFinal != null) mensajeFinal.SetActive(false);
        CrearHUDInvencibilidad();
    }

    public void Prender() { if (!EsInvencible) tiempoEnLlamas = segundosEnLlamas; }
    public void ExponerseAlHumo(bool zonaInhabilitable = false)
    {
        if (EsInvencible) return;
        tiempoEnHumo = 0.35f;
        habitacionInhabilitable = zonaInhabilitable;
    }

    public void ActivarInvencibilidad(float segundos)
    {
        invencibleHasta = Mathf.Max(invencibleHasta, Time.time + Mathf.Max(1f, segundos));
        tiempoEnLlamas = 0f;
        tiempoEnHumo = 0f;
        CrearHUDInvencibilidad();
        ActualizarHUDInvencibilidad();
    }

    void Update()
    {
        if (derrotado)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        ActualizarHUDInvencibilidad();
        if (EsInvencible)
        {
            tiempoEnLlamas = 0f;
            tiempoEnHumo = 0f;
            MostrarQuemadura(false, false);
            return;
        }

        bool ardiendo = tiempoEnLlamas > 0f;
        bool expuestoAlHumo = tiempoEnHumo > 0f;
        if (expuestoAlHumo) tiempoEnHumo -= Time.deltaTime;
        if (ardiendo || expuestoAlHumo)
        {
            if (ardiendo) tiempoEnLlamas -= Time.deltaTime;
            float dano = (ardiendo ? danoPorSegundo : 0f) + (expuestoAlHumo ? danoPorHumoSegundo * (habitacionInhabilitable ? multiplicadorHumoEnHabitacionInhabilitable : 1f) : 0f);
            vida -= dano * Time.deltaTime;
            if (barraVida != null) barraVida.value = Mathf.Max(0f, vida);
            if (vida <= 0f) { Perder(); return; }
        }
        MostrarQuemadura(ardiendo, expuestoAlHumo);
    }

    void CrearHUDInvencibilidad()
    {
        if (textoInvencibilidad != null) return;
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        GameObject objeto = new GameObject("HUD_Tiempo_Extintor", typeof(RectTransform), typeof(TextMeshProUGUI));
        objeto.transform.SetParent(canvas.transform, false);
        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 34f);
        rect.sizeDelta = new Vector2(440f, 54f);
        textoInvencibilidad = objeto.GetComponent<TMP_Text>();
        TMP_Text referencia = canvas.GetComponentInChildren<TMP_Text>(true);
        if (referencia != null) textoInvencibilidad.font = referencia.font;
        else if (TMP_Settings.defaultFontAsset != null) textoInvencibilidad.font = TMP_Settings.defaultFontAsset;
        textoInvencibilidad.fontSize = 24f;
        textoInvencibilidad.alignment = TextAlignmentOptions.Center;
        textoInvencibilidad.color = new Color(1f, 0.86f, 0.15f);
        textoInvencibilidad.raycastTarget = false;
        textoInvencibilidad.gameObject.SetActive(false);
    }

    void ActualizarHUDInvencibilidad()
    {
        if (textoInvencibilidad == null) return;
        float restante = Mathf.Max(0f, invencibleHasta - Time.time);
        textoInvencibilidad.gameObject.SetActive(restante > 0f);
        if (restante > 0f)
            textoInvencibilidad.text = "EXTINTOR: INVENCIBLE  " + Mathf.CeilToInt(restante).ToString("00") + " s";
    }

    void MostrarQuemadura(bool ardiendo, bool expuestoAlHumo)
    {
        if (pantallaRoja != null)
        {
            float alfa = (1f - vida / vidaMaxima) * 0.5f;
            if (ardiendo) alfa += 0.15f + Mathf.PingPong(Time.time * 2f, 0.15f);
            else if (expuestoAlHumo) alfa += 0.08f;
            Color color = pantallaRoja.color;
            color.a = alfa;
            pantallaRoja.color = color;
        }
        if (llamasEnVista == null) return;
        if (ardiendo && !llamasEnVista.isPlaying)
        {
            llamasEnVista.Play();
            if (sonidoQuemadura != null) sonidoQuemadura.Play();
        }
        else if (!ardiendo && llamasEnVista.isPlaying)
        {
            llamasEnVista.Stop();
            if (sonidoQuemadura != null) sonidoQuemadura.Stop();
        }
    }

    void Perder()
    {
        derrotado = true;
        vida = 0f;
        if (barraVida != null) barraVida.value = 0f;
        if (controlador != null) controlador.enabled = false;
        if (llamasEnVista != null) llamasEnVista.Stop();
        if (sonidoQuemadura != null) sonidoQuemadura.Stop();
        if (mensajeFinal != null) mensajeFinal.SetActive(true);
        Debug.Log("El jugador se quemo.");
    }
}
