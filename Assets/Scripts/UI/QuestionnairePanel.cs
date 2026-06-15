using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TfgVrEkman;
using UnityEngine;

namespace TfgVrEkman.UI
{
    public sealed class QuestionnairePanel : MonoBehaviour
    {
        public const int MinScaleValue = 1;
        public const int MaxScaleValue = 5;

        [SerializeField] private string freeNotes = string.Empty;

        private bool _confirmed;
        private QuestionnaireFormMetadata _formMetadata;
        private readonly List<QuestionnaireAnswer> _answers = new List<QuestionnaireAnswer>();

        public bool HasConfirmed
        {
            get { return _confirmed; }
        }

        public string FreeNotes
        {
            get { return freeNotes; }
        }

        public string QuestionnaireId
        {
            get { return _formMetadata != null ? _formMetadata.definition_id : string.Empty; }
        }

        public string QuestionnaireVersion
        {
            get { return _formMetadata != null ? _formMetadata.version : string.Empty; }
        }

        public void ResetConfirmation()
        {
            _confirmed = false;
        }

        public void ResetAnswers()
        {
            _answers.Clear();
        }

        public void Confirm()
        {
            _confirmed = true;
        }

        public QuestionnaireRequest ConsumeSubmission()
        {
            _confirmed = false;
            return BuildRequest();
        }

        public QuestionnaireRequest BuildRequest()
        {
            return new QuestionnaireRequest
            {
                _form = _formMetadata,
                comment = freeNotes ?? string.Empty,
                answers = new List<QuestionnaireAnswer>(_answers)
            };
        }

        public void SetQuestionnaireMetadata(QuestionnaireDefinitionResponse definition)
        {
            _formMetadata = definition != null
                ? new QuestionnaireFormMetadata
                {
                    definition_id = definition.DefinitionId ?? string.Empty,
                    name = definition.name ?? string.Empty,
                    title = definition.DisplayTitle ?? string.Empty,
                    version = definition.version ?? string.Empty,
                    lang = definition.lang ?? string.Empty,
                    moment = definition.moment ?? string.Empty
                }
                : null;
        }

        public void RecordAnswer(QuestionnaireAnswer answer)
        {
            if (answer == null)
            {
                return;
            }

            if (answer.response_time_ms <= 0 && answer.reaction_time_ms > 0)
            {
                answer.response_time_ms = answer.reaction_time_ms;
            }
            else if (answer.reaction_time_ms <= 0 && answer.response_time_ms > 0)
            {
                answer.reaction_time_ms = answer.response_time_ms;
            }

            _answers.Add(answer);
        }

        public void SetFreeNotes(string value)
        {
            freeNotes = value ?? string.Empty;
        }
    }

    [Serializable]
    public sealed class QuestionnaireQuestionStep
    {
        public string questionId;
        public string field;
        public string type = "word_list";
        public string prompt;
        public bool required;
        public int order;
        public bool hasMin;
        public bool hasMax;
        public float min;
        public float max;
        public string minLabel;
        public string maxLabel;
        public string visibleIfField;
        public bool visibleIfEquals;
        public string[] labels = Array.Empty<string>();
        public string[] values = Array.Empty<string>();
        public int[] numericValues = Array.Empty<int>();
    }

    public static class QuestionnaireStepBuilder
    {
        public static QuestionnaireQuestionStep[] BuildSteps(QuestionnaireDefinitionResponse definition, int defaultScaleMin, int defaultScaleMax)
        {
            if (definition == null || definition.ResolvedQuestions.Length == 0)
            {
                if (definition == null || definition.ResolvedFields.Length == 0)
                {
                    return BuildDefaultSteps(defaultScaleMin, defaultScaleMax);
                }
            }

            if (definition.ResolvedFields.Length > 0)
            {
                var fields = ResolveOrderedFields(definition.ResolvedFields);
                var fieldSteps = new QuestionnaireQuestionStep[fields.Length];

                for (var i = 0; i < fields.Length; i++)
                {
                    fieldSteps[i] = BuildFieldStep(fields[i], i);
                }

                return fieldSteps.Length > 0 ? fieldSteps : BuildDefaultSteps(defaultScaleMin, defaultScaleMax);
            }

            var questions = ResolveOrderedQuestions(definition.ResolvedQuestions);
            var steps = new QuestionnaireQuestionStep[questions.Length];

            for (var i = 0; i < questions.Length; i++)
            {
                steps[i] = BuildStep(questions[i], i, defaultScaleMin, defaultScaleMax);
            }

            return steps.Length > 0 ? steps : BuildDefaultSteps(defaultScaleMin, defaultScaleMax);
        }

        public static QuestionnaireQuestionStep[] BuildDefaultSteps(int defaultScaleMin, int defaultScaleMax)
        {
            return new[]
            {
                CreateScaleStep("activacio", AppLocalization.T("question.default.activation"), defaultScaleMin, defaultScaleMax),
                CreateScaleStep("valencia", AppLocalization.T("question.default.valence"), defaultScaleMin, defaultScaleMax),
                CreateOptionStep(
                    "emotion_dominant",
                    AppLocalization.T("question.default.dominant_emotion"),
                    new[]
                    {
                        AppLocalization.T("ui.emotion.neutral"),
                        AppLocalization.T("ui.emotion.joy"),
                        AppLocalization.T("ui.emotion.sadness"),
                        AppLocalization.T("ui.emotion.anger"),
                        AppLocalization.T("ui.emotion.disgust"),
                        AppLocalization.T("ui.emotion.fear")
                    },
                    new[] { "neutral", "joy", "sadness", "anger", "disgust", "fear" }),
                CreateScaleStep("cansament", AppLocalization.T("question.default.fatigue"), defaultScaleMin, defaultScaleMax)
            };
        }

        public static int GetMaxOptionCount(QuestionnaireQuestionStep[] steps)
        {
            var max = 0;
            if (steps == null)
            {
                return max;
            }

            for (var i = 0; i < steps.Length; i++)
            {
                var step = steps[i];
                if (step == null)
                {
                    continue;
                }

                max = Mathf.Max(max, step.labels != null ? step.labels.Length : 0);
                max = Mathf.Max(max, step.values != null ? step.values.Length : 0);
                max = Mathf.Max(max, step.numericValues != null ? step.numericValues.Length : 0);
            }

            return max;
        }

        public static string NormalizeLookup(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);

            for (var i = 0; i < decomposed.Length; i++)
            {
                var current = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(current) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (char.IsLetterOrDigit(current))
                {
                    builder.Append(current);
                }
            }

            return builder.ToString();
        }

        private static QuestionnaireQuestionStep BuildStep(
            QuestionnaireDefinitionQuestion question,
            int index,
            int defaultScaleMin,
            int defaultScaleMax)
        {
            if (question == null)
            {
                return CreateScaleStep("question_" + index, string.Empty, defaultScaleMin, defaultScaleMax);
            }

            var options = ResolveOrderedOptions(question.ResolvedOptions);
            if (options.Length > 0)
            {
                var labels = new string[options.Length];
                var values = new string[options.Length];
                var numericValues = new int[options.Length];

                for (var i = 0; i < options.Length; i++)
                {
                    labels[i] = options[i].DisplayLabel;
                    values[i] = options[i].ResponseValue;
                    numericValues[i] = options[i].NumericValue != 0
                        ? options[i].NumericValue
                        : ResolveNumericValue(values[i], i + 1);
                }

                return new QuestionnaireQuestionStep
                {
                    questionId = question.QuestionId,
                    field = ResolveResponseField(question, index),
                    type = "word_list",
                    prompt = question.DisplayTitle,
                    order = question.ResolvedOrder,
                    labels = labels,
                    values = values,
                    numericValues = numericValues
                };
            }

            var labelsFromDefinition = question.ResolvedLabels;
            if (labelsFromDefinition.Length > 0)
            {
                var numericValues = new int[labelsFromDefinition.Length];
                for (var i = 0; i < labelsFromDefinition.Length; i++)
                {
                    numericValues[i] = ResolveNumericValue(labelsFromDefinition[i], i + 1);
                }

                return new QuestionnaireQuestionStep
                {
                    questionId = question.QuestionId,
                    field = ResolveResponseField(question, index),
                    type = "word_list",
                    prompt = question.DisplayTitle,
                    order = question.ResolvedOrder,
                    labels = labelsFromDefinition,
                    values = labelsFromDefinition,
                    numericValues = numericValues
                };
            }

            return CreateScaleStep(
                ResolveResponseField(question, index),
                question.DisplayTitle,
                question.min_value != 0 ? question.min_value : defaultScaleMin,
                question.max_value != 0 ? question.max_value : defaultScaleMax,
                question.QuestionId);
        }

        private static QuestionnaireQuestionStep BuildFieldStep(QuestionnaireDefinitionField field, int index)
        {
            var fieldName = field != null && !string.IsNullOrWhiteSpace(field.field)
                ? field.field
                : "field_" + index;
            var fieldType = field != null && !string.IsNullOrWhiteSpace(field.type)
                ? field.type.Trim()
                : "word_list";
            var options = ResolveOrderedOptions(field != null ? field.ResolvedOptions : null);
            var labels = new string[options.Length];
            var values = new string[options.Length];
            var numericValues = new int[options.Length];

            for (var i = 0; i < options.Length; i++)
            {
                labels[i] = options[i].DisplayLabel;
                values[i] = options[i].ResponseValue;
                numericValues[i] = options[i].NumericValue != 0
                    ? options[i].NumericValue
                    : ResolveNumericValue(values[i], i + 1);
            }

            if (string.Equals(fieldType, "number_pair", StringComparison.OrdinalIgnoreCase) && values.Length < 2)
            {
                labels = new[] { AppLocalization.T("question.number_1"), AppLocalization.T("question.number_2") };
                values = new[] { "number_1", "number_2" };
                numericValues = new[] { 1, 2 };
            }
            else if (string.Equals(fieldType, "boolean", StringComparison.OrdinalIgnoreCase) && values.Length == 0)
            {
                labels = new[] { AppLocalization.T("question.boolean.yes"), AppLocalization.T("question.boolean.no") };
                values = new[] { "true", "false" };
                numericValues = new[] { 1, 0 };
            }
            else if (string.Equals(fieldType, "likert_1_7", StringComparison.OrdinalIgnoreCase) && values.Length == 0)
            {
                labels = BuildNumericLabels(1, 7);
                values = labels;
                numericValues = BuildNumericValues(1, 7);
            }
            else if (string.Equals(fieldType, "numeric_scale", StringComparison.OrdinalIgnoreCase) && values.Length == 0)
            {
                var min = ResolveScaleMin(field, 1);
                var max = ResolveScaleMax(field, 5);
                labels = BuildNumericLabels(min, max);
                values = labels;
                numericValues = BuildNumericValues(min, max);
            }

            var config = field != null ? field.config : null;
            var visibleIf = config != null ? config.visible_if : null;

            return new QuestionnaireQuestionStep
            {
                questionId = fieldName,
                field = fieldName,
                type = fieldType,
                prompt = field != null ? field.DisplayLabel : fieldName,
                required = field != null && field.required,
                order = field != null ? field.ResolvedOrder : index + 1,
                hasMin = config != null && Mathf.Abs(config.min) > Mathf.Epsilon,
                hasMax = config != null && Mathf.Abs(config.max) > Mathf.Epsilon,
                min = config != null ? config.min : 0f,
                max = config != null ? config.max : 0f,
                minLabel = config != null ? config.min_label ?? string.Empty : string.Empty,
                maxLabel = config != null ? config.max_label ?? string.Empty : string.Empty,
                visibleIfField = visibleIf != null ? visibleIf.field ?? string.Empty : string.Empty,
                visibleIfEquals = visibleIf != null && visibleIf.equals,
                labels = labels,
                values = values,
                numericValues = numericValues
            };
        }

        private static string ResolveResponseField(QuestionnaireDefinitionQuestion question, int index)
        {
            if (question == null)
            {
                return "question_" + index;
            }

            if (!string.IsNullOrWhiteSpace(question.ResponseKey))
            {
                return question.ResponseKey;
            }

            if (!string.IsNullOrWhiteSpace(question.QuestionId))
            {
                return question.QuestionId;
            }

            return "question_" + index;
        }

        private static QuestionnaireDefinitionQuestion[] ResolveOrderedQuestions(QuestionnaireDefinitionQuestion[] questions)
        {
            return SortByOrder(questions, question => question != null ? question.ResolvedOrder : 0);
        }

        private static QuestionnaireDefinitionField[] ResolveOrderedFields(QuestionnaireDefinitionField[] fields)
        {
            return SortByOrder(fields, field => field != null ? field.ResolvedOrder : 0);
        }

        private static QuestionnaireDefinitionOption[] ResolveOrderedOptions(QuestionnaireDefinitionOption[] options)
        {
            return SortByOrder(options, option => option != null ? option.ResolvedOrder : 0);
        }

        private static T[] SortByOrder<T>(T[] items, Func<T, int> getOrder)
        {
            if (items == null || items.Length == 0 || !HasOrder(items, getOrder))
            {
                return items ?? Array.Empty<T>();
            }

            var ordered = new T[items.Length];
            Array.Copy(items, ordered, items.Length);

            for (var i = 1; i < ordered.Length; i++)
            {
                var current = ordered[i];
                var j = i - 1;
                while (j >= 0 && ShouldMoveAfter(ordered[j], current, getOrder))
                {
                    ordered[j + 1] = ordered[j];
                    j--;
                }

                ordered[j + 1] = current;
            }

            return ordered;
        }

        private static bool HasOrder<T>(T[] items, Func<T, int> getOrder)
        {
            for (var i = 0; i < items.Length; i++)
            {
                if (getOrder(items[i]) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ShouldMoveAfter<T>(T existing, T current, Func<T, int> getOrder)
        {
            var currentOrder = getOrder(current);
            if (currentOrder <= 0)
            {
                return false;
            }

            var existingOrder = getOrder(existing);
            return existingOrder <= 0 || existingOrder > currentOrder;
        }

        private static QuestionnaireQuestionStep CreateScaleStep(
            string field,
            string prompt,
            int minValue,
            int maxValue,
            string questionId = null)
        {
            var count = Mathf.Max(0, maxValue - minValue + 1);
            var labels = new string[count];
            var values = new string[count];
            var numericValues = new int[count];

            for (var i = 0; i < count; i++)
            {
                var value = minValue + i;
                labels[i] = value.ToString(CultureInfo.InvariantCulture);
                values[i] = labels[i];
                numericValues[i] = value;
            }

            return new QuestionnaireQuestionStep
            {
                questionId = !string.IsNullOrWhiteSpace(questionId) ? questionId : field,
                field = field,
                type = "word_list",
                prompt = prompt,
                order = 0,
                labels = labels,
                values = values,
                numericValues = numericValues
            };
        }

        private static QuestionnaireQuestionStep CreateOptionStep(string field, string prompt, string[] labels, string[] values)
        {
            var count = Mathf.Max(labels != null ? labels.Length : 0, values != null ? values.Length : 0);
            var numericValues = new int[count];

            for (var i = 0; i < count; i++)
            {
                numericValues[i] = i + 1;
            }

            return new QuestionnaireQuestionStep
            {
                questionId = field,
                field = field,
                type = "word_list",
                prompt = prompt,
                order = 0,
                labels = labels ?? Array.Empty<string>(),
                values = values ?? Array.Empty<string>(),
                numericValues = numericValues
            };
        }

        private static int ResolveNumericValue(string value, int fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            var builder = new StringBuilder();
            for (var i = 0; i < value.Length; i++)
            {
                if (char.IsDigit(value[i]))
                {
                    builder.Append(value[i]);
                    continue;
                }

                if (builder.Length > 0)
                {
                    break;
                }
            }

            return builder.Length > 0 && int.TryParse(builder.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
                ? result
                : fallback;
        }

        private static string[] BuildNumericLabels(int minValue, int maxValue)
        {
            var count = Mathf.Max(0, maxValue - minValue + 1);
            var labels = new string[count];
            for (var i = 0; i < count; i++)
            {
                labels[i] = (minValue + i).ToString(CultureInfo.InvariantCulture);
            }

            return labels;
        }

        private static int[] BuildNumericValues(int minValue, int maxValue)
        {
            var count = Mathf.Max(0, maxValue - minValue + 1);
            var values = new int[count];
            for (var i = 0; i < count; i++)
            {
                values[i] = minValue + i;
            }

            return values;
        }

        private static int ResolveScaleMin(QuestionnaireDefinitionField field, int fallback)
        {
            if (field != null && field.config != null && Mathf.Abs(field.config.min) > Mathf.Epsilon)
            {
                return Mathf.RoundToInt(field.config.min);
            }

            return fallback;
        }

        private static int ResolveScaleMax(QuestionnaireDefinitionField field, int fallback)
        {
            if (field != null && field.config != null && Mathf.Abs(field.config.max) > Mathf.Epsilon)
            {
                return Mathf.RoundToInt(field.config.max);
            }

            return fallback;
        }
    }

    public static class QuestionnaireResponseRecorder
    {
        public static void Apply(
            QuestionnairePanel questionnairePanel,
            QuestionnaireQuestionStep step,
            TimedButtonResponse response,
            int order)
        {
            if (questionnairePanel == null || step == null || response == null)
            {
                return;
            }

            questionnairePanel.RecordAnswer(new QuestionnaireAnswer
            {
                question_id = step.questionId,
                key = step.field,
                field = step.field,
                type = step.type,
                value = ResolveResponseValue(step, response),
                label = step.prompt,
                numeric_value = response.NumericValue,
                response_time_ms = response.ReactionTimeMs,
                reaction_time_ms = response.ReactionTimeMs,
                order = step.order > 0 ? step.order : order
            });
        }

        public static object ResolveResponseValue(QuestionnaireQuestionStep step, TimedButtonResponse response)
        {
            if (step == null || response == null)
            {
                return string.Empty;
            }

            if (string.Equals(step.type, "boolean", StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(response.Value, "true", StringComparison.OrdinalIgnoreCase) ||
                       response.NumericValue == 1;
            }

            if (string.Equals(step.type, "likert_1_7", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(step.type, "numeric_scale", StringComparison.OrdinalIgnoreCase))
            {
                return response.NumericValue != 0 ? response.NumericValue : ResolveNumericFallback(response.Value);
            }

            return response.Value;
        }

        private static int ResolveNumericFallback(string value)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : 0;
        }
    }
}
