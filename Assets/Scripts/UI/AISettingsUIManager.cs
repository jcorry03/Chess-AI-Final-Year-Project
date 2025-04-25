using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Chess
{
    public class AISettingsUIManager : MonoBehaviour
    {
        public BotSettings customAI, easyAI, mediumAI, hardAI;
        public TMP_InputField depthInput;
        public Toggle useFixedDepthToggle;
        public Toggle useIterativeDeepeningToggle;
        public Toggle useTranspositionTableToggle;
        public Toggle useBookMovesToggle;
        public TMP_InputField maxBookPlyInput;

        public void ApplySettings() {
            customAI.Depth = System.Math.Max(int.Parse(depthInput.text), 1); // Min value of 1
            customAI.UseFixedDepthSearch = useFixedDepthToggle.isOn;
            customAI.UseIterativeDeepening = useIterativeDeepeningToggle.isOn;
            customAI.UseTranspositionTable = useTranspositionTableToggle.isOn;
            customAI.UseBookMoves = useBookMovesToggle.isOn;
            customAI.MaxBookPly = System.Math.Max(int.Parse(maxBookPlyInput.text), 1);
            Refresh();
        }

        public void ChangeMode(BotSettings settings) {
            customAI.Depth = settings.Depth;
            customAI.UseFixedDepthSearch = settings.UseFixedDepthSearch;
            customAI.UseIterativeDeepening = settings.UseIterativeDeepening;
            customAI.UseTranspositionTable = settings.UseTranspositionTable;
            customAI.UseBookMoves = settings.UseBookMoves;
            customAI.MaxBookPly = settings.MaxBookPly;
            Refresh();
        }

        void Refresh() {
            depthInput.text = $"{customAI.Depth}";
            useFixedDepthToggle.isOn = customAI.UseFixedDepthSearch;
            useIterativeDeepeningToggle.isOn = customAI.UseIterativeDeepening;
            useTranspositionTableToggle.isOn = customAI.UseTranspositionTable;
            useBookMovesToggle.isOn = customAI.UseBookMoves;
            maxBookPlyInput.text = $"{customAI.MaxBookPly}";
        }
    }
}

