namespace Chess
{

    /*
	 * Static class containing helper functions relating to coordinates/locations on the board
	 */
    public static class BoardCoordinateUtility
    {
        public const string FileNames = "abcdefgh";
        public const string rankNames = "12345678";

        public const int a1 = 0;
        public const int b1 = 1;
        public const int c1 = 2;
        public const int d1 = 3;
        public const int e1 = 4;
        public const int f1 = 5;
        public const int g1 = 6;
        public const int h1 = 7;
        public const int a8 = 56;
        public const int b8 = 57;
        public const int c8 = 58;
        public const int d8 = 59;
        public const int e8 = 60;
        public const int f8 = 61;
        public const int g8 = 62;
        public const int h8 = 63;

        // Returns file of a square, in the range 0-7
        public static int GetFile(int squareIndex) {
            return squareIndex & 0b000111;
        }

        // Returns rank of a square, in the range 0-7
        public static int GetRank(int squareIndex) {
            return squareIndex >> 3;
        }

        // Calculates the index of a square from the file and rank
        public static int IndexFromCoord(int fileIndex, int rankIndex) {
            return rankIndex * 8 + fileIndex;
        }

        public static int IndexFromCoord(ChessCoordinate coord) {
            return IndexFromCoord(coord.fileIndex, coord.rankIndex);
        }

        // Calculates the index of a square from a coordinate
        public static ChessCoordinate CoordFromIndex(int squareIndex) {
            return new ChessCoordinate(GetFile(squareIndex), GetRank(squareIndex));
        }

        // Returns a string representing a board location via the file & rank
        public static string SquareNameFromCoord(int fileIndex, int rankIndex) {
            return FileNames[fileIndex] + "" + (rankIndex + 1);
        }

        // Returns a string representing a board location via the square index
        public static string SquareNameFromIndex(int squareIndex) {
            return SquareNameFromCoord(CoordFromIndex(squareIndex));
        }

        // Returns a string representing a board location via a coordinate
        public static string SquareNameFromCoord(ChessCoordinate coord) {
            return SquareNameFromCoord(coord.fileIndex, coord.rankIndex);
        }

        // Inidicates whether the specified square is a light square
        public static bool isLightSquare(int fileIndex, int rankIndex) {
            return (fileIndex + rankIndex) % 2 != 0;
        }

        // Indicates if a bitboard contains the specified square
        public static bool BitboardHasSquare(ulong bitboard, int square) {
            return ((bitboard >> square) & 1) != 0;
        }
    }
}