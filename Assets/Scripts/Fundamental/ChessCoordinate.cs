namespace Chess
{
    public struct ChessCoordinate
    {
        public readonly int fileIndex;
        public readonly int rankIndex;

        public ChessCoordinate(int fileIndex, int rankIndex) {
            this.fileIndex = fileIndex;
            this.rankIndex = rankIndex;
        }

        public bool IsLightSquare() {
            return (fileIndex + rankIndex) % 2 != 0;
        }
    }
}