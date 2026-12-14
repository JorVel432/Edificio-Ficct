using UnityEngine;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.AI;

/// <summary>Localiza y permite guiar a la persona que espera ayuda durante la emergencia.</summary>
public sealed class PoblacionFICCT : MonoBehaviour
{
    static Material materialAlarma;
    static Material materialPowerUp;
    static Material materialMesaPeinado;
    static Material materialPeinadoVerde;
    static Material materialPeinadoImagen;
    static Mesh mallaCuboPeinado;
    [SerializeField] PersonaEvacuando[] personas;
    [SerializeField] Transform jugador;
    [SerializeField] Texture2D texturaDecano;
    [SerializeField, Min(1f)] float radioAyuda = 3.2f;
    PersonaEvacuando[] personasPendientesDeOrden = new PersonaEvacuando[0];
    PersonaEvacuando personaPeinado;

    public int Cantidad => personas == null ? 0 : personas.Length;

    public void Configurar(PersonaEvacuando[] lista, Transform controladorJugador)
    {
        personas = lista;
        jugador = controladorJugador;
    }

    void Awake()
    {
        GameObject edificio = GameObject.Find("FICCT_Ampliacion");
        if (edificio != null)
        {
            AsegurarPuertasDeEscalera(edificio);
            AsegurarHuecosDeEscalera(edificio);
            AsegurarDescansosLaterales(edificio);
            AsegurarFuegoEnCadaPiso(edificio);
            AsegurarTecho(edificio);
            AsegurarPulsadoresFisicos(edificio);
            AsegurarCuartoPeinado(edificio);
        }
        RepararNavegacionFisicaDeEscaleras();
        AsegurarPowerUpExtintor();
        if (edificio != null) personaPeinado = AsegurarNPCPeinado(edificio);
        if (personas == null || personas.Length == 0) personas = GetComponentsInChildren<PersonaEvacuando>(true);
        if (jugador == null)
        {
            GameObject playerObject = GameObject.Find("Jugador");
            if (playerObject != null) jugador = playerObject.transform;
        }

        // Conserva 20 personas distribuidas en los cuatro pisos. Los NPC que
        // solo patrullaban pasillos son los sobrantes de la escena de 24.
        var conservar = new List<PersonaEvacuando>();
        var retirar = new List<PersonaEvacuando>();
        foreach (PersonaEvacuando persona in personas)
        {
            if (persona == null) continue;
            if (persona.name.EndsWith("_Pasillo", StringComparison.Ordinal)) retirar.Add(persona);
            else conservar.Add(persona);
        }
        while (conservar.Count > 20)
        {
            retirar.Add(conservar[conservar.Count - 1]);
            conservar.RemoveAt(conservar.Count - 1);
        }
        foreach (PersonaEvacuando persona in retirar)
        {
            persona.gameObject.SetActive(false);
            Destroy(persona.gameObject);
        }
        personas = conservar.ToArray();
        if (personaPeinado != null)
        {
            var listaCompleta = new List<PersonaEvacuando>(personas);
            if (!listaCompleta.Contains(personaPeinado)) listaCompleta.Add(personaPeinado);
            personas = listaCompleta.ToArray();
        }
        AsegurarPeinadoSoloEnCuarto();
        ConfigurarDestinosDeEvacuacion();
        PrepararRutinasEnAulas();
    }

    void ConfigurarDestinosDeEvacuacion()
    {
        Transform encuentro = GameObject.Find("PuntoEncuentro")?.transform;
        Transform salidaA = GameObject.Find("Ruta_Salida_Principal_NPC")?.transform;
        Transform salidaB = GameObject.Find("Ruta_Salida_Emergencia_NPC")?.transform;
        PuertaFICCT puertaA = GameObject.Find("Puerta_Salida_Principal")?.GetComponent<PuertaFICCT>();
        PuertaFICCT puertaB = GameObject.Find("Puerta_Salida_Emergencia")?.GetComponent<PuertaFICCT>();
        foreach (PersonaEvacuando persona in personas)
            if (persona != null) persona.ConfigurarDestinosEvacuacion(encuentro, salidaA, salidaB, puertaA, puertaB);
    }

    static void AsegurarPuertasDeEscalera(GameObject edificio)
    {
        for (int piso = 2; piso <= 4; piso++)
        {
            Transform marco = edificio.transform.Find("Marco_Puerta_Escalera_P" + piso);
            Transform puertaTransform = edificio.transform.Find("Puerta_Escalera_P" + piso);
            if (marco == null || puertaTransform == null) continue;
            // El marco estÃ¡ centrado a media altura; la raÃ­z de la puerta estÃ¡ en el piso.
            puertaTransform.SetPositionAndRotation(new Vector3(marco.position.x, marco.position.y - 1.5f, marco.position.z), puertaTransform.rotation);
            PuertaFICCT puerta = puertaTransform.GetComponent<PuertaFICCT>();
            if (puerta != null) puerta.SetOpen(true);
        }
        // Amplía los pasos interiores y las dos salidas, manteniendo el marco existente.
        foreach (PuertaFICCT puerta in edificio.GetComponentsInChildren<PuertaFICCT>(true))
        {
            BoxCollider paso = puerta.GetComponent<BoxCollider>();
            if (paso == null) continue;
            if (puerta.name.StartsWith("Puerta_", StringComparison.Ordinal))
            {
                Vector3 tamano = paso.size;
                if (Mathf.Abs(tamano.z) >= Mathf.Abs(tamano.x)) tamano.z = Mathf.Max(tamano.z, 2.5f);
                else tamano.x = Mathf.Max(tamano.x, 2.5f);
                paso.size = tamano;
                foreach (Transform pieza in puerta.GetComponentsInChildren<Transform>(true))
                {
                    if (pieza.name.StartsWith("Bisagra_Izquierda", StringComparison.Ordinal)) pieza.localPosition = new Vector3(pieza.localPosition.x, pieza.localPosition.y, -1.25f);
                    else if (pieza.name.StartsWith("Bisagra_Derecha", StringComparison.Ordinal)) pieza.localPosition = new Vector3(pieza.localPosition.x, pieza.localPosition.y, 1.25f);
                    else if (pieza.name.StartsWith("Hoja_Izquierda", StringComparison.Ordinal))
                    {
                        pieza.localPosition = new Vector3(pieza.localPosition.x, pieza.localPosition.y, 0.65f);
                        pieza.localScale = new Vector3(pieza.localScale.x, pieza.localScale.y, 1.2f);
                    }
                    else if (pieza.name.StartsWith("Hoja_Derecha", StringComparison.Ordinal))
                    {
                        pieza.localPosition = new Vector3(pieza.localPosition.x, pieza.localPosition.y, -0.65f);
                        pieza.localScale = new Vector3(pieza.localScale.x, pieza.localScale.y, 1.2f);
                    }
                }
            }
        }
    }

    static void AsegurarHuecosDeEscalera(GameObject edificio)
    {
        for (int piso = 2; piso <= 4; piso++)
        {
            string baseNombre = "HuecoEscalera_P" + piso;
            if (edificio.transform.Find(baseNombre + "_Izquierda") != null) continue;
            Transform losa = edificio.transform.Find("Pasillo_Conector_P" + piso);
            if (losa == null) continue;

            BoxCollider original = losa.GetComponent<BoxCollider>();
            if (original == null) continue;
            Bounds b = original.bounds;
            float anchoHueco = 2.3f;
            float largoHueco = 4.4f;
            float huecoMinX = b.center.x - anchoHueco * 0.5f;
            float huecoMaxX = b.center.x + anchoHueco * 0.5f;
            float huecoMinZ = b.center.z - largoHueco * 0.5f;
            float huecoMaxZ = b.center.z + largoHueco * 0.5f;
            Material material = losa.GetComponent<Renderer>() != null ? losa.GetComponent<Renderer>().sharedMaterial : null;
            float grosor = Mathf.Max(0.1f, b.size.y);

            losa.gameObject.SetActive(false);
            CrearSeccionPiso(edificio.transform, baseNombre + "_Izquierda", new Vector3((b.min.x + huecoMinX) * 0.5f, b.center.y, b.center.z), new Vector3(huecoMinX - b.min.x, grosor, b.size.z), material);
            CrearSeccionPiso(edificio.transform, baseNombre + "_Derecha", new Vector3((huecoMaxX + b.max.x) * 0.5f, b.center.y, b.center.z), new Vector3(b.max.x - huecoMaxX, grosor, b.size.z), material);
            CrearSeccionPiso(edificio.transform, baseNombre + "_Frente", new Vector3(b.center.x, b.center.y, (b.min.z + huecoMinZ) * 0.5f), new Vector3(b.size.x, grosor, huecoMinZ - b.min.z), material);
            CrearSeccionPiso(edificio.transform, baseNombre + "_Fondo", new Vector3(b.center.x, b.center.y, (huecoMaxZ + b.max.z) * 0.5f), new Vector3(b.size.x, grosor, b.max.z - huecoMaxZ), material);
        }
    }

    static void CrearSeccionPiso(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        pieza.transform.SetParent(padre, true);
        pieza.transform.position = posicion;
        pieza.transform.localScale = escala;
        if (material != null) pieza.GetComponent<Renderer>().sharedMaterial = material;
    }

    static GameObject CrearCuboCuarto(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        pieza.transform.SetParent(padre, true);
        pieza.transform.position = posicion;
        pieza.transform.localScale = escala;
        if (material != null) pieza.GetComponent<Renderer>().sharedMaterial = material;
        return pieza;
    }

    static Material CrearMaterialColor(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return null;
        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    static void AsegurarCuartoPeinado(GameObject edificio)
    {
        if (edificio.transform.Find("Cuarto_Peinado_P1") != null) return;

        Transform pisoReferencia = edificio.transform.Find("Piso_Aula_Adyacente_P1");
        Transform paredReferencia = edificio.transform.Find("Pared_AlaSur_Este_P1");
        Material materialPiso = pisoReferencia != null && pisoReferencia.GetComponent<Renderer>() != null
            ? pisoReferencia.GetComponent<Renderer>().sharedMaterial : null;
        Material materialPared = paredReferencia != null && paredReferencia.GetComponent<Renderer>() != null
            ? paredReferencia.GetComponent<Renderer>().sharedMaterial : null;

        GameObject cuarto = new GameObject("Cuarto_Peinado_P1");
        cuarto.transform.SetParent(edificio.transform, true);
        cuarto.transform.position = Vector3.zero;

        // Se ocupa el espacio libre junto al aula sur del primer piso. Dos pasos
        // abiertos conectan el cuarto con el pasillo y con el aula existente.
        CrearCuboCuarto(cuarto.transform, "Piso_Cuarto_Peinado_P1", new Vector3(9f, -0.1f, -3f), new Vector3(6f, 0.2f, 6f), materialPiso);
        CrearCuboCuarto(cuarto.transform, "Pared_Cuarto_Peinado_Oeste_P1", new Vector3(6f, 1.5f, -3f), new Vector3(0.2f, 3f, 6f), materialPared);
        CrearCuboCuarto(cuarto.transform, "Pared_Cuarto_Peinado_Sur_P1", new Vector3(9f, 1.5f, -6f), new Vector3(6f, 3f, 0.2f), materialPared);

        // Abertura norte hacia el corredor del primer piso.
        CrearCuboCuarto(cuarto.transform, "Pared_Cuarto_Peinado_Norte_Izq_P1", new Vector3(7f, 1.5f, 0f), new Vector3(2f, 3f, 0.2f), materialPared);
        CrearCuboCuarto(cuarto.transform, "Pared_Cuarto_Peinado_Norte_Der_P1", new Vector3(11f, 1.5f, 0f), new Vector3(2f, 3f, 0.2f), materialPared);
        CrearCuboCuarto(cuarto.transform, "Dintel_Cuarto_Peinado_Norte_P1", new Vector3(9f, 2.6f, 0f), new Vector3(2f, 0.8f, 0.2f), materialPared);

        // Sustituye el muro compartido por dos tramos con un paso amplio al aula vecina.
        Transform muroCompartido = edificio.transform.Find("Pared_AlaSur_Oeste_P1");
        if (muroCompartido != null) muroCompartido.gameObject.SetActive(false);
        CrearCuboCuarto(cuarto.transform, "Pared_Compartida_Peinado_Sur_Izq_P1", new Vector3(12f, 1.5f, -5f), new Vector3(0.2f, 3f, 2f), materialPared);
        CrearCuboCuarto(cuarto.transform, "Pared_Compartida_Peinado_Sur_Der_P1", new Vector3(12f, 1.5f, -1f), new Vector3(0.2f, 3f, 2f), materialPared);
        CrearCuboCuarto(cuarto.transform, "Dintel_Cuarto_Peinado_Aula_P1", new Vector3(12f, 2.6f, -3f), new Vector3(0.2f, 0.8f, 2f), materialPared);

        if (materialMesaPeinado == null) materialMesaPeinado = CrearMaterialColor(new Color(0.38f, 0.20f, 0.10f));
        GameObject mesa = new GameObject("Mesa_Cuarto_Peinado");
        mesa.transform.SetParent(cuarto.transform, true);
        mesa.transform.position = Vector3.zero;
        CrearCuboCuarto(mesa.transform, "Tablero", new Vector3(9f, 0.88f, -3f), new Vector3(1.8f, 0.12f, 0.95f), materialMesaPeinado);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                CrearCuboCuarto(mesa.transform, "Pata_" + x + "_" + z, new Vector3(9f + x * 0.76f, 0.43f, -3f + z * 0.36f), new Vector3(0.10f, 0.86f, 0.10f), materialMesaPeinado);

        GameObject rotulo = new GameObject("Rotulo_Cuarto_Peinado");
        rotulo.transform.SetParent(cuarto.transform, true);
        rotulo.transform.position = new Vector3(9f, 2.55f, 0.11f);
        TextMesh texto = rotulo.AddComponent<TextMesh>();
        texto.text = "CUARTO DEL DECANO";
        texto.fontSize = 38;
        texto.characterSize = 0.055f;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        texto.color = Color.white;
    }

    PersonaEvacuando AsegurarNPCPeinado(GameObject edificio)
    {
        Transform contenedor = edificio.transform.Find("PoblacionNPC_FICCT");
        if (contenedor == null)
        {
            GameObject objetoContenedor = new GameObject("PoblacionNPC_FICCT");
            objetoContenedor.transform.SetParent(edificio.transform, true);
            contenedor = objetoContenedor.transform;
        }
        Transform existente = contenedor.Find("NPC_Decano_Peinado");
        GameObject npc = existente != null ? existente.gameObject : new GameObject("NPC_Decano_Peinado");
        npc.SetActive(true);
        if (existente == null)
        {
            npc.transform.SetParent(contenedor, true);
            npc.transform.position = new Vector3(10.15f, 0f, -4.45f);
        }
        NavMeshAgent agente = npc.GetComponent<NavMeshAgent>();
        if (agente == null) agente = npc.AddComponent<NavMeshAgent>();
        agente.radius = 0.28f;
        agente.height = 1.75f;
        agente.speed = 1.3f;
        agente.acceleration = 8f;
        agente.angularSpeed = 300f;
        agente.stoppingDistance = 0.25f;

        Transform cuerpoExistente = npc.transform.Find("Cuerpo");
        GameObject cuerpo = cuerpoExistente != null ? cuerpoExistente.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
        cuerpo.name = "Cuerpo";
        cuerpo.transform.SetParent(npc.transform, false);
        cuerpo.transform.localPosition = new Vector3(0f, 0.82f, 0f);
        cuerpo.transform.localScale = new Vector3(1.18f, 1.55f, 0.42f);
        MeshFilter filtroCuerpo = cuerpo.GetComponent<MeshFilter>();
        if (filtroCuerpo != null)
        {
            if (mallaCuboPeinado == null) mallaCuboPeinado = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (mallaCuboPeinado != null) filtroCuerpo.sharedMesh = mallaCuboPeinado;
        }
        foreach (Collider collider in cuerpo.GetComponents<Collider>()) collider.enabled = false;
        BoxCollider colliderCuerpo = cuerpo.GetComponent<BoxCollider>();
        if (colliderCuerpo == null) colliderCuerpo = cuerpo.AddComponent<BoxCollider>();
        colliderCuerpo.enabled = true;
        colliderCuerpo.isTrigger = true;
        if (materialPeinadoVerde == null) materialPeinadoVerde = CrearMaterialColor(new Color(0.12f, 0.82f, 0.22f));
        if (texturaDecano != null)
        {
            if (materialPeinadoImagen == null)
            {
                materialPeinadoImagen = CrearMaterialColor(Color.white);
                if (materialPeinadoImagen != null)
                {
                    if (materialPeinadoImagen.HasProperty("_BaseMap")) materialPeinadoImagen.SetTexture("_BaseMap", texturaDecano);
                    if (materialPeinadoImagen.HasProperty("_MainTex")) materialPeinadoImagen.SetTexture("_MainTex", texturaDecano);
                }
            }
            if (materialPeinadoImagen != null) cuerpo.GetComponent<Renderer>().sharedMaterial = materialPeinadoImagen;
        }
        else if (materialPeinadoVerde != null) cuerpo.GetComponent<Renderer>().sharedMaterial = materialPeinadoVerde;

        Transform retratoExistente = npc.transform.Find("Cara_Decano_Textura");
        if (retratoExistente == null) retratoExistente = npc.transform.Find("Textura_Decano");
        if (retratoExistente != null) retratoExistente.gameObject.SetActive(false);

        // Un zócalo verde fino conserva una identificación rápida sin tapar la foto.
        Transform indicadorExistente = npc.transform.Find("Identificador_Verde_Peinado");
        GameObject indicador = indicadorExistente != null ? indicadorExistente.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
        indicador.name = "Identificador_Verde_Peinado";
        indicador.transform.SetParent(npc.transform, false);
        indicador.transform.localPosition = new Vector3(0f, 0.025f, 0f);
        indicador.transform.localScale = new Vector3(1.28f, 0.05f, 0.5f);
        Collider colliderIndicador = indicador.GetComponent<Collider>();
        if (colliderIndicador != null) colliderIndicador.isTrigger = true;
        if (materialPeinadoVerde != null) indicador.GetComponent<Renderer>().sharedMaterial = materialPeinadoVerde;

        PersonaEvacuando persona = npc.GetComponent<PersonaEvacuando>();
        if (persona == null) persona = npc.AddComponent<PersonaEvacuando>();
        persona.ConfigurarCuerpo(cuerpo.transform);
        persona.ConfigurarCategoriaPuntaje(PersonaEvacuando.CategoriaPuntajeNPC.Decano);
        if (NavMesh.SamplePosition(npc.transform.position, out NavMeshHit punto, 1.5f, NavMesh.AllAreas)) npc.transform.position = punto.position;
        return persona;
    }

    static void AsegurarDescansosLaterales(GameObject edificio)
    {
        foreach (Transform pieza in edificio.GetComponentsInChildren<Transform>(true))
        {
            if (!pieza.name.StartsWith("Descanso_P", StringComparison.Ordinal) ||
                !(pieza.name.EndsWith("_Inferior", StringComparison.Ordinal) || pieza.name.EndsWith("_Superior", StringComparison.Ordinal))) continue;
            Vector3 posicion = pieza.position;
            bool descansoSuperior = pieza.name.EndsWith("_Superior", StringComparison.Ordinal);
            posicion.x = descansoSuperior ? 15f : 17f;
            pieza.position = posicion;
            pieza.localScale = descansoSuperior ? new Vector3(3f, 0.2f, 1f) : new Vector3(1.8f, 0.2f, 0.8f);
        }

        // El tramo superior necesita un descanso que una la rampa con el pasillo P4.
        if (edificio.transform.Find("Descanso_P4_Superior") == null)
        {
            GameObject descanso = GameObject.CreatePrimitive(PrimitiveType.Cube);
            descanso.name = "Descanso_P4_Superior";
            descanso.transform.SetParent(edificio.transform, true);
            descanso.transform.position = new Vector3(15.5f, 8.9f, 4.8f);
            descanso.transform.localScale = new Vector3(5f, 0.2f, 1f);
            Transform referencia = edificio.transform.Find("Pasillo_Conector_P4");
            Renderer destino = descanso.GetComponent<Renderer>();
            Renderer fuente = referencia != null ? referencia.GetComponent<Renderer>() : null;
            if (fuente != null && destino != null) destino.sharedMaterial = fuente.sharedMaterial;
        }
    }

    static void AsegurarFuegoEnCadaPiso(GameObject edificio)
    {
        // Reutiliza también las llamas referenciadas por los eventos persistentes
        // de la alarma; así la propagación secuencial controla los mismos objetos.
        Fuego[] actuales = FindObjectsByType<Fuego>(FindObjectsInactive.Include);
        if (actuales.Length == 0) return;
        Fuego plantilla = actuales[0];
        var usados = new HashSet<Fuego>();
        string[] aulas = { "Oeste", "Este", "Sur" };
        for (int piso = 0; piso < 4; piso++)
        {
            for (int aula = 0; aula < aulas.Length; aula++)
            {
                float x = aula == 0 ? 3f : aula == 1 ? 9f : 15f;
                float z = aula == 2 ? -3f : 3f;
                Vector3 destino = new Vector3(x, piso * 3f, z);
                Fuego fuego = null;
                float distancia = float.PositiveInfinity;
                foreach (Fuego candidato in actuales)
                {
                    if (candidato == null || usados.Contains(candidato)) continue;
                    if (Mathf.Abs(candidato.transform.position.y - destino.y) > 1.4f) continue;
                    float d = Vector3.SqrMagnitude(candidato.transform.position - destino);
                    if (d < distancia) { fuego = candidato; distancia = d; }
                }
                if (fuego == null)
                {
                    GameObject copia = Instantiate(plantilla.gameObject, edificio.transform);
                    copia.SetActive(true);
                    fuego = copia.GetComponent<Fuego>();
                }
                if (fuego == null) continue;
                usados.Add(fuego);
                if (!fuego.transform.IsChildOf(edificio.transform)) fuego.transform.SetParent(edificio.transform, true);
                fuego.transform.SetPositionAndRotation(destino, Quaternion.identity);
                fuego.name = "Fuego_Aula_" + aulas[aula] + "_P" + (piso + 1);
                fuego.ConfigurarRetrasoPropagacion(0f);
                fuego.ConfigurarTiempoInhabilitable(180f);
            }
        }
    }

    void PrepararRutinasEnAulas()
    {
        var seguir = new List<PersonaEvacuando>();
        var asignadasParaSeguir = new HashSet<PersonaEvacuando>();
        for (int piso = 3; piso >= 1 && asignadasParaSeguir.Count < 3; piso--)
        {
            PersonaEvacuando candidata = null;
            float distancia = float.PositiveInfinity;
            foreach (PersonaEvacuando persona in personas)
            {
                if (persona == null || asignadasParaSeguir.Contains(persona)) continue;
                int pisoPersona = Mathf.Clamp(Mathf.RoundToInt(persona.transform.position.y / 3f), 0, 3);
                if (pisoPersona != piso) continue;
                Vector3 p = persona.transform.position;
                float d = Mathf.Abs(p.x - 9f) + Mathf.Abs(p.z - 3f);
                if (d < distancia) { candidata = persona; distancia = d; }
            }
            if (candidata != null) asignadasParaSeguir.Add(candidata);
        }
        foreach (PersonaEvacuando rescatista in asignadasParaSeguir)
        {
            rescatista.ConfigurarCategoriaPuntaje(PersonaEvacuando.CategoriaPuntajeNPC.Rescatable);
            int piso = Mathf.Clamp(Mathf.RoundToInt(rescatista.transform.position.y / 3f), 0, 3);
            // Los tres NPC que requieren ayuda esperan en el pasillo de la
            // escalera, fuera de las aulas que reciben fuego.
            rescatista.ColocarEnPuntoSeguro(new Vector3(13.25f, piso * 3f + 0.1f, 3f));
        }
        foreach (PersonaEvacuando persona in personas)
        {
            if (persona == null) continue;
            if (persona.CategoriaPuntaje == PersonaEvacuando.CategoriaPuntajeNPC.Decano)
            {
                persona.ConfigurarActividadDeAula(new Vector3[0], 1.3f, true);
                seguir.Add(persona);
                continue;
            }
            Vector3 p = persona.transform.position;
            int piso = Mathf.Clamp(Mathf.RoundToInt(p.y / 3f), 0, 3);
            bool sur = p.x >= 12f || p.z < 0f;
            bool este = !sur && p.x >= 6f;
            float centroX = sur ? 15f : este ? 9f : 3f;
            float centroZ = sur ? -3f : 3f;
            Vector3[] recorrido = {
                new Vector3(centroX - 1.1f, piso * 3f + 0.1f, centroZ - 1.1f),
                new Vector3(centroX + 1.1f, piso * 3f + 0.1f, centroZ - 1.1f),
                new Vector3(centroX + 1.1f, piso * 3f + 0.1f, centroZ + 1.1f),
                new Vector3(centroX - 1.1f, piso * 3f + 0.1f, centroZ + 1.1f)
            };
            bool esperarOrden = asignadasParaSeguir.Contains(persona);
            persona.ConfigurarActividadDeAula(recorrido, UnityEngine.Random.Range(1.0f, 1.85f), esperarOrden);
            if (esperarOrden) seguir.Add(persona);
        }
        personasPendientesDeOrden = seguir.ToArray();
    }

    void AsegurarPeinadoSoloEnCuarto()
    {
        if (personas == null) return;
        foreach (PersonaEvacuando persona in personas)
        {
            if (persona == null || persona == personaPeinado) continue;
            Vector3 posicion = persona.transform.position;
            bool estaEnCuartoPeinado = posicion.y < 1.6f && posicion.x > 6.15f && posicion.x < 11.85f && posicion.z > -5.85f && posicion.z < -0.15f;
            if (estaEnCuartoPeinado) persona.ColocarEnPuntoSeguro(new Vector3(13.5f, 0.1f, 2.5f));
        }
    }

    void AsegurarPowerUpExtintor()
    {
        if (GameObject.Find("PowerUp_Extintor") != null) return;
        if (materialPowerUp == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null)
            {
                materialPowerUp = new Material(shader);
                Color amarillo = new Color(1f, 0.76f, 0.04f);
                if (materialPowerUp.HasProperty("_BaseColor")) materialPowerUp.SetColor("_BaseColor", amarillo);
                if (materialPowerUp.HasProperty("_Color")) materialPowerUp.SetColor("_Color", amarillo);
            }
        }

        GameObject powerUp = new GameObject("PowerUp_Extintor");
        powerUp.transform.position = new Vector3(16.7f, 9.05f, 1.5f);
        BoxCollider zona = powerUp.AddComponent<BoxCollider>();
        zona.isTrigger = true;
        zona.size = new Vector3(1.2f, 2.1f, 1.2f);
        zona.center = new Vector3(0f, 1f, 0f);

        GameObject cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cuerpo.name = "Modelo_NPC_Amarillo_Cuerpo";
        cuerpo.transform.SetParent(powerUp.transform, false);
        cuerpo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        cuerpo.transform.localScale = new Vector3(0.42f, 0.68f, 0.42f);
        Collider cuerpoCollider = cuerpo.GetComponent<Collider>();
        if (cuerpoCollider != null) cuerpoCollider.isTrigger = true;
        GameObject cabeza = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cabeza.name = "Modelo_NPC_Amarillo_Cabeza";
        cabeza.transform.SetParent(powerUp.transform, false);
        cabeza.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        cabeza.transform.localScale = Vector3.one * 0.42f;
        Collider cabezaCollider = cabeza.GetComponent<Collider>();
        if (cabezaCollider != null) cabezaCollider.isTrigger = true;
        if (materialPowerUp != null)
        {
            cuerpo.GetComponent<Renderer>().sharedMaterial = materialPowerUp;
            cabeza.GetComponent<Renderer>().sharedMaterial = materialPowerUp;
        }

        GameObject rotulo = new GameObject("Rotulo_Extintor");
        rotulo.transform.SetParent(powerUp.transform, false);
        rotulo.transform.localPosition = new Vector3(0f, 2.05f, 0f);
        TextMesh texto = rotulo.AddComponent<TextMesh>();
        texto.text = "EXTINTOR  [E]";
        texto.fontSize = 36;
        texto.characterSize = 0.07f;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        texto.color = Color.yellow;
    }

    public int OrdenarSeguirJugador()
    {
        if (jugador == null || personasPendientesDeOrden == null) return 0;
        int ordenadas = 0;
        foreach (PersonaEvacuando persona in personasPendientesDeOrden)
            if (persona != null && persona.ComenzarGuia(jugador)) ordenadas++;
        return ordenadas;
    }

    static int PisoDesdeNombre(string nombre)
    {
        const string prefijoPiso = "Fuego_Piso_";
        if (nombre.StartsWith(prefijoPiso, StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(nombre.Substring(prefijoPiso.Length), out int numeroPiso))
            return Mathf.Clamp(numeroPiso - 1, 0, 3);
        int guion = nombre.LastIndexOf('_');
        if (guion >= 0 && int.TryParse(nombre.Substring(guion + 1), out int indice))
            return Mathf.Clamp(indice, 0, 3);
        return 0;
    }

    static void AsegurarTecho(GameObject edificio)
    {
        if (edificio.transform.Find("Techo_FICCT") != null) return;
        Bounds limites = new Bounds();
        bool hayPiso = false;
        foreach (Collider suelo in edificio.GetComponentsInChildren<Collider>(true))
        {
            string nombre = suelo.gameObject.name;
            if (!(nombre.StartsWith("Piso", StringComparison.OrdinalIgnoreCase) || nombre.Equals("PISO", StringComparison.OrdinalIgnoreCase)) || nombre.Contains("Patio")) continue;
            if (!hayPiso) { limites = suelo.bounds; hayPiso = true; }
            else limites.Encapsulate(suelo.bounds);
        }
        if (!hayPiso) limites = new Bounds(new Vector3(9f, 4.5f, 0f), new Vector3(18f, 9f, 12f));

        GameObject techo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        techo.name = "Techo_FICCT";
        techo.transform.SetParent(edificio.transform, true);
        techo.transform.position = new Vector3(limites.center.x, limites.max.y + 2.9f, limites.center.z);
        techo.transform.localScale = new Vector3(Mathf.Max(12f, limites.size.x + 0.35f), 0.25f, Mathf.Max(8f, limites.size.z + 0.35f));
        foreach (Renderer render in edificio.GetComponentsInChildren<Renderer>(true))
            if (render.gameObject.name.Contains("Pared") && render.sharedMaterial != null)
            {
                techo.GetComponent<Renderer>().sharedMaterial = render.sharedMaterial;
                break;
            }
    }

    static void AsegurarPulsadoresFisicos(GameObject edificio)
    {
        GestorEmergencia gestor = FindAnyObjectByType<GestorEmergencia>();
        if (gestor == null) return;
        if (materialAlarma == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null)
            {
                materialAlarma = new Material(shader);
                if (materialAlarma.HasProperty("_BaseColor")) materialAlarma.SetColor("_BaseColor", new Color(0.8f, 0.035f, 0.02f));
                if (materialAlarma.HasProperty("_Color")) materialAlarma.SetColor("_Color", new Color(0.8f, 0.035f, 0.02f));
            }
        }

        for (int piso = 0; piso < 4; piso++)
        {
            string nombre = "Pulsador_Alarma_Incendio_P" + (piso + 1);
            Transform existente = edificio.transform.Find(nombre);
            GameObject pulsador = existente != null ? existente.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            pulsador.name = nombre;
            if (existente == null) pulsador.transform.SetParent(edificio.transform, true);
            pulsador.transform.SetPositionAndRotation(new Vector3(14.4f, piso * 3f + 1.25f, 5.78f), Quaternion.identity);
            pulsador.transform.localScale = new Vector3(0.28f, 0.34f, 0.12f);
            Renderer render = pulsador.GetComponent<Renderer>();
            if (render != null && materialAlarma != null) render.sharedMaterial = materialAlarma;
            BoxCollider colision = pulsador.GetComponent<BoxCollider>();
            if (colision != null) colision.isTrigger = false;
            PulsadorAlarmaFICCT control = pulsador.GetComponent<PulsadorAlarmaFICCT>();
            if (control == null) control = pulsador.AddComponent<PulsadorAlarmaFICCT>();
            control.Configurar(gestor);

            GameObject rotulo = GameObject.Find(nombre + "_Rotulo");
            if (rotulo == null) rotulo = new GameObject(nombre + "_Rotulo");
            rotulo.transform.SetParent(edificio.transform, true);
            rotulo.transform.SetPositionAndRotation(pulsador.transform.position + Vector3.back * 0.07f, Quaternion.Euler(0f, 180f, 0f));
            TextMesh texto = rotulo.GetComponent<TextMesh>();
            if (texto == null) texto = rotulo.AddComponent<TextMesh>();
            texto.text = "ALARMA";
            texto.fontSize = 32;
            texto.characterSize = 0.07f;
            texto.anchor = TextAnchor.MiddleCenter;
            texto.alignment = TextAlignment.Center;
            texto.color = Color.white;
        }
    }

    static void RepararNavegacionFisicaDeEscaleras()
    {
        GameObject edificio = GameObject.Find("FICCT_Ampliacion");
        if (edificio == null) return;
        var enlacesEscalera = new List<MonoBehaviour>();

        foreach (Transform pieza in edificio.GetComponentsInChildren<Transform>(true))
        {
            // En el tramo intermedio queda visible solo la rampa; se conserva
            // la jerarquía y sus componentes físicos sin borrar objetos.
            if (pieza.name.StartsWith("Escalera_Tramo2_", StringComparison.Ordinal) &&
                !pieza.name.Contains("RampaAccesibleNavMesh"))
            {
                foreach (Renderer modelo in pieza.GetComponentsInChildren<Renderer>(true)) modelo.enabled = false;
            }

            // The continuous ramp is the only colliding walking surface.
            if (pieza.name.StartsWith("Escalera_Tramo", StringComparison.Ordinal) && pieza.name.Contains("Pelda"))
                foreach (Collider stepCollider in pieza.GetComponents<Collider>()) stepCollider.enabled = false;
            if (pieza.name.StartsWith("Puerta_Escalera_P", StringComparison.Ordinal))
            {
                PuertaFICCT puerta = pieza.GetComponent<PuertaFICCT>();
                if (puerta != null) puerta.SetOpen(true);
            }
            if (pieza.name.Contains("RampaAccesibleNavMesh"))
            {
                int tramo = pieza.name.Contains("Tramo1") ? 1 : pieza.name.Contains("Tramo2") ? 2 : pieza.name.Contains("Tramo3") ? 3 : 0;
                if (tramo > 0)
                {
                    // Tres tramos rectos en la misma direcciÃ³n: evita que una
                    // rampa quede justo encima de la cabeza en cada rellano.
                    pieza.SetPositionAndRotation(new Vector3(15.7f, (tramo - 1) * 3f + 1.5f, 3f),
                        Quaternion.Euler(319.3f, 0f, 0f));
                    pieza.localScale = new Vector3(1.8f, 0.08f, 4.2f);
                }
                foreach (Collider colision in pieza.GetComponentsInChildren<Collider>(true)) colision.enabled = true;
            }

            if (!pieza.name.StartsWith("NavMeshLink_Escalera_", StringComparison.Ordinal)) continue;
            foreach (MonoBehaviour componente in pieza.GetComponents<MonoBehaviour>())
                if (componente != null && componente.GetType().Name == "NavMeshLink") enlacesEscalera.Add(componente);
        }

        // La NavMesh previa se horneÃ³ con las rampas desactivadas. Reconstruye la
        // superficie existente con rampas fÃ­sicas y luego apaga los enlaces que
        // permitÃ­an a los NPC cruzar plantas sin recorrer la escalera.
        MonoBehaviour superficie = null;
        foreach (MonoBehaviour componente in edificio.GetComponentsInChildren<MonoBehaviour>(true))
            if (componente != null && componente.GetType().Name == "NavMeshSurface") { superficie = componente; break; }
        if (superficie == null) return;

        try
        {
            Physics.SyncTransforms();
            System.Type tipo = superficie.GetType();
            MethodInfo hornear = tipo.GetMethod("BuildNavMesh", Type.EmptyTypes);
            if (hornear == null) return;
            hornear.Invoke(superficie, null);
            if (tipo.GetProperty("navMeshData")?.GetValue(superficie) == null) return;

            foreach (MonoBehaviour enlace in enlacesEscalera)
            {
                var activado = enlace.GetType().GetProperty("activated");
                if (activado != null) activado.SetValue(enlace, false);
                enlace.GetType().GetMethod("UpdateLink", Type.EmptyTypes)?.Invoke(enlace, null);
            }
            AsegurarEnlacesLocalesDeDescanso(edificio.transform);
            AsegurarEnlacesCuartoPeinado(edificio.transform);
            Debug.Log("NavMesh actualizada usando las rampas fÃ­sicas de las escaleras.");
        }
        catch (Exception error)
        {
            Debug.LogError("No se pudo hornear la escalera fÃ­sica; se mantienen los enlaces NavMesh existentes. " + error.GetBaseException().Message);
        }
    }

    static void AsegurarEnlacesLocalesDeDescanso(Transform edificio)
    {
        Type tipoLink = null;
        foreach (var ensamblado in AppDomain.CurrentDomain.GetAssemblies())
        {
            tipoLink = ensamblado.GetType("Unity.AI.Navigation.NavMeshLink");
            if (tipoLink != null) break;
        }
        if (tipoLink == null) return;

        for (int piso = 2; piso <= 3; piso++)
        {
            string nombre = "NavMeshLink_Descanso_P" + piso;
            if (GameObject.Find(nombre) != null) continue;
            float yPiso = (piso - 1) * 3f;
            Vector3 puntoRampa = new Vector3(16f, yPiso + 0.1f, 1.4f);
            Vector3 puntoPasillo = new Vector3(17.4f, yPiso + 0.05f, 1.2f);
            if (NavMesh.SamplePosition(puntoRampa, out NavMeshHit rampa, 0.35f, NavMesh.AllAreas)) puntoRampa = rampa.position;
            if (NavMesh.SamplePosition(puntoPasillo, out NavMeshHit pasillo, 0.35f, NavMesh.AllAreas)) puntoPasillo = pasillo.position;

            GameObject objeto = new GameObject(nombre);
            objeto.transform.position = Vector3.zero;
            Component enlace = objeto.AddComponent(tipoLink);
            tipoLink.GetProperty("startPoint")?.SetValue(enlace, puntoRampa);
            tipoLink.GetProperty("endPoint")?.SetValue(enlace, puntoPasillo);
            tipoLink.GetProperty("width")?.SetValue(enlace, 1.4f);
            tipoLink.GetProperty("bidirectional")?.SetValue(enlace, true);
            tipoLink.GetProperty("activated")?.SetValue(enlace, true);
            tipoLink.GetMethod("UpdateLink", Type.EmptyTypes)?.Invoke(enlace, null);
        }
    }

    static void AsegurarEnlacesCuartoPeinado(Transform edificio)
    {
        Type tipoLink = null;
        foreach (var ensamblado in AppDomain.CurrentDomain.GetAssemblies())
        {
            tipoLink = ensamblado.GetType("Unity.AI.Navigation.NavMeshLink");
            if (tipoLink != null) break;
        }
        if (tipoLink == null) return;

        CrearEnlaceCuarto(tipoLink, edificio, "NavMeshLink_CuartoPeinado_Aula", new Vector3(11.4f, 0f, -3f), new Vector3(12.6f, 0f, -3f));
        CrearEnlaceCuarto(tipoLink, edificio, "NavMeshLink_CuartoPeinado_Pasillo", new Vector3(9f, 0f, -0.55f), new Vector3(9f, 0f, 0.55f));
    }

    static void CrearEnlaceCuarto(Type tipoLink, Transform edificio, string nombre, Vector3 inicio, Vector3 final)
    {
        if (GameObject.Find(nombre) != null) return;
        if (NavMesh.SamplePosition(inicio, out NavMeshHit muestraInicio, 0.6f, NavMesh.AllAreas)) inicio = muestraInicio.position;
        if (NavMesh.SamplePosition(final, out NavMeshHit muestraFinal, 0.6f, NavMesh.AllAreas)) final = muestraFinal.position;

        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(edificio, true);
        Component enlace = objeto.AddComponent(tipoLink);
        tipoLink.GetProperty("startPoint")?.SetValue(enlace, inicio);
        tipoLink.GetProperty("endPoint")?.SetValue(enlace, final);
        tipoLink.GetProperty("width")?.SetValue(enlace, 1.6f);
        tipoLink.GetProperty("bidirectional")?.SetValue(enlace, true);
        tipoLink.GetProperty("activated")?.SetValue(enlace, true);
        tipoLink.GetMethod("UpdateLink", Type.EmptyTypes)?.Invoke(enlace, null);
    }

    public bool AyudarPersona()
    {
        if (jugador == null || personas == null) return false;
        PersonaEvacuando masCercana = null;
        float distanciaMenor = radioAyuda;
        foreach (PersonaEvacuando persona in personas)
        {
            if (persona == null || !persona.EsperaAyuda) continue;
            float distancia = Vector3.Distance(jugador.position, persona.transform.position);
            if (distancia < distanciaMenor)
            {
                distanciaMenor = distancia;
                masCercana = persona;
            }
        }
        return masCercana != null && masCercana.ComenzarGuia(jugador);
    }

    public int PersonasEsperando
    {
        get
        {
            int count = 0;
            if (personas != null) foreach (PersonaEvacuando persona in personas) if (persona != null && persona.EsperaAyuda) count++;
            return count;
        }
    }

    public int PersonasEvacuadas
    {
        get
        {
            int count = 0;
            if (personas != null) foreach (PersonaEvacuando persona in personas) if (persona != null && persona.Evacuo) count++;
            return count;
        }
    }

    public int NormalesEvacuados
    {
        get
        {
            int count = 0;
            if (personas != null) foreach (PersonaEvacuando persona in personas) if (persona != null && persona.Evacuo && persona.CategoriaPuntaje == PersonaEvacuando.CategoriaPuntajeNPC.Normal) count++;
            return count;
        }
    }

    public int RescatablesEvacuados
    {
        get
        {
            int count = 0;
            if (personas != null) foreach (PersonaEvacuando persona in personas) if (persona != null && (persona.Evacuo || persona.RescateConfirmado) && persona.CategoriaPuntaje == PersonaEvacuando.CategoriaPuntajeNPC.Rescatable) count++;
            return count;
        }
    }

    public int DecanosEvacuados
    {
        get
        {
            int count = 0;
            if (personas != null) foreach (PersonaEvacuando persona in personas) if (persona != null && (persona.Evacuo || persona.RescateConfirmado) && persona.CategoriaPuntaje == PersonaEvacuando.CategoriaPuntajeNPC.Decano) count++;
            return count;
        }
    }

    public int PuntajeFinal
    {
        get
        {
            int puntaje = 0;
            if (personas != null) foreach (PersonaEvacuando persona in personas) if (persona != null && (persona.Evacuo || persona.RescateConfirmado)) puntaje += persona.PuntosAlEvacuar;
            return puntaje;
        }
    }
}
