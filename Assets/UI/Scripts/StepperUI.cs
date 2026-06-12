using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TfgEkman.UI
{
    public sealed class StepperUI : MonoBehaviour
    {
        [SerializeField] private Image[] circles;
        [SerializeField] private Outline[] circleOutlines;
        [SerializeField] private TMP_Text[] circleTexts;
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private Image[] connectorLines;

        [Header("Palette")]
        [SerializeField] private Color navy = new Color32(16, 42, 86, 255);
        [SerializeField] private Color mainText = new Color32(14, 27, 51, 255);
        [SerializeField] private Color secondaryText = new Color32(95, 107, 122, 255);
        [SerializeField] private Color border = new Color32(220, 227, 236, 255);
        [SerializeField] private Color white = Color.white;

        public void Configure(
            Image[] stepCircles,
            Outline[] stepCircleOutlines,
            TMP_Text[] stepCircleTexts,
            TMP_Text[] stepLabels,
            Image[] stepConnectorLines)
        {
            circles = stepCircles;
            circleOutlines = stepCircleOutlines;
            circleTexts = stepCircleTexts;
            labels = stepLabels;
            connectorLines = stepConnectorLines;
        }

        public void SetLabels(string[] stepLabels)
        {
            if (labels == null || stepLabels == null)
            {
                return;
            }

            for (int index = 0; index < labels.Length && index < stepLabels.Length; index++)
            {
                if (labels[index] != null)
                {
                    labels[index].text = stepLabels[index] ?? string.Empty;
                }
            }
        }

        public void SetStep(int currentIndex)
        {
            if (circles == null || circleTexts == null || labels == null)
            {
                return;
            }

            for (int index = 0; index < circles.Length; index++)
            {
                bool completed = index < currentIndex;
                bool active = index == currentIndex;
                bool inactive = !completed && !active;

                if (circles[index] != null)
                {
                    circles[index].color = inactive ? white : navy;
                }

                if (circleOutlines != null && index < circleOutlines.Length && circleOutlines[index] != null)
                {
                    circleOutlines[index].effectColor = inactive ? border : navy;
                }

                if (circleTexts[index] != null)
                {
                    circleTexts[index].text = completed ? "\u2713" : (index + 1).ToString();
                    circleTexts[index].color = inactive ? secondaryText : white;
                }

                if (labels[index] != null)
                {
                    labels[index].color = inactive ? secondaryText : mainText;
                }
            }

            if (connectorLines == null)
            {
                return;
            }

            for (int index = 0; index < connectorLines.Length; index++)
            {
                if (connectorLines[index] != null)
                {
                    connectorLines[index].color = index < currentIndex ? navy : border;
                }
            }
        }
    }
}
