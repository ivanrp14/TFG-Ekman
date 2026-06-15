using System;
using System.Globalization;
using UnityEngine;

namespace TfgVrEkman
{
    public enum AppLanguage
    {
        English = 0,
        Spanish = 1,
        Catalan = 2
    }

    public static class AppLocalization
    {
        private const string LanguageKey = "TfgVrEkman.Language";

        public static event Action LanguageChanged;

        public static AppLanguage CurrentLanguage
        {
            get
            {
                var stored = PlayerPrefs.GetInt(LanguageKey, (int)AppLanguage.Catalan);
                return Enum.IsDefined(typeof(AppLanguage), stored) ? (AppLanguage)stored : AppLanguage.Catalan;
            }
        }

        public static string CurrentLanguageCode
        {
            get { return LanguageCode(CurrentLanguage); }
        }

        public static void SetLanguage(AppLanguage language)
        {
            if (CurrentLanguage == language)
            {
                return;
            }

            PlayerPrefs.SetInt(LanguageKey, (int)language);
            PlayerPrefs.Save();
            LanguageChanged?.Invoke();
        }

        public static string LanguageCode(AppLanguage language)
        {
            switch (language)
            {
                case AppLanguage.English:
                    return "en";
                case AppLanguage.Spanish:
                    return "es";
                default:
                    return "ca";
            }
        }

        public static string T(string key)
        {
            switch (CurrentLanguage)
            {
                case AppLanguage.English:
                    return English(key);
                case AppLanguage.Spanish:
                    return Spanish(key);
                default:
                    return Catalan(key);
            }
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, T(key), args);
        }

        public static string LanguageLabel(AppLanguage language)
        {
            switch (language)
            {
                case AppLanguage.English:
                    return "English";
                case AppLanguage.Spanish:
                    return "Castellano";
                default:
                    return "Catal\u00e0";
            }
        }

        private static string English(string key)
        {
            switch (key)
            {
                case "menu.title": return "Experiment menu";
                case "menu.participant.pending": return "Participant: pending registration";
                case "menu.participant": return "Participant: {0}";
                case "menu.completed.no_export": return "Sequence completed. You can download the data.";
                case "menu.completed.export": return "Sequence completed. Last export: {0}";
                case "menu.next_scene": return "Next scene: {0}";
                case "sequence.next_scenario.title": return "Next scenario";
                case "sequence.next_scenario.message": return "Continue to {0}.";
                case "sequence.next_scenario.message_generic": return "Continue to the next scenario.";
                case "sequence.next_scenario.button": return "Continue";
                case "sequence.final_form.title": return "Final form";
                case "sequence.final_form.message": return "Return to the UI to answer the final form.";
                case "sequence.final_form.button": return "Open final form";
                case "menu.select_scene": return "Select a scene to start.";
                case "menu.scene.completed": return "{0}. {1} - completed";
                case "menu.scene.start": return "{0}. {1} - start";
                case "menu.scene.pending": return "{0}. {1} - pending";
                case "menu.continue": return "Continue sequence";
                case "menu.download": return "Download data";
                case "menu.reset": return "Reset progress";
                case "menu.exported": return "Data exported to: {0}";
                case "menu.code.placeholder": return "Participant code, e.g. 213-0";
                case "menu.code.validate": return "Validate code";
                case "menu.code.validating": return "Validating...";
                case "menu.code.validated": return "Code validated: {0}";
                case "menu.code.required": return "Enter and validate the participant code to start.";
                case "scene.ui": return "UI";
                case "scene.museum": return "Museum";
                case "scene.tension": return "Tension";
                case "scene.relaxed": return "Relaxed";
                case "loading.default": return "Loading...";
                case "loading.connecting": return "Connecting...";
                case "loading.order": return "Preparing scenario order...";
                case "loading.registering": return "Registering participant...";
                case "loading.session": return "Preparing session...";
                case "loading.images": return "Preloading images...";
                case "loading.questionnaire": return "Loading form...";
                case "loading.save_questionnaire": return "Saving form...";
                case "loading.upload": return "Uploading results...";
                case "loading.close_session": return "Closing session...";
                case "error.connection": return "Connection error";
                case "error.register": return "Error registering participant";
                case "error.order": return "Error preparing scenario order";
                case "error.session": return "Error creating session";
                case "error.images": return "Error preloading images";
                case "error.questionnaire_load": return "Error loading form";
                case "error.questionnaire_save": return "Error saving form";
                case "error.results_upload": return "Error uploading results";
                case "error.api_client_missing": return "ApiClient is not configured.";
                case "error.participant_service_missing": return "ParticipantService is not configured.";
                case "error.session_service_missing": return "SessionService is not configured.";
                case "error.questionnaire_service_missing": return "QuestionnaireService is not configured.";
                case "error.scenario_order_service_missing": return "ScenarioOrderService is not configured.";
                case "error.invalid_questionnaire_json": return "The questionnaire JSON response is not valid.";
                case "error.invalid_form_json": return "The form JSON response is not valid.";
                case "error.empty_form_name": return "The form name is empty.";
                case "error.empty_session_id": return "Error saving form: the session id is empty.";
                case "error.null_questionnaire_request": return "Error saving form: the request is null.";
                case "error.missing_form_metadata": return "Error saving form: the form metadata is missing.";
                case "error.missing_unity_token": return "Error saving form: the Unity token is missing.";
                case "error.empty_participant_code": return "Enter the participant code.";
                case "error.participant_unresolved": return "The participant code has not been validated in the menu.";
                case "error.http_unauthorized": return "Authentication failed. Check the Unity token.";
                case "error.http_not_found": return "The requested resource was not found.";
                case "error.http_conflict": return "The request conflicts with existing data.";
                case "error.http_validation": return "The request data is not valid.";
                case "error.http_server": return "Server error. Try again in a moment.";
                case "error.http_status": return "HTTP error {0}.";
                case "error.request_retries_failed": return "The request failed after retries: {0}";
                case "error.texture_retries_failed": return "The texture request failed after retries: {0}";
                case "question.progress": return "QUESTION {0} OF {1}";
                case "question.progress.default": return "QUESTION";
                case "question.text_placeholder": return "Write your answer";
                case "question.number_placeholder": return "Number";
                case "question.number_1": return "Number 1";
                case "question.number_2": return "Number 2";
                case "question.boolean.yes": return "Yes";
                case "question.boolean.no": return "No";
                case "question.continue": return "Continue";
                case "question.default.activation": return "Activation level";
                case "question.default.valence": return "Emotional valence";
                case "question.default.dominant_emotion": return "Dominant emotion right now";
                case "question.default.fatigue": return "Fatigue level";
                case "emotion.viewing_prompt": return "Look at the image and choose which emotion it conveys.";
                case "emotion.countdown_prompt": return "You can answer in {0} s.";
                case "emotion.response_prompt": return "Use the buttons below the image to answer.";
                case "emotion.progress": return "IMAGE {0} OF {1}";
                case "final.connection_error": return "Connection error";
                case "final.completed": return "Session completed";
                case "final.summary": return "{0}/{1} images identified{2}{3}";
                case "final.upload_pending": return ". Local upload pending.";
                case "final.done": return ".";
                case "final.participant_suffix": return " Participant code: {0}.";
                case "clipboard.empty": return "Nothing to copy for {0}.";
                case "clipboard.copied": return "Copied";
                case "clipboard.participant_code": return "participant code";
                case "clipboard.participant_id": return "participant id";
                case "clipboard.session_id": return "session id";
                case "clipboard.hide": return "Hide";
                case "ui.step.instructions": return "Instructions";
                case "ui.step.self": return "Self-assessment";
                case "ui.step.emotions": return "Emotions";
                case "ui.step.final": return "Final";
                case "ui.instructions.title": return "Instructions";
                case "ui.instructions.description": return "In this experiment you will answer a short set of questions about how you feel and identify emotions in face images.";
                case "ui.instructions.callout_title": return "Important";
                case "ui.instructions.callout_body": return "* There are no right or wrong answers.\n* Answer honestly.\n* There is no time limit.\n* Your answers are confidential.";
                case "ui.scenario_ready.title": return "Take a moment to settle in";
                case "ui.scenario_ready.description": return "Read the scene text and look around the environment before the first image appears.";
                case "ui.scenario_ready.callout_title": return "When you are ready";
                case "ui.scenario_ready.callout_body": return "Press Continue to start the countdown. Movement is paused while this panel is open.";
                case "ui.button.start": return "Start";
                case "ui.button.previous": return "Previous";
                case "ui.button.continue": return "Continue";
                case "ui.button.confirm": return "Confirm answer";
                case "ui.button.finish": return "Finish";
                case "ui.progress.image": return "IMAGE";
                case "ui.self.question": return "How active do you feel right now?";
                case "ui.self.subtitle": return "Choose the option that best represents how you feel at this moment.";
                case "ui.self.1": return "Very low";
                case "ui.self.2": return "Low";
                case "ui.self.3": return "Neither low nor high";
                case "ui.self.4": return "Active";
                case "ui.self.5": return "Very active";
                case "ui.emotion.question": return "Which emotion does this face express?";
                case "ui.emotion.subtitle": return "Choose the option that best describes what the person is feeling.";
                case "ui.emotion.joy": return "Joy";
                case "ui.emotion.sadness": return "Sadness";
                case "ui.emotion.anger": return "Anger";
                case "ui.emotion.fear": return "Fear";
                case "ui.emotion.neutral": return "Neutral";
                case "ui.emotion.disgust": return "Disgust";
                case "ui.emotion.surprise": return "Surprise";
                case "ui.face.pending": return "Loading image";
                case "ui.final.title": return "Thank you\nfor participating!";
                case "ui.final.subtitle": return "Your answers have been recorded correctly.";
                default: return key;
            }
        }

        private static string Spanish(string key)
        {
            switch (key)
            {
                case "menu.title": return "Men\u00fa del experimento";
                case "menu.participant.pending": return "Participante: pendiente de registro";
                case "menu.participant": return "Participante: {0}";
                case "menu.completed.no_export": return "Secuencia completada. Puedes descargar los datos.";
                case "menu.completed.export": return "Secuencia completada. \u00daltima exportaci\u00f3n: {0}";
                case "menu.next_scene": return "Siguiente escena: {0}";
                case "sequence.next_scenario.title": return "Siguiente escenario";
                case "sequence.next_scenario.message": return "Contin\u00faa con {0}.";
                case "sequence.next_scenario.message_generic": return "Contin\u00faa con el siguiente escenario.";
                case "sequence.next_scenario.button": return "Continuar";
                case "sequence.final_form.title": return "Formulario final";
                case "sequence.final_form.message": return "Vuelve a la UI para responder el formulario final.";
                case "sequence.final_form.button": return "Abrir formulario final";
                case "menu.select_scene": return "Selecciona una escena para empezar.";
                case "menu.scene.completed": return "{0}. {1} - completada";
                case "menu.scene.start": return "{0}. {1} - empezar";
                case "menu.scene.pending": return "{0}. {1} - pendiente";
                case "menu.continue": return "Continuar secuencia";
                case "menu.download": return "Descargar datos";
                case "menu.reset": return "Reiniciar progreso";
                case "menu.exported": return "Datos exportados a: {0}";
                case "menu.code.placeholder": return "C\u00f3digo del participante, ej. 213-0";
                case "menu.code.validate": return "Validar c\u00f3digo";
                case "menu.code.validating": return "Validando...";
                case "menu.code.validated": return "C\u00f3digo validado: {0}";
                case "menu.code.required": return "Introduce y valida el c\u00f3digo del participante para empezar.";
                case "scene.ui": return "UI";
                case "scene.museum": return "Museo";
                case "scene.tension": return "Tensi\u00f3n";
                case "scene.relaxed": return "Relajado";
                case "loading.default": return "Cargando...";
                case "loading.connecting": return "Conectando...";
                case "loading.order": return "Preparando orden de escenarios...";
                case "loading.registering": return "Registrando participante...";
                case "loading.session": return "Preparando sesi\u00f3n...";
                case "loading.images": return "Precargando im\u00e1genes...";
                case "loading.questionnaire": return "Cargando formulario...";
                case "loading.save_questionnaire": return "Guardando formulario...";
                case "loading.upload": return "Subiendo resultados...";
                case "loading.close_session": return "Cerrando sesi\u00f3n...";
                case "error.connection": return "Error de conexi\u00f3n";
                case "error.register": return "Error al registrar el participante";
                case "error.order": return "Error al preparar el orden de escenarios";
                case "error.session": return "Error al crear la sesi\u00f3n";
                case "error.images": return "Error al precargar las im\u00e1genes";
                case "error.questionnaire_load": return "Error al cargar el formulario";
                case "error.questionnaire_save": return "Error al guardar el formulario";
                case "error.results_upload": return "Error al subir los resultados";
                case "error.api_client_missing": return "ApiClient no est\u00e1 configurado.";
                case "error.participant_service_missing": return "ParticipantService no est\u00e1 configurado.";
                case "error.session_service_missing": return "SessionService no est\u00e1 configurado.";
                case "error.questionnaire_service_missing": return "QuestionnaireService no est\u00e1 configurado.";
                case "error.scenario_order_service_missing": return "ScenarioOrderService no est\u00e1 configurado.";
                case "error.invalid_questionnaire_json": return "La respuesta JSON del cuestionario no es v\u00e1lida.";
                case "error.invalid_form_json": return "La respuesta JSON del formulario no es v\u00e1lida.";
                case "error.empty_form_name": return "El nombre del formulario est\u00e1 vac\u00edo.";
                case "error.empty_session_id": return "Error al guardar el formulario: el id de sesi\u00f3n est\u00e1 vac\u00edo.";
                case "error.null_questionnaire_request": return "Error al guardar el formulario: la petici\u00f3n es nula.";
                case "error.missing_form_metadata": return "Error al guardar el formulario: faltan los metadatos del formulario.";
                case "error.missing_unity_token": return "Error al guardar el formulario: falta el token de Unity.";
                case "error.empty_participant_code": return "Introduce el c\u00f3digo del participante.";
                case "error.participant_unresolved": return "El c\u00f3digo del participante no se ha validado en el men\u00fa.";
                case "error.http_unauthorized": return "Error de autenticaci\u00f3n. Comprueba el token de Unity.";
                case "error.http_not_found": return "No se ha encontrado el recurso solicitado.";
                case "error.http_conflict": return "La petici\u00f3n entra en conflicto con datos existentes.";
                case "error.http_validation": return "Los datos de la petici\u00f3n no son v\u00e1lidos.";
                case "error.http_server": return "Error del servidor. Vuelve a intentarlo en un momento.";
                case "error.http_status": return "Error HTTP {0}.";
                case "error.request_retries_failed": return "La petici\u00f3n ha fallado despu\u00e9s de los reintentos: {0}";
                case "error.texture_retries_failed": return "La petici\u00f3n de textura ha fallado despu\u00e9s de los reintentos: {0}";
                case "question.progress": return "PREGUNTA {0} DE {1}";
                case "question.progress.default": return "PREGUNTA";
                case "question.text_placeholder": return "Escribe tu respuesta";
                case "question.number_placeholder": return "N\u00famero";
                case "question.number_1": return "N\u00famero 1";
                case "question.number_2": return "N\u00famero 2";
                case "question.boolean.yes": return "S\u00ed";
                case "question.boolean.no": return "No";
                case "question.continue": return "Continuar";
                case "question.default.activation": return "Nivel de activaci\u00f3n";
                case "question.default.valence": return "Valencia emocional";
                case "question.default.dominant_emotion": return "Emoci\u00f3n dominante ahora mismo";
                case "question.default.fatigue": return "Nivel de cansancio";
                case "emotion.viewing_prompt": return "Mira la imagen y elige qu\u00e9 emoci\u00f3n te transmite.";
                case "emotion.countdown_prompt": return "Podr\u00e1s responder en {0} s.";
                case "emotion.response_prompt": return "Usa los botones debajo de la imagen para responder.";
                case "emotion.progress": return "IMAGEN {0} DE {1}";
                case "final.connection_error": return "Error de conexi\u00f3n";
                case "final.completed": return "Sesi\u00f3n completada";
                case "final.summary": return "{0}/{1} im\u00e1genes identificadas{2}{3}";
                case "final.upload_pending": return ". Subida local pendiente.";
                case "final.done": return ".";
                case "final.participant_suffix": return " C\u00f3digo del participante: {0}.";
                case "clipboard.empty": return "No hay nada que copiar para {0}.";
                case "clipboard.copied": return "Copiado";
                case "clipboard.participant_code": return "c\u00f3digo del participante";
                case "clipboard.participant_id": return "id del participante";
                case "clipboard.session_id": return "id de la sesi\u00f3n";
                case "clipboard.hide": return "Ocultar";
                case "ui.step.instructions": return "Instrucciones";
                case "ui.step.self": return "Autoevaluaci\u00f3n";
                case "ui.step.emotions": return "Emociones";
                case "ui.step.final": return "Final";
                case "ui.instructions.title": return "Instrucciones";
                case "ui.instructions.description": return "En este experimento responder\u00e1s una serie breve de preguntas sobre c\u00f3mo te sientes e identificar\u00e1s emociones en distintas im\u00e1genes de rostros.";
                case "ui.instructions.callout_title": return "Importante";
                case "ui.instructions.callout_body": return "* No hay respuestas correctas o incorrectas.\n* Responde con sinceridad.\n* No hay l\u00edmite de tiempo.\n* Tus respuestas son confidenciales.";
                case "ui.scenario_ready.title": return "T\u00f3mate un momento para situarte";
                case "ui.scenario_ready.description": return "Lee el texto del escenario y observa el ambiente antes de que aparezca la primera imagen.";
                case "ui.scenario_ready.callout_title": return "Cuando est\u00e9s listo";
                case "ui.scenario_ready.callout_body": return "Pulsa Continuar para empezar la cuenta atr\u00e1s. El movimiento queda pausado mientras este panel est\u00e1 abierto.";
                case "ui.button.start": return "Empezar";
                case "ui.button.previous": return "Anterior";
                case "ui.button.continue": return "Continuar";
                case "ui.button.confirm": return "Confirmar respuesta";
                case "ui.button.finish": return "Finalizar";
                case "ui.progress.image": return "IMAGEN";
                case "ui.self.question": return "\u00bfC\u00f3mo de activo te sientes ahora mismo?";
                case "ui.self.subtitle": return "Elige la opci\u00f3n que mejor represente c\u00f3mo te sientes en este momento.";
                case "ui.self.1": return "Muy poco activo";
                case "ui.self.2": return "Poco activo";
                case "ui.self.3": return "Ni poco ni mucho";
                case "ui.self.4": return "Activo";
                case "ui.self.5": return "Muy activo";
                case "ui.emotion.question": return "\u00bfQu\u00e9 emoci\u00f3n expresa este rostro?";
                case "ui.emotion.subtitle": return "Elige la opci\u00f3n que mejor describa lo que est\u00e1 sintiendo la persona.";
                case "ui.emotion.joy": return "Alegr\u00eda";
                case "ui.emotion.sadness": return "Tristeza";
                case "ui.emotion.anger": return "Enfado";
                case "ui.emotion.fear": return "Miedo";
                case "ui.emotion.neutral": return "Neutral";
                case "ui.emotion.disgust": return "Asco";
                case "ui.emotion.surprise": return "Sorpresa";
                case "ui.face.pending": return "Cargando imagen";
                case "ui.final.title": return "\u00a1Muchas gracias\npor participar!";
                case "ui.final.subtitle": return "Tus respuestas se han registrado correctamente.";
                default: return key;
            }
        }

        private static string Catalan(string key)
        {
            switch (key)
            {
                case "menu.title": return "Men\u00fa de l'experiment";
                case "menu.participant.pending": return "Participant: pendent de registre";
                case "menu.participant": return "Participant: {0}";
                case "menu.completed.no_export": return "Seq\u00fc\u00e8ncia completada. Pots descarregar les dades.";
                case "menu.completed.export": return "Seq\u00fc\u00e8ncia completada. \u00daltima exportaci\u00f3: {0}";
                case "menu.next_scene": return "Seg\u00fcent escena: {0}";
                case "sequence.next_scenario.title": return "Seg\u00fcent escenari";
                case "sequence.next_scenario.message": return "Continua amb {0}.";
                case "sequence.next_scenario.message_generic": return "Continua amb el seg\u00fcent escenari.";
                case "sequence.next_scenario.button": return "Continuar";
                case "sequence.final_form.title": return "Formulari final";
                case "sequence.final_form.message": return "Torna a la UI per respondre el formulari final.";
                case "sequence.final_form.button": return "Obrir formulari final";
                case "menu.select_scene": return "Selecciona una escena per comen\u00e7ar.";
                case "menu.scene.completed": return "{0}. {1} - completat";
                case "menu.scene.start": return "{0}. {1} - comen\u00e7ar";
                case "menu.scene.pending": return "{0}. {1} - pendent";
                case "menu.continue": return "Continuar seq\u00fc\u00e8ncia";
                case "menu.download": return "Descarregar dades";
                case "menu.reset": return "Reiniciar progr\u00e9s";
                case "menu.exported": return "Dades exportades a: {0}";
                case "menu.code.placeholder": return "Codi del participant, ex. 213-0";
                case "menu.code.validate": return "Validar codi";
                case "menu.code.validating": return "Validant...";
                case "menu.code.validated": return "Codi validat: {0}";
                case "menu.code.required": return "Introdueix i valida el codi del participant per comen\u00e7ar.";
                case "scene.ui": return "UI";
                case "scene.museum": return "Museu";
                case "scene.tension": return "Tensi\u00f3";
                case "scene.relaxed": return "Relaxat";
                case "loading.default": return "Carregant...";
                case "loading.connecting": return "Connectant...";
                case "loading.order": return "Preparant ordre d'escenaris...";
                case "loading.registering": return "Registrant participant...";
                case "loading.session": return "Preparant sessi\u00f3...";
                case "loading.images": return "Precarregant imatges...";
                case "loading.questionnaire": return "Carregant formulari...";
                case "loading.save_questionnaire": return "Desant formulari...";
                case "loading.upload": return "Pujant resultats...";
                case "loading.close_session": return "Tancant sessi\u00f3...";
                case "error.connection": return "Error de connexi\u00f3";
                case "error.register": return "Error en registrar el participant";
                case "error.order": return "Error en preparar l'ordre d'escenaris";
                case "error.session": return "Error en crear la sessi\u00f3";
                case "error.images": return "Error en precarregar les imatges";
                case "error.questionnaire_load": return "Error en carregar el formulari";
                case "error.questionnaire_save": return "Error en desar el formulari";
                case "error.results_upload": return "Error en pujar els resultats";
                case "error.api_client_missing": return "ApiClient no est\u00e0 configurat.";
                case "error.participant_service_missing": return "ParticipantService no est\u00e0 configurat.";
                case "error.session_service_missing": return "SessionService no est\u00e0 configurat.";
                case "error.questionnaire_service_missing": return "QuestionnaireService no est\u00e0 configurat.";
                case "error.scenario_order_service_missing": return "ScenarioOrderService no est\u00e0 configurat.";
                case "error.invalid_questionnaire_json": return "La resposta JSON del q\u00fcestionari no \u00e9s v\u00e0lida.";
                case "error.invalid_form_json": return "La resposta JSON del formulari no \u00e9s v\u00e0lida.";
                case "error.empty_form_name": return "El nom del formulari \u00e9s buit.";
                case "error.empty_session_id": return "Error en desar el formulari: l'id de sessi\u00f3 \u00e9s buit.";
                case "error.null_questionnaire_request": return "Error en desar el formulari: la petici\u00f3 \u00e9s nul\u00b7la.";
                case "error.missing_form_metadata": return "Error en desar el formulari: falten les metadades del formulari.";
                case "error.missing_unity_token": return "Error en desar el formulari: falta el token de Unity.";
                case "error.empty_participant_code": return "Introdueix el codi del participant.";
                case "error.participant_unresolved": return "El codi del participant no s'ha validat al men\u00fa.";
                case "error.http_unauthorized": return "Error d'autenticaci\u00f3. Comprova el token de Unity.";
                case "error.http_not_found": return "No s'ha trobat el recurs sol\u00b7licitat.";
                case "error.http_conflict": return "La petici\u00f3 entra en conflicte amb dades existents.";
                case "error.http_validation": return "Les dades de la petici\u00f3 no s\u00f3n v\u00e0lides.";
                case "error.http_server": return "Error del servidor. Torna-ho a provar d'aqu\u00ed a un moment.";
                case "error.http_status": return "Error HTTP {0}.";
                case "error.request_retries_failed": return "La petici\u00f3 ha fallat despr\u00e9s dels reintents: {0}";
                case "error.texture_retries_failed": return "La petici\u00f3 de textura ha fallat despr\u00e9s dels reintents: {0}";
                case "question.progress": return "PREGUNTA {0} DE {1}";
                case "question.progress.default": return "PREGUNTA";
                case "question.text_placeholder": return "Escriu la resposta";
                case "question.number_placeholder": return "N\u00famero";
                case "question.number_1": return "N\u00famero 1";
                case "question.number_2": return "N\u00famero 2";
                case "question.boolean.yes": return "S\u00ed";
                case "question.boolean.no": return "No";
                case "question.continue": return "Continuar";
                case "question.default.activation": return "Nivell d'activaci\u00f3";
                case "question.default.valence": return "Val\u00e8ncia emocional";
                case "question.default.dominant_emotion": return "Emoci\u00f3 dominant ara mateix";
                case "question.default.fatigue": return "Nivell de cansament";
                case "emotion.viewing_prompt": return "Mira la imatge i tria quina emoci\u00f3 et transmet.";
                case "emotion.countdown_prompt": return "Podr\u00e0s respondre en {0} s.";
                case "emotion.response_prompt": return "Fes servir els botons de sota la imatge per respondre.";
                case "emotion.progress": return "IMATGE {0} DE {1}";
                case "final.connection_error": return "Error de connexi\u00f3";
                case "final.completed": return "Sessi\u00f3 completada";
                case "final.summary": return "{0}/{1} imatges identificades{2}{3}";
                case "final.upload_pending": return ". Pujada local pendent.";
                case "final.done": return ".";
                case "final.participant_suffix": return " Codi del participant: {0}.";
                case "clipboard.empty": return "No hi ha res per copiar per a {0}.";
                case "clipboard.copied": return "Copiat";
                case "clipboard.participant_code": return "codi del participant";
                case "clipboard.participant_id": return "id del participant";
                case "clipboard.session_id": return "id de la sessi\u00f3";
                case "clipboard.hide": return "Amagar";
                case "ui.step.instructions": return "Instruccions";
                case "ui.step.self": return "Autoavaluaci\u00f3";
                case "ui.step.emotions": return "Emocions";
                case "ui.step.final": return "Final";
                case "ui.instructions.title": return "Instruccions";
                case "ui.instructions.description": return "En aquest experiment respondreu una s\u00e8rie de preguntes breus sobre com us sentiu i haureu d'identificar emocions en diferents imatges de rostres.";
                case "ui.instructions.callout_title": return "Important";
                case "ui.instructions.callout_body": return "* No hi ha respostes correctes o incorrectes.\n* Responeu amb sinceritat.\n* No hi ha l\u00edmit de temps.\n* Les vostres respostes s\u00f3n confidencials.";
                case "ui.scenario_ready.title": return "Pren-te un moment per situar-te";
                case "ui.scenario_ready.description": return "Llegeix el text de l'escenari i observa l'ambient abans que aparegui la primera imatge.";
                case "ui.scenario_ready.callout_title": return "Quan estiguis a punt";
                case "ui.scenario_ready.callout_body": return "Prem Continuar per comen\u00e7ar el compte enrere. El moviment queda pausat mentre aquest panell \u00e9s obert.";
                case "ui.button.start": return "Comen\u00e7ar";
                case "ui.button.previous": return "Anterior";
                case "ui.button.continue": return "Continuar";
                case "ui.button.confirm": return "Confirmar resposta";
                case "ui.button.finish": return "Finalitzar";
                case "ui.progress.image": return "IMATGE";
                case "ui.self.question": return "Com d'actiu et sents ara mateix?";
                case "ui.self.subtitle": return "Tria l'opci\u00f3 que millor representi com et sents en aquest moment.";
                case "ui.self.1": return "Molt poc actiu";
                case "ui.self.2": return "Poc actiu";
                case "ui.self.3": return "Ni poc ni molt";
                case "ui.self.4": return "Actiu";
                case "ui.self.5": return "Molt actiu";
                case "ui.emotion.question": return "Quina emoci\u00f3 expressa aquest rostre?";
                case "ui.emotion.subtitle": return "Tria l'opci\u00f3 que millor descrigui el que est\u00e0 sentint la persona.";
                case "ui.emotion.joy": return "Alegria";
                case "ui.emotion.sadness": return "Tristesa";
                case "ui.emotion.anger": return "Enuig";
                case "ui.emotion.fear": return "Por";
                case "ui.emotion.neutral": return "Neutre";
                case "ui.emotion.disgust": return "F\u00e0stic";
                case "ui.emotion.surprise": return "Sorpresa";
                case "ui.face.pending": return "Carregant imatge";
                case "ui.final.title": return "Moltes gr\u00e0cies\nper participar!";
                case "ui.final.subtitle": return "Les teves respostes s'han registrat correctament.";
                default: return key;
            }
        }
    }
}
