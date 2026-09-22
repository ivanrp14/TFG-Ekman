# TFG Ekman (Unity)

Cliente **Unity XR** del Trabajo Final de Grado: un experimento de reconocimiento emocional. La aplicación enseña estímulos, recoge la emoción que elige el participante, mide el tiempo de reacción y guarda trayectoria de mano y datos faciales.

El detalle de la defensa está en [DEFENSA_TFG_UNITY_ARQUITECTURA.md](DEFENSA_TFG_UNITY_ARQUITECTURA.md). El servidor, el dashboard y la base de datos están en el orquestador [tfg-vr-ekman](https://github.com/ivanrp14/tfg-vr-ekman) (repositorio privado).

## Flujo

1. Menú principal y registro del participante.
2. Secuencia de escenarios.
3. En cada ensayo: imagen, respuesta de emoción, tiempo de reacción.
4. Cuestionarios que llegan del servidor.
5. Envío de resultados. Si la subida falla, queda una copia local y se puede exportar la sesión.

## Escenas

| Escena | Uso |
| --- | --- |
| `Assets/Scenes/MenuScene.unity` | Menú |
| `Assets/Scenes/UIScene.unity` | UI del experimento |
| `Assets/Scenes/MuseumScene.unity` | Escenario museo |
| `Assets/Scenes/ForestScene.unity` | Escenario bosque |
| `Assets/Scenes/DangerScene.unity` | Escenario de tensión |

## Código propio

```
Assets/Scripts/
├── Api/          # clientes REST: sesión, imágenes, cuestionarios, resultados
├── Core/         # GameManager, configuración, textos
├── Data/         # modelos, progreso, grabación y export local
├── Experiment/   # flujo de sesión y buffer de resultados
├── Tracking/     # cara y trayectoria de la mano
├── UI/           # briefing, registro, emoción, cuestionario, cierre
└── VR/           # avatar, manos, teleport y toggles XR
```

## Stack

- Unity `6000.4.1f1`
- Universal Render Pipeline
- XR Management, OpenXR y XR Hands
- Input System y TextMesh Pro
- HTTP con `UnityWebRequest` hacia la API

## Cómo abrirlo

1. Instala Unity `6000.4.1f1` desde Unity Hub.
2. Añade esta carpeta como proyecto.
3. Abre `MenuScene` y revisa `AppConfig` (URL de la API y token) antes de Play.
4. El backend tiene que estar levantado para descargar imágenes, cuestionarios y subir resultados. Sin red, el cliente puede seguir guardando en local (`LocalStorage`, `SessionDataExporter`).
