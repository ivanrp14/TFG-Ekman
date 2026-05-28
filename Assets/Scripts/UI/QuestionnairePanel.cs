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
        private string _questionnaireId = string.Empty;
        private string _questionnaireVersion = string.Empty;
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
            get { return _questionnaireId; }
        }

        public string QuestionnaireVersion
        {
            get { return _questionnaireVersion; }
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
                questionnaire_id = _questionnaireId ?? string.Empty,
                questionnaire_version = _questionnaireVersion ?? string.Empty,
                comentari = freeNotes ?? string.Empty,
                answers = new List<QuestionnaireAnswer>(_answers)
            };
        }

        public void SetQuestionnaireMetadata(QuestionnaireDefinitionResponse definition)
        {
            _questionnaireId = definition != null ? definition.QuestionnaireId ?? string.Empty : string.Empty;
            _questionnaireVersion = definition != null ? definition.version ?? string.Empty : string.Empty;
        }

        public void RecordAnswer(QuestionnaireAnswer answer)
        {
            if (answer == null)
            {
                return;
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
        public string prompt;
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
                return BuildDefaultSteps(defaultScaleMin, defaultScaleMax);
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
                CreateScaleStep("activacio", "Nivel de activacion", defaultScaleMin, defaultScaleMax),
                CreateScaleStep("valencia", "Valencia emocional", defaultScaleMin, defaultScaleMax),
                CreateOptionStep(
                    "emocio_dominant",
                    "Emocion dominante ahora mismo",
                    new[] { "Neutre", "Alegria", "Tristesa", "Ira", "Fastig", "Por" },
                    new[] { "neutre", "alegria", "tristesa", "ira", "fastig", "por" }),
                CreateScaleStep("cansament", "Nivel de cansancio", defaultScaleMin, defaultScaleMax)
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
                    prompt = question.DisplayTitle,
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
                    prompt = question.DisplayTitle,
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
            return SortByOrder(questions, question => question != null ? question.ordre : 0);
        }

        private static QuestionnaireDefinitionOption[] ResolveOrderedOptions(QuestionnaireDefinitionOption[] options)
        {
            return SortByOrder(options, option => option != null ? option.ordre : 0);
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
                prompt = prompt,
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
                prompt = prompt,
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
                value = response.Value,
                numeric_value = response.NumericValue,
                temps_reaccio_ms = response.ReactionTimeMs,
                ordre = order
            });
        }
    }
}
