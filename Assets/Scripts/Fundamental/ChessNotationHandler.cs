using System.Collections.Generic;

namespace Chess
{
    /*
	 * A class for handling operations relating to chess notation (FEN)
	 * Can retrieve the FEN notation of the current board position or vice versa
	 */
    public static class ChessNotationHandler
    {

        static Dictionary<char, int> pieceTypeFromSymbol = new Dictionary<char, int>() {
            ['k'] = Piece.King, ['p'] = Piece.Pawn, ['n'] = Piece.Knight, ['b'] = Piece.Bishop, ['r'] = Piece.Rook, ['q'] = Piece.Queen
        };

        public const string startFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        // Converts a FEN board position string into an object storing the board info
        public static BoardInfo GetBoardPositionFromFEN(string fen) {
            BoardInfo info = new BoardInfo();
            string[] splitFen = fen.Split(' ');
            int file = 0;
            int rank = 7;

            foreach (char c in splitFen[0]) {
                if (c == '/') {
                    // Move to next row
                    file = 0;
                    rank--;
                }
                else {
                    if (char.IsDigit(c)) {
                        // Move across X amount of coloumns
                        file += (int)char.GetNumericValue(c);
                    }
                    else {
                        // Add piece onto square
                        int pieceColour = char.IsUpper(c) ? Piece.White : Piece.Black; // Colour determined by the casing of the letter
                        int pieceType = pieceTypeFromSymbol[char.ToLower(c)]; // Type of piece determined by the letter
                        info.squares[rank * 8 + file] = pieceType | pieceColour; // Add piece to squares array
                        file++; // Move to next column
                    }
                }
            }

            info.isWhiteTurn = splitFen[1] == "w"; // 2nd section of FEN determines colour with turn
                                                   // Castling permissions:
            string castlingPermissions = (splitFen.Length > 2) ? splitFen[2] : "KQkq";
            info.whiteCanCastleKingside = castlingPermissions.Contains("K");
            info.whiteCanCastleQueenside = castlingPermissions.Contains("Q");
            info.blackCanCastleKingside = castlingPermissions.Contains("k");
            info.blackCanCastleQueenside = castlingPermissions.Contains("q");

            // Handle enpassant file
            if (splitFen.Length > 3) {
                string enPassantFileStr = splitFen[3][0].ToString();
                if (BoardCoordinateUtility.FileNames.Contains(enPassantFileStr)) {
                    info.enPassantFile = BoardCoordinateUtility.FileNames.IndexOf(enPassantFileStr) + 1;
                }
            }

            // Ply count
            if (splitFen.Length > 4)
                int.TryParse(splitFen[4], out info.plyCount);

            return info;
        }

        // Converts the current board position into a FEN string representation
        public static string GetFENFromBoard(Chessboard board) {
            string fen = "";

            // Loop through ranks & files:
            for (int rank = 7; rank >= 0; rank--) {
                int emptyFilesCount = 0; // Amount of empty files before a piece

                for (int file = 0; file < 8; file++) {
                    int i = rank * 8 + file; // Square index
                    int piece = board.Square[i];

                    if (piece != 0) { // If there is a piece
                        if (emptyFilesCount != 0) {
                            // Add the number of empty files to the FEN
                            fen += emptyFilesCount;
                            emptyFilesCount = 0; // reset counter
                        }
                        bool isBlack = Piece.IsColour(piece, Piece.Black);
                        int pieceType = Piece.GetType(piece);
                        char cPiece = ' '; // character piece representation

                        switch (pieceType) {
                            case Piece.Pawn:
                                cPiece = 'P';
                                break;
                            case Piece.King:
                                cPiece = 'K';
                                break;
                            case Piece.Queen:
                                cPiece = 'Q';
                                break;
                            case Piece.Rook:
                                cPiece = 'R';
                                break;
                            case Piece.Knight:
                                cPiece = 'N';
                                break;
                            case Piece.Bishop:
                                cPiece = 'B';
                                break;
                        }
                        fen += isBlack ? cPiece.ToString().ToLower() : cPiece.ToString(); // Add character to FEN with casing representing colour
                    }
                    else {
                        emptyFilesCount++;
                    }
                }

                if (emptyFilesCount != 0)
                    fen += emptyFilesCount;
                if (rank != 0)
                    fen += '/'; // Symbolises new row
            }

            // Add colour with turn
            fen += ' ';
            fen += board.IsWhiteTurn ? 'w' : 'b';

            // Castling
            bool whiteKingside = (board.GameState & 1) == 1;
            bool whiteQueenside = (board.GameState >> 1 & 1) == 1;
            bool blackKingside = (board.GameState >> 2 & 1) == 1;
            bool blackQueenside = (board.GameState >> 3 & 1) == 1;
            fen += ' ';
            fen += whiteKingside ? "K" : "";
            fen += whiteQueenside ? "Q" : "";
            fen += blackKingside ? "k" : "";
            fen += blackQueenside ? "q" : "";
            fen += ((board.GameState & 15) == 0) ? "-" : "";

            // Enpassant
            fen += ' ';
            int enPassantFile = (int)(board.GameState >> 4) & 15;
            if (enPassantFile == 0) {
                fen += '-';
            }
            else {
                string fileName = BoardCoordinateUtility.FileNames[enPassantFile - 1].ToString();
                int enPassantRank = board.IsWhiteTurn ? 6 : 3;
                fen += fileName + enPassantRank;
            }

            // Fifty move count
            fen += ' ';
            fen += board.FiftyMoveCount;

            // Move count (1 move = 1 move by both white & black)
            fen += ' ';
            fen += (board.NumPly / 2) + 1;

            return fen;
        }

        public class BoardInfo
        {
            public int[] squares;
            public bool whiteCanCastleKingside;
            public bool whiteCanCastleQueenside;
            public bool blackCanCastleKingside;
            public bool blackCanCastleQueenside;
            public int enPassantFile;
            public bool isWhiteTurn;
            public int plyCount;

            public BoardInfo() {
                squares = new int[64];
            }
        }
    }
}