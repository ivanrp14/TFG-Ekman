# TFG Ekman (Unity)

The **Unity XR** client for the bachelor's thesis: an emotion-recognition experiment. The app shows stimuli, records the emotion the participant picks, measures reaction time, and stores hand trajectory and face data.

The defense write-up is in [DEFENSA_TFG_UNITY_ARQUITECTURA.md](DEFENSA_TFG_UNITY_ARQUITECTURA.md) (Spanish). The server, dashboard, and database are in the orchestrator [tfg-vr-ekman](https://github.com/ivanrp14/tfg-vr-ekman) (private repository).

## Flow

1. Main menu and participant registration.
2. Scenario sequence.
3. On each trial: image, emotion response, reaction time.
4. Questionnaires delivered by the server.
5. Result upload. If the upload fails, a local copy is kept and the session can be exported.

## Scenes

| Scene | Use |
| --- | --- |
| `Assets/Scenes/MenuScene.unity` | Menu |
| `Assets/Scenes/UIScene.unity` | Experiment UI |
| `Assets/Scenes/MuseumScene.unity` | Museum scenario |
| `Assets/Scenes/ForestScene.unity` | Forest scenario |
| `Assets/Scenes/DangerScene.unity` | Tension scenario |

## Custom code

```
Assets/Scripts/
├── Api/          # REST clients: session, images, questionnaires, results
├── Core/         # GameManager, configuration, copy
├── Data/         # models, progress, recording, and local export
├── Experiment/   # session flow and result buffer
├── Tracking/     # face and hand trajectory
├── UI/           # briefing, registration, emotion, questionnaire, closing
└── VR/           # avatar, hands, teleport, and XR toggles
```

## Stack

- Unity `6000.4.1f1`
- Universal Render Pipeline
- XR Management, OpenXR, and XR Hands
- Input System and TextMesh Pro
- HTTP via `UnityWebRequest` to the API

## How to open it

1. Install Unity `6000.4.1f1` from Unity Hub.
2. Add this folder as a project.
3. Open `MenuScene` and review `AppConfig` (API URL and token) before pressing Play.
4. The backend has to be running to download images and questionnaires and to upload results. Without a network, the client can still save locally (`LocalStorage`, `SessionDataExporter`).
