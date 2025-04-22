namespace Chess
{

    /* 
     * A struct storing chess move information
     * Stored as 16 bits (0-5: start (0-63), 6-11: target (0-63), 12-15: flag)
*/
    public readonly struct Move
    {

        public readonly struct Flag
        {
            public const int Empty = 0;
            public const int EnPassant = 1;
            public const int Castle = 2;
            public const int QueenUpgrade = 3;
            public const int KnightUpgrade = 4;
            public const int RookUpgrade = 5;
            public const int BishopUpgrade = 6;
            public const int PawnDoubleMove = 7;
        }

        const ushort startMask = 0b0000000000111111;
        const ushort targetMask = 0b0000111111000000;
        const ushort flagMask = 0b1111000000000000;
        readonly ushort moveVal;

        public Move(ushort moveDifference) {
            moveVal = moveDifference;
        }

        public Move(int startSquare, int targetSquare) {
            moveVal = (ushort)(startSquare | targetSquare << 6);
        }

        public Move(int startSquare, int targetSquare, int flag) {
            moveVal = (ushort)(startSquare | targetSquare << 6 | flag << 12);
        }

        // Start square index
        public int Start {
            get { return moveVal & startMask; }
        }

        // Target square index
        public int Target {
            get { return (moveVal & targetMask) >> 6; }
        }

        // Move is a pawn upgrade
        public bool IsUpgrade {
            get {
                int flag = MoveFlag;
                return flag == Flag.QueenUpgrade || flag == Flag.RookUpgrade || flag == Flag.KnightUpgrade || flag == Flag.BishopUpgrade;
            }
        }

        // Default value for invalid move
        public static Move InvalidMove {
            get { return new Move(0); }
        }

        public bool IsInvalid {
            get { return moveVal == 0; }
        }

        // Type of move
        public int MoveFlag {
            get { return moveVal >> 12; }
        }

        // The piece a pawn upgraded to
        public int PieceUpgradeType {
            get {
                switch (MoveFlag) {
                    case Flag.RookUpgrade:
                        return Piece.Rook;
                    case Flag.KnightUpgrade:
                        return Piece.Knight;
                    case Flag.BishopUpgrade:
                        return Piece.Bishop;
                    case Flag.QueenUpgrade:
                        return Piece.Queen;
                    default:
                        return Piece.None;
                }
            }
        }

        // Determines if 2 moves are the same
        public static bool IsEqual(Move a, Move b) {
            return a.moveVal == b.moveVal;
        }

        public ushort Value {
            get { return moveVal; }
        }

        // String representation of the move
        public string Name {
            get {
                return BoardCoordinateUtility.SquareNameFromIndex(Start) + "-" + BoardCoordinateUtility.SquareNameFromIndex(Target);
            }
        }
    }
}
