using System;
using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Linq;

/// <summary>Conserva los eventos de emergencia existentes y permite iniciarla desde botón o teclado.</summary>
public sealed class GestorEmergencia : MonoBehaviour
{
    [SerializeField] UnityEvent alIniciarEmergencia;

    public static event Action EmergenciaIniciada;
    public bool EstaActiva { get; private set; }

    public void IniciarEmergencia()
    {
        if (EstaActiva) return;
        EstaActiva = true;
        CancelInvoke(nameof(IniciarEmergencia));
        Debug.Log("¡Empezó la emergencia!");
        if (alIniciarEmergencia != null) alIniciarEmergencia.Invoke();
        StartCoroutine(EncenderFuegosPorPiso());
        EmergenciaIniciada?.Invoke();
    }

    IEnumerator EncenderFuegosPorPiso()
    {
        Fuego[] fuegos = FindObjectsByType<Fuego>(FindObjectsInactive.Exclude)
            .OrderBy(f => f.transform.position.y)
            .ThenBy(f => f.transform.position.x)
            .ThenBy(f => f.transform.position.z).ToArray();
        for (int i = 0; i < fuegos.Length; i++)
        {
            // La secuencia avanza por las aulas. Las escaleras y salidas no
            // reciben fuego, por lo que permanecen como zonas de paso.
            if (i > 0) yield return new WaitForSeconds(6f);
            if (fuegos[i] != null) fuegos[i].Encender();
        }
    }
}
