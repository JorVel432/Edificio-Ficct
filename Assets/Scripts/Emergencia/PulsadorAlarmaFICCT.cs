using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Pulsador físico de alarma: se activa mirando el pulsador y presionando E.</summary>
public sealed class PulsadorAlarmaFICCT : MonoBehaviour
{
    [SerializeField] GestorEmergencia gestor;

    public void Configurar(GestorEmergencia emergencia) => gestor = emergencia;

    void Awake()
    {
        if (gestor == null) gestor = FindAnyObjectByType<GestorEmergencia>();
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
        Camera camara = Camera.main;
        if (camara == null || gestor == null) return;
        if (Physics.Raycast(camara.transform.position, camara.transform.forward, out RaycastHit golpe, 2.4f) &&
            (golpe.collider.transform == transform || golpe.collider.transform.IsChildOf(transform)))
            gestor.IniciarEmergencia();
    }
}
