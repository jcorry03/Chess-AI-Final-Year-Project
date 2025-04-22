using System.Collections.Generic;

namespace Chess
{
    /*
	 * A class storing all data relating to the chess board (pieces, player to move, etc)
	 * Contains helper functions for making moves and loading board positions from chess notations
	 */
    public class Chessboard
    {
        public const int White = 0;
        public const int Black = 1;

        // Board squares & pieces variables:
        public int[] Square;// Stores piece code for each square on the board. Piece code is defined as piecetype | colour code
        public int[] KingSquare; // White/Black king indices
        public PieceList[] Rooks;
        public PieceList[] Bishops;
        public PieceList[] Queens;
        public PieceList[] Knights;
        public PieceList[] Pawns;
        PieceList[] allPieces;

        // Turn/Colour tracker variables:
        public bool IsWhiteTurn;   // Bool indicating if it is currently white's turn
        public int ColourWithTurn; // Int representing the colour of who's turn it is
        public int ColourOfOpponent; // Int representing the colour of the opposing side
        public int ColourWithTurnIndex;

        // Move counter & Game history variables:
        public int NumPly; // Moves played counter
        public int FiftyMoveCount; // Amount of moves since a capture or pawn move
        public ulong ZobristKey; // Hash of chess position
        public Stack<ulong> HashPositionsLog; // Stack of zobrist keys / chess positions
        public uint GameState; // Bits 0-3 white/black castling legality, 4-7 file of ep square (file 0 is none), 8-13 captured piece, 14+ 50 move counter
        Stack<uint> gameStates; // Stack storing game states

        /*
		 * Completes a chess move
		 * isTempMove indicates if the move should be recorded. Allows for moves made during the AI search to not be recorded
		*/
        public void DoMove(Move move, bool isTempMove = false) {
            uint origEnPassantFile = (GameState >> 4) & 15; // EnPassant Column
            uint originalRookState = GameState & 15;
            uint newRookState = originalRookState;
            GameState = 0;

            int opponentColourIndex = 1 - ColourWithTurnIndex;
            int startSquare = move.Start;
            int EndSquare = move.Target;
            int capturedPieceType = Piece.GetType(Square[EndSquare]);
            int movePiece = Square[startSquare];
            int movePieceType = Piece.GetType(movePiece);
            int flag = move.MoveFlag;
            bool isUpgrade = move.IsUpgrade;
            bool isEnPassant = flag == Move.Flag.EnPassant;

            // Handle captures
            GameState |= (ushort)(capturedPieceType << 8);
            if (capturedPieceType != 0 && !isEnPassant) {
                ZobristKey ^= ZobristHashing.PiecesArray[capturedPieceType, opponentColourIndex, EndSquare];
                GetPieceList(capturedPieceType, opponentColourIndex).RemovePiece(EndSquare);
            }

            // Move pieces in piece lists
            if (movePieceType == Piece.King) {
                KingSquare[ColourWithTurnIndex] = EndSquare;
                newRookState &= IsWhiteTurn ? (uint)0b1111111111111100 : (uint)0b1111111111110011; // White rook mask : Black rook mask
            }
            else {
                GetPieceList(movePieceType, ColourWithTurnIndex).MovePiece(startSquare, EndSquare);
            }

            int pieceOnEndSquare = movePiece;

            // Handling pawn upgrades
            if (isUpgrade) {
                int upgradePieceType = 0;

                switch (flag) {
                    case Move.Flag.RookUpgrade:
                        upgradePieceType = Piece.Rook;
                        Rooks[ColourWithTurnIndex].AddPiece(EndSquare);
                        break;
                    case Move.Flag.KnightUpgrade:
                        upgradePieceType = Piece.Knight;
                        Knights[ColourWithTurnIndex].AddPiece(EndSquare);
                        break;
                    case Move.Flag.BishopUpgrade:
                        upgradePieceType = Piece.Bishop;
                        Bishops[ColourWithTurnIndex].AddPiece(EndSquare);
                        break;
                    case Move.Flag.QueenUpgrade:
                        upgradePieceType = Piece.Queen;
                        Queens[ColourWithTurnIndex].AddPiece(EndSquare);
                        break;

                }
                pieceOnEndSquare = upgradePieceType | ColourWithTurn;
                Pawns[ColourWithTurnIndex].RemovePiece(EndSquare);
            }
            else {
                // Handle other special moves (en-passant, and castling)
                switch (flag) {
                    case Move.Flag.EnPassant:
                        int enPessantSquare = EndSquare + ((ColourWithTurn == Piece.White) ? -8 : 8);
                        GameState |= (ushort)(Square[enPessantSquare] << 8); // add pawn as capture type
                        Square[enPessantSquare] = 0; // Clear the square
                        Pawns[opponentColourIndex].RemovePiece(enPessantSquare);
                        // Update hash
                        ZobristKey ^= ZobristHashing.PiecesArray[Piece.Pawn, opponentColourIndex, enPessantSquare];
                        break;
                    case Move.Flag.Castle:
                        bool kingside = EndSquare == BoardCoordinateUtility.g1 || EndSquare == BoardCoordinateUtility.g8;
                        int castlingRookFromIdx = (kingside) ? EndSquare + 1 : EndSquare - 2;
                        int castlingRookToIdx = (kingside) ? EndSquare - 1 : EndSquare + 1;

                        // Move rooks to castling position
                        Square[castlingRookFromIdx] = Piece.None;
                        Square[castlingRookToIdx] = Piece.Rook | ColourWithTurn;
                        Rooks[ColourWithTurnIndex].MovePiece(castlingRookFromIdx, castlingRookToIdx);
                        // Update hash
                        ZobristKey ^= ZobristHashing.PiecesArray[Piece.Rook, ColourWithTurnIndex, castlingRookFromIdx];
                        ZobristKey ^= ZobristHashing.PiecesArray[Piece.Rook, ColourWithTurnIndex, castlingRookToIdx];
                        break;
                }
            }

            // Update the board squares after move
            Square[EndSquare] = pieceOnEndSquare;
            Square[startSquare] = 0;

            // Pawn moved 2 squares so mark file with enpassant flag
            if (flag == Move.Flag.PawnDoubleMove) {
                int file = BoardCoordinateUtility.GetFile(startSquare) + 1;
                GameState |= (ushort)(file << 4);
                ZobristKey ^= ZobristHashing.EnPassantFile[file];
            }

            // Remove castling permission for side that has piece moving to rook square
            if (originalRookState != 0) {
                if (EndSquare == BoardCoordinateUtility.h1 || startSquare == BoardCoordinateUtility.h1) {
                    newRookState &= 0b1111111111111110; // White rook kingside bit mask
                }
                else if (EndSquare == BoardCoordinateUtility.a1 || startSquare == BoardCoordinateUtility.a1) {
                    newRookState &= 0b1111111111111101; // White rook queenside bit mask
                }
                if (EndSquare == BoardCoordinateUtility.h8 || startSquare == BoardCoordinateUtility.h8) {
                    newRookState &= 0b1111111111111011; // Black rook kingside bit mask
                }
                else if (EndSquare == BoardCoordinateUtility.a8 || startSquare == BoardCoordinateUtility.a8) {
                    newRookState &= 0b1111111111110111; // Black rook queenside bit mask
                }
            }

            // Update hash
            ZobristKey ^= ZobristHashing.SideWithTurn;
            ZobristKey ^= ZobristHashing.PiecesArray[movePieceType, ColourWithTurnIndex, startSquare];
            ZobristKey ^= ZobristHashing.PiecesArray[Piece.GetType(pieceOnEndSquare), ColourWithTurnIndex, EndSquare];

            if (origEnPassantFile != 0) ZobristKey ^= ZobristHashing.EnPassantFile[origEnPassantFile];

            if (newRookState != originalRookState) {
                ZobristKey ^= ZobristHashing.CastlingPermissions[originalRookState]; // Removing prev castling permission state
                ZobristKey ^= ZobristHashing.CastlingPermissions[newRookState]; // New castling permission state
            }
            GameState |= newRookState;
            GameState |= (uint)FiftyMoveCount << 14;
            gameStates.Push(GameState);

            // Update turn to move and counters
            IsWhiteTurn = !IsWhiteTurn;
            ColourWithTurn = IsWhiteTurn ? Piece.White : Piece.Black;
            ColourOfOpponent = IsWhiteTurn ? Piece.Black : Piece.White;
            ColourWithTurnIndex = 1 - ColourWithTurnIndex;
            NumPly++;
            FiftyMoveCount++;

            // Record the data if it wasn't a temporary/search move
            if (!isTempMove) {
                if (movePieceType == Piece.Pawn || capturedPieceType != Piece.None) {
                    HashPositionsLog.Clear();
                    FiftyMoveCount = 0;
                }
                else {
                    HashPositionsLog.Push(ZobristKey);
                }
            }

        }

        // Undo a chess move
        public void UndoMove(Move move, bool inTempMove = false) {
            int opponentColourIndex = ColourWithTurnIndex;
            bool wasWhiteMove = ColourOfOpponent == Piece.White;
            ColourWithTurn = ColourOfOpponent; // Colour that made the move to undo
            ColourOfOpponent = wasWhiteMove ? Piece.Black : Piece.White;
            ColourWithTurnIndex = 1 - ColourWithTurnIndex;
            IsWhiteTurn = !IsWhiteTurn;

            uint origRookState = GameState & 0b1111;
            int capturedPieceType = ((int)GameState >> 8) & 63;
            int capturedPiece = (capturedPieceType == 0) ? 0 : capturedPieceType | ColourOfOpponent;
            int startSquare = move.Start;
            int endSquare = move.Target;
            int flag = move.MoveFlag;
            bool isEnPassant = flag == Move.Flag.EnPassant;
            bool isUpgrade = move.IsUpgrade;
            int targetPieceType = Piece.GetType(Square[endSquare]);
            int movedPieceType = isUpgrade ? Piece.Pawn : targetPieceType;

            // Update hash
            ZobristKey ^= ZobristHashing.SideWithTurn;
            ZobristKey ^= ZobristHashing.PiecesArray[movedPieceType, ColourWithTurnIndex, startSquare]; // Putting piece back to previous square
            ZobristKey ^= ZobristHashing.PiecesArray[targetPieceType, ColourWithTurnIndex, endSquare]; // Clearing piece from its current square

            uint origEnPassantFile = (GameState >> 4) & 15;
            if (origEnPassantFile != 0) ZobristKey ^= ZobristHashing.EnPassantFile[origEnPassantFile];

            // If piece was captured and wasn't enpassant:
            if (capturedPieceType != 0 && !isEnPassant) {
                ZobristKey ^= ZobristHashing.PiecesArray[capturedPieceType, opponentColourIndex, endSquare];
                GetPieceList(capturedPieceType, opponentColourIndex).AddPiece(endSquare);
            }

            // Update king index
            if (movedPieceType == Piece.King)
                KingSquare[ColourWithTurnIndex] = startSquare;
            else if (!isUpgrade)
                GetPieceList(movedPieceType, ColourWithTurnIndex).MovePiece(endSquare, startSquare);

            // Putting moved piece back
            Square[startSquare] = movedPieceType | ColourWithTurn;
            Square[endSquare] = capturedPiece;

            // Handling pawn upgrades:
            if (isUpgrade) {
                Pawns[ColourWithTurnIndex].AddPiece(startSquare);
                switch (flag) {
                    case Move.Flag.QueenUpgrade:
                        Queens[ColourWithTurnIndex].RemovePiece(endSquare);
                        break;
                    case Move.Flag.BishopUpgrade:
                        Bishops[ColourWithTurnIndex].RemovePiece(endSquare);
                        break;
                    case Move.Flag.KnightUpgrade:
                        Knights[ColourWithTurnIndex].RemovePiece(endSquare);
                        break;
                    case Move.Flag.RookUpgrade:
                        Rooks[ColourWithTurnIndex].RemovePiece(endSquare);
                        break;
                }
            }
            else if (isEnPassant) {
                // Move pawn back to original spot before the enpassant
                int enPassantIdx = endSquare + ((ColourWithTurn == Piece.White) ? -8 : 8);
                Square[endSquare] = 0;
                Square[enPassantIdx] = capturedPiece;
                Pawns[opponentColourIndex].AddPiece(enPassantIdx);
                ZobristKey ^= ZobristHashing.PiecesArray[Piece.Pawn, opponentColourIndex, enPassantIdx];
            }
            else if (flag == Move.Flag.Castle) {
                // Move rook back to original spot before castling
                bool kingSide = endSquare == 6 || endSquare == 62;
                int castlingRookStartIdx = kingSide ? endSquare + 1 : endSquare - 2;
                int castlingRookEndIndex = kingSide ? endSquare - 1 : endSquare + 1;

                Square[castlingRookEndIndex] = 0;
                Square[castlingRookStartIdx] = Piece.Rook | ColourWithTurn;
                Rooks[ColourWithTurnIndex].MovePiece(castlingRookEndIndex, castlingRookStartIdx);

                // Update hash
                ZobristKey ^= ZobristHashing.PiecesArray[Piece.Rook, ColourWithTurnIndex, castlingRookStartIdx];
                ZobristKey ^= ZobristHashing.PiecesArray[Piece.Rook, ColourWithTurnIndex, castlingRookEndIndex];

            }

            gameStates.Pop(); // Remove the state from the log
            GameState = gameStates.Peek(); // Update current state to be the previous state
            FiftyMoveCount = (int)(GameState & 4294950912) >> 14;

            // Update hash if there is a new enpassant file
            int newEnPassantFile = (int)(GameState >> 4) & 15;
            if (newEnPassantFile != 0) ZobristKey ^= ZobristHashing.EnPassantFile[newEnPassantFile];

            // Update hash if there is a new castling state
            uint newCastleState = GameState & 0b1111;
            if (newCastleState != origRookState) {
                ZobristKey ^= ZobristHashing.CastlingPermissions[origRookState]; // remove old castling rights state
                ZobristKey ^= ZobristHashing.CastlingPermissions[newCastleState]; // add new castling rights state
            }

            // Decrement move counter
            NumPly--;

            // Update log if it wasn't a temporary move
            if (!inTempMove && HashPositionsLog.Count > 0)
                HashPositionsLog.Pop();
        }

        // Retrieves a list of all pieces of a certain type and colour
        PieceList GetPieceList(int pieceType, int colourIndex) {
            return allPieces[colourIndex * 8 + pieceType];
        }

        // Loads the default initial chess board
        public void LoadStartBoardPosition() {
            LoadBoardPosition(ChessNotationHandler.startFen);
        }

        // Loads a custom board from FEN notation
        public void LoadBoardPosition(string fen) {
            InitBoard();
            var posInfo = ChessNotationHandler.GetBoardPositionFromFEN(fen); // Position info

            // Put pieces into board array and piece lists
            for (int i = 0; i < 64; i++) {
                int piece = posInfo.squares[i];
                Square[i] = piece;

                if (piece != Piece.None) {
                    int pieceType = Piece.GetType(piece);
                    int pieceColourIndex = Piece.IsColour(piece, Piece.White) ? White : Black;
                    if (Piece.IsLongRangePiece(piece)) {
                        if (pieceType == Piece.Queen) {
                            Queens[pieceColourIndex].AddPiece(i);
                        }
                        else if (pieceType == Piece.Rook) {
                            Rooks[pieceColourIndex].AddPiece(i);
                        }
                        else if (pieceType == Piece.Bishop) {
                            Bishops[pieceColourIndex].AddPiece(i);
                        }
                    }
                    else if (pieceType == Piece.Knight) {
                        Knights[pieceColourIndex].AddPiece(i);
                    }
                    else if (pieceType == Piece.Pawn) {
                        Pawns[pieceColourIndex].AddPiece(i);
                    }
                    else if (pieceType == Piece.King) {
                        KingSquare[pieceColourIndex] = i;
                    }
                }
            }

            // Update turns
            IsWhiteTurn = posInfo.isWhiteTurn;
            ColourWithTurn = IsWhiteTurn ? Piece.White : Piece.Black;
            ColourOfOpponent = IsWhiteTurn ? Piece.Black : Piece.White;
            ColourWithTurnIndex = IsWhiteTurn ? 0 : 1;

            // Initialise the game state
            int whiteCastling = (posInfo.whiteCanCastleKingside ? 1 << 0 : 0) | (posInfo.whiteCanCastleQueenside ? 1 << 1 : 0);
            int blackCastling = (posInfo.blackCanCastleKingside ? 1 << 2 : 0) | (posInfo.blackCanCastleQueenside ? 1 << 3 : 0);
            int enPassantState = posInfo.enPassantFile << 4;
            ushort initialGameState = (ushort)(whiteCastling | blackCastling | enPassantState);
            GameState = initialGameState;
            gameStates.Push(initialGameState);
            NumPly = posInfo.plyCount;
            ZobristKey = ZobristHashing.CalculateZobristKey(this); // Initialise hash
        }

        // Initialises the board variables
        void InitBoard() {
            NumPly = 0;
            FiftyMoveCount = 0;
            ZobristKey = 0;
            Square = new int[64];
            KingSquare = new int[2];
            HashPositionsLog = new Stack<ulong>();
            gameStates = new Stack<uint>();

            Knights = new PieceList[] { new PieceList(10), new PieceList(10) };
            Pawns = new PieceList[] { new PieceList(8), new PieceList(8) };
            Rooks = new PieceList[] { new PieceList(10), new PieceList(10) };
            Bishops = new PieceList[] { new PieceList(10), new PieceList(10) };
            Queens = new PieceList[] { new PieceList(9), new PieceList(9) };
            PieceList emptyList = new PieceList(0);
            allPieces = new PieceList[] {
                emptyList,
                emptyList,
                Pawns[White],
                Knights[White],
                emptyList,
                Bishops[White],
                Rooks[White],
                Queens[White],
                emptyList,
                emptyList,
                Pawns[Black],
                Knights[Black],
                emptyList,
                Bishops[Black],
                Rooks[Black],
                Queens[Black],
            };
        }
    }
}