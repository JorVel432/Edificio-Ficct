using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.AI;
using System.Reflection;

public sealed class PuertaFICCT : MonoBehaviour
{
    public Transform hojaIzquierda;
    public Transform hojaDerecha;
    public NavMeshObstacle obstaculo;
    // Keep this as Component to avoid a compile-time dependency on AI Navigation's
    // assembly while still controlling the NavMeshLink component at runtime.
    public Component navMeshAcceso;
    public bool abierta = true;

    void Start() => AplicarEstado();

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
        Camera camara = Camera.main;
        if (camara == null) return;
        Ray rayo = new Ray(camara.transform.position, camara.transform.forward);
        if (Physics.Raycast(rayo, out RaycastHit impacto, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) &&
            (impacto.collider.transform == transform || impacto.collider.transform.IsChildOf(transform)))
            SetOpen(!abierta);
    }

    public void SetOpen(bool estado)
    {
        abierta = estado;
        AplicarEstado();
    }

    void AplicarEstado()
    {
        if (hojaIzquierda != null) hojaIzquierda.localRotation = Quaternion.Euler(0f, abierta ? 90f : 0f, 0f);
        if (hojaDerecha != null) hojaDerecha.localRotation = Quaternion.Euler(0f, abierta ? -90f : 0f, 0f);
        foreach (Collider collider in GetComponentsInChildren<Collider>(true))
        {
            if (collider.transform == transform)
            {
                // El collider de la raíz quedaba sólido incluso con las hojas abiertas,
                // lo que bloqueaba físicamente el acceso a las escaleras.
                collider.enabled = true;
                collider.isTrigger = abierta;
            }
            else collider.enabled = !abierta;
        }
        if (obstaculo != null) obstaculo.enabled = !abierta;
        if (navMeshAcceso != null)
        {
            System.Type tipo = navMeshAcceso.GetType();
            PropertyInfo activado = tipo.GetProperty("activated", BindingFlags.Instance | BindingFlags.Public);
            if (activado != null) activado.SetValue(navMeshAcceso, abierta);
            MethodInfo actualizar = tipo.GetMethod("UpdateLink", BindingFlags.Instance | BindingFlags.Public, null, System.Type.EmptyTypes, null);
            if (actualizar != null) actualizar.Invoke(navMeshAcceso, null);
        }
    }
}
