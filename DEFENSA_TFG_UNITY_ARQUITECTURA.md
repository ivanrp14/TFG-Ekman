# Defensa TFG - Proyecto Unity XR Ekman

## 1. Resumen del proyecto

Este proyecto es una aplicacion desarrollada en Unity para realizar un experimento de reconocimiento emocional en un entorno XR/VR. La idea principal es presentar imagenes con expresiones o estimulos emocionales, recoger la respuesta del participante, medir tiempos de reaccion y guardar datos asociados a la sesion.

El sistema no es solamente una escena visual. Tiene una arquitectura completa alrededor del experimento:

- Un menu principal que controla la secuencia de escenarios.
- Varias escenas experimentales con contextos distintos.
- Un flujo de sesion dividido en fases.
- Conexion con backend mediante API REST.
- Descarga y cache de imagenes.
- Cuestionarios dinamicos recibidos desde servidor.
- Registro de respuestas, tiempos, trayectoria de mano y datos faciales.
- Guardado local de seguridad si falla la subida.
- Exportacion final de datos para analisis.

La aplicacion esta pensada para que un mismo participante pase por varios escenarios y para que el sistema mantenga la trazabilidad de todo lo que ocurre durante la sesion.

## 2. Tecnologias y paquetes usados

El proyecto esta hecho con Unity `6000.4.1f1`.

Paquetes principales:

- Universal Render Pipeline, para renderizado moderno y configuracion grafica.
- XR Management, OpenXR, Android XR OpenXR y XR Core Utils, para soporte XR.
- XR Hands, para preparar integracion con seguimiento de manos.
- Input System, para entrada moderna.
- TextMesh Pro, para UI legible.
- Lean Transition, para animaciones de UI.
- UnityWebRequest, para comunicacion REST con backend.

Escenas incluidas en build:

1. `Assets/Scenes/MenuScene.unity`
2. `Assets/Scenes/UIScene.unity`
3. `Assets/Scenes/MuseumScene.unity`
4. `Assets/Scenes/ForestScene.unity`
5. `Assets/Scenes/DangerScene.unity`

## 3. Que tengo hecho en Unity

### Menu y secuencia del experimento

El proyecto incluye una escena de menu (`MenuScene`) controlada por `MainMenuController`.

Esta escena permite:

- Iniciar o continuar la secuencia experimental.
- Ver que escenario toca a continuacion.
- Bloquear escenas que todavia no deben ejecutarse.
- Reiniciar el progreso.
- Exportar los datos locales.

La secuencia se gestiona con `ExperimentSequenceProgress`, que guarda el avance en `PlayerPrefs`. El orden definido es:

1. `UIScene`, escenario `ui`.
2. `MuseumScene`, escenario `museu`.
3. `ForestScene`, escenario `relaxat`.
4. `DangerScene`, escenario `tensio`.

Esto permite que el participante mantenga el mismo codigo y que cada escena quede registrada como parte de una misma experiencia experimental.

### Escenas experimentales

Las escenas principales representan diferentes condiciones o contextos del experimento:

- `UIScene`: escena centrada en interfaz y flujo visual.
- `MuseumScene`: escenario de museo, asociado al escenario backend `museu`.
- `ForestScene`: escenario relajado o natural, asociado a `relaxat`.
- `DangerScene`: escenario de tension, asociado a `tensio`.

Cada escena usa la misma base logica: `SessionFlow`, servicios de API, paneles de UI, grabacion de resultados y configuracion propia mediante `AppConfig`.

### Configuracion por escenario

La configuracion se hace con `AppConfig`, un `ScriptableObject` con parametros como:

- URL base del backend.
- Token de Unity para autenticar peticiones.
- Tiempo maximo de peticion y reintentos.
- Modo VR.
- Si se salta el registro manual en VR.
- Ruta del cuestionario activo.
- Nombre del escenario.
- Tiempos del experimento.
- Intervalo de muestreo de mano.

Hay assets de configuracion en:

- `Assets/Data/SO/ui.asset`
- `Assets/Data/SO/museu.asset`
- `Assets/Data/SO/relaxat.asset`
- `Assets/Data/SO/tensio.asset`

En la defensa se puede explicar que esta decision evita hardcodear los valores en los scripts y permite cambiar el comportamiento por escena desde el Inspector de Unity.

## 4. Arquitectura general

La arquitectura esta organizada por capas. Cada capa tiene una responsabilidad concreta.

| Capa | Responsabilidad | Scripts principales |
| --- | --- | --- |
| Flujo principal | Orquestar la sesion experimental por fases | `SessionFlow`, `GameManager` |
| Configuracion | Parametros por escenario y tiempos | `AppConfig` |
| API | Comunicacion con backend REST | `ApiClient`, `ParticipantService`, `SessionService`, `QuestionnaireService`, `ImageService`, `ResultsService` |
| UI | Paneles, botones, progreso y feedback | `BriefingPanel`, `QuestionnairePanelUI`, `EmotionResponsePanel`, `FinalPanel`, `LoadingPanel`, `TimedButtonResponseGroup` |
| Datos | Modelos, resultados, backups y exportacion | `Models`, `TrialRecorder`, `LocalStorage`, `SessionDataExporter` |
| Tracking | Captura de mano y placeholder facial | `HandTrajectorySampler`, `FaceTrackingProvider` |
| VR/XR | Ayudas de interaccion, teleport y toggles XR | `HandTrackingManager`, `TeleportManager`, `XRFeatureToggleController` |
| Menu | Secuencia entre escenas | `MainMenuController`, `ExperimentSequenceProgress` |

Diagrama de componentes:

```mermaid
flowchart TD
    Menu[MenuScene / MainMenuController]
    Progress[ExperimentSequenceProgress / PlayerPrefs]
    Scene[Escena experimental]
    Flow[SessionFlow]
    Config[AppConfig]
    UI[Paneles UI]
    Services[Servicios API]
    Api[ApiClient]
    Backend[Backend REST]
    Images[ImageService / cache Texture2D]
    Tracking[HandTrajectorySampler / FaceTrackingProvider]
    Recorder[TrialRecorder]
    Storage[LocalStorage]
    Exporter[SessionDataExporter]

    Menu --> Progress
    Progress --> Scene
    Scene --> Flow
    Config --> Flow
    Flow --> UI
    Flow --> Services
    Services --> Api
    Api --> Backend
    Flow --> Images
    Images --> Api
    Flow --> Tracking
    Flow --> Recorder
    Recorder --> Storage
    Flow --> Storage
    Progress --> Exporter
    Storage --> Exporter
```

## 5. Flujo completo de una sesion

El flujo principal vive en `SessionFlow`. Funciona como una maquina de estados con fases.

Fases definidas:

- `Connection`
- `Registration`
- `Briefing`
- `SessionCreation`
- `Questionnaire`
- `Experiment`
- `Upload`
- `Final`
- `Error`

Flujo paso a paso:

1. Se carga una escena experimental.
2. `SessionFlow` se inicia automaticamente si `AutoStartOnPlay` esta activo.
3. Se muestra el briefing y se espera a que el participante este listo.
4. Se comprueba conexion con backend usando `/health` y `/health/db`.
5. Se registra el participante. En modo VR puede generarse automaticamente un codigo tipo `VR-fecha-secuencia`.
6. Se crea una sesion en backend con el participante y el escenario.
7. El backend devuelve el orden de imagenes que se van a mostrar.
8. `ImageService` precarga las imagenes y las guarda en cache.
9. Se carga la definicion del cuestionario activo.
10. El participante responde el cuestionario.
11. Se guarda una copia local del cuestionario y se envia al backend.
12. Empieza el experimento de imagenes.
13. En cada trial se muestra la imagen, se abre la ventana de respuesta y se mide el tiempo de reaccion.
14. Se capturan muestras de trayectoria de mano y datos faciales.
15. Se genera un `TrialResult`.
16. `TrialRecorder` guarda el resultado en memoria y tambien como backup local.
17. Al terminar todos los trials, se suben resultados en bloque.
18. Si falla la subida, se guarda un bulk local pendiente.
19. Se marca la sesion como completada.
20. Se muestra resumen final.
21. Si la escena forma parte de la secuencia, se marca como completada y se vuelve al menu.
22. Si todas las escenas estan completas, se exportan los datos.

Diagrama de secuencia simplificado:

```mermaid
sequenceDiagram
    participant Menu as MenuScene
    participant Flow as SessionFlow
    participant UI as Paneles UI
    participant API as ApiClient/Servicios
    participant Data as TrialRecorder/LocalStorage
    participant Backend as Backend

    Menu->>Flow: Carga escena experimental
    Flow->>UI: Muestra briefing
    UI-->>Flow: Participante listo
    Flow->>API: Health check
    API->>Backend: /health y /health/db
    Flow->>API: Crear participante
    Flow->>API: Crear sesion
    API->>Backend: /sessions
    Backend-->>API: Orden de imagenes
    Flow->>API: Descargar imagenes
    Flow->>UI: Cuestionario dinamico
    UI-->>Flow: Respuestas y tiempos
    Flow->>Data: Backup cuestionario
    Flow->>API: Enviar cuestionario
    loop Por cada imagen
        Flow->>UI: Mostrar imagen y botones
        UI-->>Flow: Emocion seleccionada
        Flow->>Data: Guardar TrialResult
    end
    Flow->>API: Subir resultados
    API->>Backend: /sessions/{id}/results
    Flow->>UI: Resumen final
```

## 6. Comunicacion con backend

La comunicacion esta encapsulada en la capa API.

`ApiClient` es la pieza base. Se encarga de:

- Construir URLs desde `BaseUrl`.
- Enviar cabecera `X-Unity-Token`.
- Enviar y recibir JSON.
- Descargar texturas.
- Hacer reintentos.
- Guardar trazas de ultima peticion y respuesta.
- Hacer logs de depuracion si esta activado.

Servicios concretos:

- `ScenarioOrderService`: resuelve el participante con `GET /scenario-orders/by-code/{codi}` usando el codigo asignado desde el dashboard.
- `SessionService`: crea sesiones con `POST /sessions` y actualiza estado con `PATCH /sessions/{sessionId}/status`.
- `QuestionnaireService`: obtiene formularios con `GET /forms/by-name/{name}?lang=ca` y envia respuestas a `POST /sessions/{sessionId}/form-response`.
- `ImageService`: descarga imagenes desde la URL recibida o rutas candidatas como `/images/{id}/file`.
- `ResultsService`: sube resultados en bloque con `POST /sessions/{sessionId}/results`.

Para defender esta parte, la frase clave es:

> La escena de Unity no conoce directamente los endpoints. `SessionFlow` pide acciones de alto nivel y los servicios traducen esas acciones a peticiones REST.

## 7. Modelo de datos

Los modelos estan centralizados en `Assets/Scripts/Data/Models.cs`.

Datos de participante:

- Codigo.
- Edad.
- Genero.
- Origen.
- Experiencia en VR.
- Horas de experiencia VR.

Datos de sesion:

- ID de sesion.
- Escenario.
- Orden de imagenes.

Datos del cuestionario:

- ID del cuestionario.
- Version.
- Comentario libre.
- Lista de respuestas.
- Cada respuesta guarda campo, valor, valor numerico, orden y tiempo de reaccion.

Datos de cada trial:

- ID de imagen.
- Orden.
- Emocion correcta.
- Emocion respondida.
- Tiempo de reaccion.
- Trayectoria de mano.
- Datos faciales.
- Booleano `correcta`.

Esto permite que el resultado final no sea solo acierto/error, sino un registro experimental mas rico con tiempos y señales asociadas.

## 8. Cuestionario dinamico

El cuestionario se renderiza mediante `QuestionnairePanelUI` y `QuestionnairePanel`.

Funcionamiento:

- Se intenta descargar una definicion desde backend.
- Si existe definicion, se construyen preguntas dinamicas.
- Si no hay definicion valida, se usa un cuestionario por defecto.
- Cada pregunta puede tener escala numerica o opciones.
- `TimedButtonResponseGroup` mide el tiempo entre la apertura de la ventana de respuesta y el click.
- Cada respuesta se convierte en `QuestionnaireAnswer`.

Este planteamiento hace que Unity no dependa de un cuestionario fijo. El backend puede cambiar preguntas, opciones y orden sin recompilar la aplicacion.

## 9. Presentacion de imagenes y recogida de respuestas

La parte experimental de imagenes se gestiona con `EmotionResponsePanel`.

Responsabilidades:

- Mostrar la imagen del trial en un `RawImage`, `Image` o material de pared.
- Mostrar progreso, por ejemplo "IMATGE 3 DE 10".
- Mostrar una barra de progreso.
- Retrasar la aparicion de botones en el primer trial si esta configurado.
- Activar los botones de respuesta.
- Normalizar emociones aunque vengan con variantes de texto.
- Medir tiempo de reaccion.
- Confirmar una unica respuesta por trial.

Emociones soportadas:

- `alegria`
- `tristesa`
- `ira`
- `fastig`
- `por`
- `neutre`
- `sorpresa`

El resultado se compara con la emocion correcta de la imagen para calcular si la respuesta fue acertada.

## 10. Tracking y datos adicionales

### Trayectoria de mano

`HandTrajectorySampler` toma muestras de la posicion de la mano durante cada trial.

Cada muestra guarda:

- `x`
- `y`
- `z`
- `t`, tiempo desde el inicio del trial en milisegundos.

El intervalo se configura en `AppConfig.HandSampleIntervalMs`, que actualmente por defecto es `100 ms`.

### Tracking facial

`FaceTrackingProvider` esta preparado como punto de integracion para tracking facial real. Ahora devuelve valores neutros o mock para:

- `AU6`
- `AU12`
- `AU1`

Esto es defendible como una arquitectura preparada para extenderse: el sistema ya contempla guardar metricas faciales por trial, aunque la conexion real con Meta face tracking quede como evolucion futura.

### Interaccion VR

`HandTrackingManager` gestiona dwell, es decir, cuanto tiempo se mantiene una interaccion sobre un objetivo, y tiene un punto para disparar haptica.

`TeleportManager` permite mover el XR Origin a un destino.

`XRFeatureToggleController` permite activar o desactivar movimiento, teleport y rayos de los controladores, lo que ayuda a adaptar cada escena a la condicion experimental.

## 11. Guardado local y tolerancia a fallos

Una parte importante de la arquitectura es que los datos no dependen exclusivamente de que el backend responda.

`LocalStorage` guarda backups en:

`Application.persistentDataPath/ekman-session-data`

Tipos de backup:

- `runtime_state.json`: estado de la sesion.
- `questionnaire_{sessionId}.json`: cuestionario respondido.
- `trial_{sessionId}_{orden}_{timestamp}.json`: resultado de cada trial.
- `bulk_{sessionId}_{timestamp}.json`: resultados en bloque si falla la subida.

`SessionDataExporter` puede exportar un JSON final con:

- Codigo de participante.
- Progreso por escena.
- Ruta del directorio de datos.
- Ficheros JSON locales incluidos.

En escritorio exporta preferentemente a `Downloads`. En Android usa `Application.persistentDataPath/exports`.

Para la defensa, este es un punto fuerte:

> Aunque falle la red o el backend, el experimento no pierde los datos. Primero se guarda localmente y despues se intenta subir.

## 12. Interfaz de usuario

La UI esta dividida en paneles reutilizables:

- `BriefingPanel`: pantalla inicial de instrucciones.
- `RegisterPanel`: registro manual de participante.
- `QuestionnairePanelUI`: cuestionario dinamico.
- `EmotionResponsePanel`: pantalla de imagen y respuesta emocional.
- `LoadingPanel`: feedback durante peticiones o cargas.
- `FinalPanel`: resumen, errores, retry y copia de identificadores.

Componentes visuales auxiliares:

- `StepperUI`: indica el paso actual.
- `ProgressBarUI`: muestra progreso animado.
- `SelectableOptionButton`: gestiona estado seleccionado/no seleccionado.
- `LeanUIPanelAnimator` y `LeanUIButtonAnimator`: dan feedback visual y animaciones.
- `ClipboardSmoothFollower`: permite que un panel tipo clipboard siga una mano o transform en VR.

`UIExperimentManager` puede construir y enlazar una UI completa en `UIScene`, con pantallas de instrucciones, autoevaluacion, emocion y final. Esto acelera la construccion de interfaces y mantiene coherencia visual.

## 13. Assets y escenarios

El proyecto incluye assets para construir los entornos:

- Modelos y prefabs de museo con cuadros.
- Assets de naturaleza para el escenario relajado.
- Assets de ciudad o entorno de tension.
- Prefabs de UI para registro, cuestionario, briefing, emocion y panel de mano.
- Imagenes/texturas de expresiones emocionales.
- Musica ambiental.

La parte importante para la defensa no es solo que existan entornos, sino que cada entorno esta conectado a un escenario logico distinto en backend mediante `AppConfig.Scenario`.

## 14. Por que la arquitectura es buena para un TFG

Puntos defendibles:

- Separacion de responsabilidades: flujo, UI, API, datos y tracking estan separados.
- Reutilizacion: el mismo `SessionFlow` sirve para varias escenas.
- Configuracion por assets: los escenarios se parametrizan desde `AppConfig`.
- Robustez: hay reintentos de API y backups locales.
- Trazabilidad: se guarda participante, sesion, escena, imagen, respuesta, tiempo y datos extra.
- Escalabilidad: se pueden anadir nuevas escenas creando otro `AppConfig` y registrandola en la secuencia.
- Adaptabilidad: el cuestionario puede venir del backend sin cambiar el codigo Unity.
- Preparacion XR: el proyecto usa paquetes XR y scripts de interaccion para mano, teleport y toggles.

## 15. Guion breve para explicar en la defensa

Una forma clara de contarlo oralmente:

> Mi proyecto en Unity implementa la parte inmersiva del experimento. No es una escena aislada, sino una aplicacion completa que controla el recorrido del participante, crea sesiones en backend, descarga los estimulos, presenta cuestionarios e imagenes, registra las respuestas y guarda los datos de forma segura.

> La arquitectura se basa en un orquestador principal, `SessionFlow`, que funciona como maquina de estados. Cada fase tiene una responsabilidad: conectar, registrar, crear sesion, mostrar cuestionario, ejecutar trials, subir resultados y cerrar la sesion.

> Para no mezclar responsabilidades, la comunicacion con backend esta separada en servicios. Unity solo pide crear participante, crear sesion, obtener cuestionario, descargar imagenes o subir resultados. Los detalles HTTP estan encapsulados en `ApiClient`.

> La UI tambien esta separada en paneles. Esto me permite reutilizar briefing, cuestionario, respuesta emocional, carga y resumen final en distintas escenas.

> Por ultimo, el sistema registra datos experimentales de cada imagen: emocion correcta, respuesta del usuario, tiempo de reaccion, trayectoria de mano y metricas faciales preparadas para integracion futura. Si la red falla, los datos se guardan localmente y se pueden exportar.

## 16. Posibles preguntas del tribunal

### Como se controla el orden de escenas?

Con `ExperimentSequenceProgress`. Guarda el progreso en `PlayerPrefs`, define el orden de escenas y solo permite lanzar la siguiente escena pendiente.

### Que pasa si falla el backend?

`ApiClient` hace reintentos. Si la subida de resultados falla, `SessionFlow` marca `uploadPending` y `LocalStorage` guarda un bulk local. Ademas, cada trial se guarda individualmente.

### Como se mide el tiempo de reaccion?

`TimedButtonResponseGroup` marca el inicio de la ventana de respuesta con `BeginResponseWindow`. Cuando el participante pulsa un boton, calcula la diferencia con `Time.realtimeSinceStartup` y la guarda en milisegundos.

### Como se decide si una respuesta es correcta?

Cada imagen tiene una emocion correcta (`image.emocio`). Al responder, se compara con la emocion seleccionada usando comparacion sin distinguir mayusculas/minusculas. El resultado se guarda en `TrialResult.correcta`.

### Por que usas `ScriptableObject` para configuracion?

Porque permite tener configuraciones por escenario editables desde Unity, sin recompilar codigo. Es una solucion limpia para parametros como endpoint, escenario, tiempos, modo VR y rutas de cuestionario.

### Que parte queda preparada para futuro?

El tracking facial real. `FaceTrackingProvider` ya define el punto de captura y devuelve un diccionario de metricas por trial, pero actualmente usa valores neutros hasta conectar el proveedor facial definitivo.

## 17. Archivos clave para ensenar

- `Assets/Scripts/Experiment/SessionFlow.cs`: flujo principal del experimento.
- `Assets/Scripts/Core/AppConfig.cs`: configuracion por escenario.
- `Assets/Scripts/Api/ApiClient.cs`: base de comunicacion REST.
- `Assets/Scripts/Api/*.cs`: servicios de backend.
- `Assets/Scripts/Data/Models.cs`: contratos de datos.
- `Assets/Scripts/Data/TrialRecorder.cs`: grabacion de resultados.
- `Assets/Scripts/Data/LocalStorage.cs`: backups locales.
- `Assets/Scripts/Data/SessionDataExporter.cs`: exportacion final.
- `Assets/Scripts/Data/ExperimentSequenceProgress.cs`: progreso entre escenas.
- `Assets/Scripts/UI/MainMenuController.cs`: menu principal.
- `Assets/Scripts/UI/QuestionnairePanel.cs`: modelo de cuestionario.
- `Assets/Scripts/UI/ViewPanels/QuestionnairePanelUI.cs`: UI dinamica de cuestionario.
- `Assets/Scripts/UI/EmotionResponsePanel.cs`: presentacion de imagenes y respuestas.
- `Assets/Scripts/UI/TimedButtonResponseGroup.cs`: captura de respuesta y tiempo.
- `Assets/Scripts/Tracking/HandTrajectorySampler.cs`: muestreo de mano.
- `Assets/Scripts/Tracking/FaceTrackingProvider.cs`: punto de extension para tracking facial.
- `Assets/Scripts/VR/*.cs`: helpers XR/VR.

## 18. Idea final para cerrar la defensa

La aportacion principal de la parte Unity es convertir un protocolo experimental en una aplicacion XR ejecutable, controlada y trazable. La arquitectura permite que las escenas sean entornos inmersivos, pero que la logica experimental sea comun, configurable y conectada al backend. Esto facilita repetir sesiones, comparar escenarios y conservar los datos incluso ante fallos de red.
