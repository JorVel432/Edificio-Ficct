using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>Completa el simulacro cuando el jugador llega al punto de encuentro.</summary>
public sealed class FinalizarEvacuacion : MonoBehaviour
{
    [SerializeField] GameObject panelVictoria;
    [SerializeField] PoblacionFICCT poblacion;
    TMP_Text textoPuntaje;
    bool completada;

    public bool Completada => completada;

    public void SetPanelVictoria(GameObject panel)
    {
        panelVictoria = panel;
        BuscarTextoPuntaje();
    }

    void Awake()
    {
        if (poblacion == null) poblacion = FindAnyObjectByType<PoblacionFICCT>();
        BuscarTextoPuntaje();
    }

    void Update()
    {
        if (completada && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if (completada) ActualizarPuntaje();
    }

    void OnTriggerEnter(Collider otro)
    {
        CompletarPorContacto(otro);
    }

    public void CompletarPorContacto(Collider otro)
    {
        ControladorPrimeraPersona jugador = otro.GetComponentInParent<ControladorPrimeraPersona>();
        if (jugador == null || completada) return;

        completada = true;
        if (panelVictoria != null) panelVictoria.SetActive(true);
        ActualizarPuntaje();
        jugador.enabled = false;
    }

    void BuscarTextoPuntaje()
    {
        if (panelVictoria == null) return;
        textoPuntaje = panelVictoria.GetComponentInChildren<TMP_Text>(true);
    }

    void ActualizarPuntaje()
    {
        if (textoPuntaje == null) BuscarTextoPuntaje();
        if (textoPuntaje == null) return;
        int evacuadas = poblacion != null ? poblacion.PersonasEvacuadas : 0;
        int total = poblacion != null ? poblacion.Cantidad : 0;
        int normales = poblacion != null ? poblacion.NormalesEvacuados : 0;
        int rescatables = poblacion != null ? poblacion.RescatablesEvacuados : 0;
        int decanos = poblacion != null ? poblacion.DecanosEvacuados : 0;
        int puntaje = poblacion != null ? poblacion.PuntajeFinal : 0;
        string felicitacionDecano = decanos > 0
            ? "<size=175%><b><color=#FFD700>¡FELICIDADES, SALVASTE AL DECANO!</color></b></size>\n"
            : string.Empty;
        textoPuntaje.fontSize = 24f;
        textoPuntaje.text = "¡EVACUACIÓN COMPLETADA!\n" +
                            felicitacionDecano +
                            "Llegaste al punto de encuentro FICCT.\n" +
                            "NPCs en la zona verde: " + evacuadas + " / " + total + "\n" +
                            "Normales: " + normales + " x 10 = " + (normales * 10) + " pts\n" +
                            "Rescatables salvados: " + rescatables + " x 50 = " + (rescatables * 50) + " pts\n" +
                            "Decano Peinado: " + decanos + " x 100 = " + (decanos * 100) + " pts\n" +
                            "PUNTAJE TOTAL: " + puntaje + " puntos\n" +
                            "Pulsa R para reiniciar o ESC para salir.";
    }
}
