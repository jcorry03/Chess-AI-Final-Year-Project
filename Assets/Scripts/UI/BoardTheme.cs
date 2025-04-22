using UnityEngine;

namespace Chess.Game
{
    /*
     * Class for storing colour data for the board
     */
    public class BoardTheme : ScriptableObject
    {
        public SquareColours LightSquares;
        public SquareColours DarkSquares;

        [System.Serializable]
        public struct SquareColours
        {
            public Color Squares;
            public Color ValidSquares;
            public Color Selected;
            public Color StartSquareHighlight;
            public Color TargetSquareHighlight;
        }
    }
}