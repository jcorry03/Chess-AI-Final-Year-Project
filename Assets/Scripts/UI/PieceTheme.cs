using UnityEngine;

namespace Chess.Game
{
    /*
     * Class for storing piece sprites
     */
    public class PieceTheme : ScriptableObject
    {
        public PieceSprites White;
        public PieceSprites Black;

        public Sprite GetPieceSprite(int piece) {
            PieceSprites pieceSprites = Piece.IsColour(piece, Piece.White) ? White : Black;

            switch (Piece.GetType(piece)) {
                case Piece.Pawn:
                    return pieceSprites.pawn;
                case Piece.Rook:
                    return pieceSprites.rook;
                case Piece.Knight:
                    return pieceSprites.knight;
                case Piece.Bishop:
                    return pieceSprites.bishop;
                case Piece.Queen:
                    return pieceSprites.queen;
                case Piece.King:
                    return pieceSprites.king;
                default:
                    return null;
            }
        }

        [System.Serializable]
        public class PieceSprites
        {
            public Sprite pawn, rook, knight, bishop, queen, king;

            public Sprite this[int i] {
                get {
                    return new Sprite[] { pawn, rook, knight, bishop, queen, king }[i];
                }
            }
        }
    }
}