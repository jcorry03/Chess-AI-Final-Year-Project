/*
 * A class that stores the squares occupied by a piece type
 * Contains helper functions for adding/removing/moving pieces and indexing into the list
 */
public class PieceList
{
    int[] squaresOccupied; // Array of square indices occupied by a piece type
    int[] map; // Map to go from a square, to the index in squaresOccupied where the square's stored
    int piecesCount;

    public PieceList(int maxPieceCount = 16) {
        squaresOccupied = new int[maxPieceCount];
        map = new int[64];
        piecesCount = 0;
    }

    public int Count {
        get { return piecesCount; }
    }

    // Adds the piece at given square
    public void AddPiece(int square) {
        squaresOccupied[piecesCount] = square;
        map[square] = piecesCount;
        piecesCount++;
    }

    // Removes the piece at given square
    public void RemovePiece(int square) {
        int pieceIdx = map[square]; // Get the index of the piece
        squaresOccupied[pieceIdx] = squaresOccupied[piecesCount - 1];
        map[squaresOccupied[pieceIdx]] = pieceIdx; // Update map
        piecesCount--;
    }

    public void MovePiece(int startSquare, int targetSquare) {
        int pieceIndex = map[startSquare];
        squaresOccupied[pieceIndex] = targetSquare;
        map[targetSquare] = pieceIndex;
    }

    public int this[int index] => squaresOccupied[index];

}