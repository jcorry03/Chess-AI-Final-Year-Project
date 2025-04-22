using System.Collections.Generic;

namespace Chess
{
    /*
	 * PGN = Portable Game Notation
	 * A class that handles converting moves into a universal chess language
	 */
    public static class PGNConverter
    {
        // Loads a FEN string into a board, then returns the move in PGN notation
        public static string NotationFromMove(string currentFen, Move move) {
            Chessboard board = new Chessboard();
            board.LoadBoardPosition(currentFen);
            return NotationFromMove(board, move);
        }

        // Converts a move into PGN notation
        static string NotationFromMove(Chessboard board, Move move) {
            MoveGenerator moveGenerator = new MoveGenerator();
            int startType = Piece.GetType(board.Square[move.Start]);
            int capturedType = Piece.GetType(board.Square[move.Target]);

            // Check for castling flag. Castling moves have a simple notation:
            if (move.MoveFlag == Move.Flag.Castle) {
                int dx = move.Target - move.Start;
                // Check if castle was kingside or queenside:
                if (dx == 2) {
                    return "O-O";
                }
                else if (dx == -2) {
                    return "O-O-O";
                }
            }

            string movePNG = GetPieceSymbol(startType); // Initialise PNG with piece symbol

            // Checking move ambiguity:
            if (startType != Piece.Pawn && startType != Piece.King) {
                List<Move> allMoves = moveGenerator.GenerateMoves(board);

                foreach (Move otherMove in allMoves) {
                    // Different start square but same target
                    if (otherMove.Start != move.Start && otherMove.Target == move.Target) {
                        // Equal piece type
                        if (Piece.GetType(board.Square[otherMove.Start]) == startType) {
                            int startFile = BoardCoordinateUtility.GetFile(move.Start);
                            int startRank = BoardCoordinateUtility.GetRank(move.Start);
                            int otherStartFile = BoardCoordinateUtility.GetFile(otherMove.Start);
                            int otherRank = BoardCoordinateUtility.GetRank(otherMove.Start);

                            // Pieces are on different files
                            if (startFile != otherStartFile) {
                                // Add file to PNG
                                movePNG += BoardCoordinateUtility.FileNames[startFile];
                                break;
                            }
                            // Pieces are on different ranks
                            else if (startRank != otherRank) {
                                // Add rank to PNG
                                movePNG += BoardCoordinateUtility.rankNames[startRank];
                                break;
                            }
                        }
                    }

                }
            }

            // If a piece was captured
            if (capturedType != 0) {
                if (startType == Piece.Pawn) {
                    // Pawns have no symbol, just write the file of the pawn
                    movePNG += BoardCoordinateUtility.FileNames[BoardCoordinateUtility.GetFile(move.Start)];
                }
                movePNG += "x"; // 'x' symbolises a capture
            }
            else {
                // Check enpassant capture
                if (move.MoveFlag == Move.Flag.EnPassant) {
                    // Add to PNG
                    movePNG += BoardCoordinateUtility.FileNames[BoardCoordinateUtility.GetFile(move.Start)] + "x";
                }
            }

            // Add File & Rank of target square:
            movePNG += BoardCoordinateUtility.FileNames[BoardCoordinateUtility.GetFile(move.Target)];
            movePNG += BoardCoordinateUtility.rankNames[BoardCoordinateUtility.GetRank(move.Target)];

            // Add pawn upgrade piece
            if (move.IsUpgrade)
                movePNG += "=" + GetPieceSymbol(move.PieceUpgradeType);

            // Complete move on board to see if it results in a check or checkmate
            board.DoMove(move, isTempMove: true);
            List<Move> moveResponses = moveGenerator.GenerateMoves(board);

            // Add check or mate symbol
            if (moveGenerator.InCheck()) {
                if (moveResponses.Count == 0)
                    movePNG += "#"; // Checkmate
                else
                    movePNG += "+"; // Check
            }
            // Cancel move
            board.UndoMove(move, inTempMove: true);

            return movePNG;
        }

        // Gets the string symbol representing a piece type
        static string GetPieceSymbol(int pieceType) {
            switch (pieceType) {
                case Piece.Rook:
                    return "R";
                case Piece.Queen:
                    return "Q";
                case Piece.Knight:
                    return "N";
                case Piece.Bishop:
                    return "B";
                case Piece.King:
                    return "K";
                default:
                    return "";
            }
        }

    }
}