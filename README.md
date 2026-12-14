# Edificio-Ficct

## Simulacro de evacuación FICCT

Proyecto de Unity para recorrer un edificio universitario y practicar una evacuación durante un incendio. Incluye aulas y laboratorio, navegación de NPC, alarma, propagación de fuego y humo, rescates y un punto de encuentro.

## Requisitos

- Unity Editor **6000.4.9f1**.
- El proyecto usa Universal Render Pipeline, Input System y AI Navigation. La dependencia `com.unity.pipeline` está incluida en `Packages/com.unity.pipeline`.

## Abrir y jugar

1. En Unity Hub, selecciona **Add/Open project** y elige la carpeta raíz de este repositorio.
2. Ábrelo con Unity 6000.4.9f1 y espera a que Unity resuelva los paquetes e importe los recursos.
3. Abre `Assets/Scenes/Escenario.unity` si no se abrió automáticamente.
4. Pulsa **Play**.

## Controles

- **WASD**: moverse; **ratón**: mirar; **Shift**: correr.
- **E**: interactuar con una puerta o recoger el extintor cuando se mira hacia él.
- **F** o el botón de alarma: iniciar la alarma de incendio.
- **G**: ordenar a las personas que esperan que sigan al jugador.
- **H**: ayudar a una persona que necesita rescate.
- **Esc**: abrir o cerrar el menú de pausa; desde allí se puede salir del juego.

El objetivo es evacuar a las personas y llegar con ellas al patio, marcado como punto de encuentro. El juego muestra el resultado y el puntaje al completar la evacuación.

## Links

- [Descargar el juego para Windows (.exe)](https://drive.google.com/file/d/1DbFrQDn5Uf8UHJUFAYOMB1W8NLXtGPxL/view?usp=sharing)
- [Ver el video de prueba](https://drive.google.com/file/d/1ZVujRP_teD67P94FnLS0KUrchnYvZkM7/view?usp=sharing)

Para ejecutar el juego, conserva juntos el `.exe`, la carpeta `_Data` y los archivos `.dll` incluidos en la build.

## Estructura principal

- Escena: `Assets/Scenes/Escenario.unity`
- Scripts de evacuación, NPC, fuego y salud: `Assets/Scripts/Emergencia/`
- Control del jugador: `Assets/Scripts/ControladorPrimeraPersona.cs`
- Puertas: `Assets/Scripts/PuertaFICCT.cs`
- Dependencias del proyecto: `Packages/manifest.json` y `Packages/packages-lock.json`

La compilación de Windows no se incluye en el repositorio. Para generar un ejecutable, usa **File > Build Profiles** en Unity y conserva completa la carpeta de salida.
