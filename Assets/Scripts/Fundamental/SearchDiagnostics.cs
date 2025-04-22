using System;

namespace Chess
{
    /*
	 Class for storing relevant information about a move search
	 */
    [Serializable]
    public class SearchDiagnostics
    {
        public int PositionsEvaluated;
        public int DepthReached;
        public int EvaluationScore;
        public string MoveValue;
        public string MoveName;
        public bool IsBookMove;
    }
}
