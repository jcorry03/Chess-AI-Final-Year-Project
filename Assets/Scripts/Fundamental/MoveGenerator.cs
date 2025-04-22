using System.Collections.Generic;

namespace Chess
{
    using static MoveInfo;

    public class MoveGenerator
    {
        public PawnUpgrades pawnUpgrades = PawnUpgrades.ALL;

        // Move & player info
        List<Move> moves;
        bool isWhiteTurn;
        int playerColour;
        int opponentColour;
        int playerKingSquare;
        int playerColourIdx;
        int opponentColourIdx;

        // Board info & bitmasks
        bool inCheck;
        bool inDoubleCheck;
        bool isPinsInPosition;
        ulong checkBitmask;
        ulong pinLineBitmask;
        ulong opponentKnightAttackMap;
        ulong opponentAttackMapNoPawns;
        ulong opponentRangedAttackMap;
        public ulong OpponentAttackMap;
        public ulong OpponentPawnAttackMap;
        bool generateQuietMoves; // Quiet moves are non-capture moves
        Chessboard board;

        // Generates list of valid moves
        public List<Move> GenerateMoves(Chessboard board, bool includeQuietMoves = true) {
            this.board = board;
            generateQuietMoves = includeQuietMoves;
            InitialiseGenerator();
            GenerateAttackInfo();
            GenerateKingMoves();

            if (inDoubleCheck) {
                // Only king moves are valid
                return moves;
            }

            GenerateAllLongRangeMoves();
            GenerateKnightMoves();
            GeneratePawnMoves();

            return moves;
        }

        public bool InCheck() {
            return inCheck;
        }

        // Initialises all variables
        void InitialiseGenerator() {
            moves = new List<Move>(64);
            inCheck = false;
            inDoubleCheck = false;
            isPinsInPosition = false;
            isWhiteTurn = board.ColourWithTurn == Piece.White;
            playerColour = board.ColourWithTurn;
            opponentColour = board.ColourOfOpponent;
            playerKingSquare = board.KingSquare[board.ColourWithTurnIndex];
            playerColourIdx = board.IsWhiteTurn ? Chessboard.White : Chessboard.Black;
            opponentColourIdx = 1 - playerColourIdx;
            checkBitmask = 0;
            pinLineBitmask = 0;
        }

        // Adds all king moves to the 'moves' list
        void GenerateKingMoves() {
            for (int i = 0; i < KingMoves[playerKingSquare].Length; i++) {
                int target = KingMoves[playerKingSquare][i];
                int pieceAtTarget = board.Square[target];

                // Skips squares that have player's pieces on them
                if (Piece.IsColour(pieceAtTarget, playerColour))
                    continue;

                bool isCapture = Piece.IsColour(pieceAtTarget, opponentColour);
                if (!isCapture) {
                    // King can't move to target since it is being attacked
                    if (!generateQuietMoves || InCheckLine(target)) {
                        continue;
                    }
                }

                // Target is safe:
                if (!IsAttacked(target)) {
                    moves.Add(new Move(playerKingSquare, target));

                    // Castling move
                    if (!inCheck && !isCapture) {
                        // Kingside rook
                        if ((target == BoardCoordinateUtility.f1 || target == BoardCoordinateUtility.f8) && HasKingsideCastlePermission) {
                            int castleKingsideSquare = target + 1;
                            if (board.Square[castleKingsideSquare] == Piece.None) {
                                if (!IsAttacked(castleKingsideSquare)) {
                                    moves.Add(new Move(playerKingSquare, castleKingsideSquare, Move.Flag.Castle));
                                }
                            }
                        }
                        // Queenside rook
                        else if ((target == BoardCoordinateUtility.d1 || target == BoardCoordinateUtility.d8) && HasQueensideCastlePermission) {
                            int castleQueensideSquare = target - 1;
                            if (board.Square[castleQueensideSquare] == Piece.None && board.Square[castleQueensideSquare - 1] == Piece.None) {
                                if (!IsAttacked(castleQueensideSquare)) {
                                    moves.Add(new Move(playerKingSquare, castleQueensideSquare, Move.Flag.Castle));
                                }
                            }
                        }
                    }
                }
            }
        }

        // Generates all moves for pieces that unlimited range
        void GenerateAllLongRangeMoves() {
            PieceList queens = board.Queens[playerColourIdx];
            PieceList bishops = board.Bishops[playerColourIdx];
            PieceList rooks = board.Rooks[playerColourIdx];

            for (int i = 0; i < queens.Count; i++)
                GenerateLongRangePieceMoves(queens[i], 0, 8);
            for (int i = 0; i < bishops.Count; i++)
                GenerateLongRangePieceMoves(bishops[i], 4, 8);
            for (int i = 0; i < rooks.Count; i++)
                GenerateLongRangePieceMoves(rooks[i], 0, 4);
        }

        // Generates moves for a long range piece
        void GenerateLongRangePieceMoves(int startSquare, int startDirectionIdx, int endDirectionIdx) {
            bool isPinned = IsPinned(startSquare);

            // Can't move if pinned and in check:
            if (inCheck && isPinned)
                return;

            for (int dir = startDirectionIdx; dir < endDirectionIdx; dir++) {
                int dirOffset = DirectionOffsets[dir];

                // Piece can only move to or away from the player's king when pinned
                if (isPinned && !IsMovingInLine(dirOffset, playerKingSquare, startSquare))
                    continue;

                for (int n = 0; n < SquaresToEdge[startSquare][dir]; n++) {
                    int target = startSquare + dirOffset * (n + 1);
                    int targetPiece = board.Square[target];

                    // Blocked by player's piece
                    if (Piece.IsColour(targetPiece, playerColour))
                        break;

                    // Add move to list if not in check or check is prevented
                    bool isCapture = targetPiece != Piece.None;
                    bool movePreventsCheck = InCheckLine(target);
                    if (movePreventsCheck || !inCheck) {
                        if (generateQuietMoves || isCapture) {
                            moves.Add(new Move(startSquare, target));
                        }
                    }

                    if (isCapture || movePreventsCheck) {
                        break;
                    }
                }
            }
        }

        // Generate all moves for player's knights
        void GenerateKnightMoves() {
            PieceList knights = board.Knights[playerColourIdx];

            for (int i = 0; i < knights.Count; i++) {
                int start = knights[i];

                // Can't move if pinned
                if (IsPinned(start))
                    continue;

                for (int moveIdx = 0; moveIdx < KnightMoves[start].Length; moveIdx++) {
                    int target = KnightMoves[start][moveIdx];
                    int targetPiece = board.Square[target];
                    bool isCapture = Piece.IsColour(targetPiece, opponentColour);

                    if (generateQuietMoves || isCapture) {
                        // Skip if square occupied, or if in check that won't be prevented
                        if (Piece.IsColour(targetPiece, playerColour) || (inCheck && !InCheckLine(target)))
                            continue;
                        moves.Add(new Move(start, target));
                    }
                }
            }
        }

        // Generates all player's pawn moves
        void GeneratePawnMoves() {
            PieceList pawns = board.Pawns[playerColourIdx];
            int offset = (playerColour == Piece.White) ? 8 : -8; // square offset for pawn move
            int startRank = board.IsWhiteTurn ? 1 : 6;
            int rankBeforeUpgrade = board.IsWhiteTurn ? 6 : 1;
            int enPassantFile = ((int)(board.GameState >> 4) & 15) - 1;
            int enPassantSquare = -1;
            if (enPassantFile != -1)
                enPassantSquare = 8 * (board.IsWhiteTurn ? 5 : 2) + enPassantFile;

            for (int i = 0; i < pawns.Count; i++) {
                int start = pawns[i];
                int rank = BoardCoordinateUtility.GetRank(start);
                bool isOneMoveFromUpgrade = rank == rankBeforeUpgrade;

                if (generateQuietMoves) {
                    int squareAhead = start + offset; // Square infront of pawn

                    if (board.Square[squareAhead] == Piece.None) {
                        if (!IsPinned(start) || IsMovingInLine(offset, start, playerKingSquare)) {
                            // If no check or pawn is preventing it
                            if (!inCheck || InCheckLine(squareAhead)) {
                                if (isOneMoveFromUpgrade) {
                                    // Generate upgrade moves
                                    GenerateUpgradeMoves(start, squareAhead);
                                }
                                else {
                                    moves.Add(new Move(start, squareAhead));
                                }
                            }

                            // Can move 2 squares since pawn is in starting position
                            if (rank == startRank) {
                                int square2Ahead = squareAhead + offset;
                                if (board.Square[square2Ahead] == Piece.None) {
                                    if (!inCheck || InCheckLine(square2Ahead)) {
                                        moves.Add(new Move(start, square2Ahead, Move.Flag.PawnDoubleMove));
                                    }
                                }
                            }
                        }
                    }
                }

                // Captures:
                for (int j = 0; j < 2; j++) {
                    // Check pawn isn't on edge
                    if (SquaresToEdge[start][PawnAttackDirections[playerColourIdx][j]] > 0) {
                        int captureDirection = DirectionOffsets[PawnAttackDirections[playerColourIdx][j]];
                        int target = start + captureDirection;
                        int targetPiece = board.Square[target];

                        // If pawn is pinned and target is not on same line as the pin, skip
                        if (IsPinned(start) && !IsMovingInLine(captureDirection, playerKingSquare, start))
                            continue;

                        // Capture
                        if (Piece.IsColour(targetPiece, opponentColour)) {
                            if (inCheck && !InCheckLine(target))
                                continue;
                            if (isOneMoveFromUpgrade)
                                GenerateUpgradeMoves(start, target);
                            else
                                moves.Add(new Move(start, target));
                        }

                        // Enpassant
                        if (target == enPassantSquare) {
                            int captureSquare = target + (board.IsWhiteTurn ? -8 : 8);
                            if (!InCheckAfterEnPassant(start, target, captureSquare)) {
                                moves.Add(new Move(start, target, Move.Flag.EnPassant));
                            }
                        }
                    }
                }
            }
        }

        // Generates the moves for pawn upgrades
        void GenerateUpgradeMoves(int fromSquare, int toSquare) {
            switch (pawnUpgrades) {
                case PawnUpgrades.ALL:
                    moves.Add(new Move(fromSquare, toSquare, Move.Flag.KnightUpgrade));
                    moves.Add(new Move(fromSquare, toSquare, Move.Flag.RookUpgrade));
                    moves.Add(new Move(fromSquare, toSquare, Move.Flag.BishopUpgrade));
                    moves.Add(new Move(fromSquare, toSquare, Move.Flag.QueenUpgrade));
                    break;
                case PawnUpgrades.QUEEN_KNIGHT:
                    moves.Add(new Move(fromSquare, toSquare, Move.Flag.KnightUpgrade));
                    moves.Add(new Move(fromSquare, toSquare, Move.Flag.QueenUpgrade));
                    break;
                case PawnUpgrades.QUEEN:
                    moves.Add(new Move(fromSquare, toSquare, Move.Flag.QueenUpgrade));
                    break;
            }
        }

        // Checks if a move is following sticking to a line in specified direction
        bool IsMovingInLine(int dir, int startSquare, int targetSquare) {
            int moveDir = DirectionLookup[targetSquare - startSquare + 63];
            return (dir == moveDir || -dir == moveDir);
        }

        // Checks if a square is in a pinned position by opponent pieces
        bool IsPinned(int square) {
            return isPinsInPosition && ((pinLineBitmask >> square) & 1) != 0;
        }

        // Checks if a square is in the line of a piece checking the king
        bool InCheckLine(int square) {
            return inCheck && ((checkBitmask >> square) & 1) != 0;
        }

        // Player can castle with kingside rook
        bool HasKingsideCastlePermission {
            get {
                int mask = board.IsWhiteTurn ? 1 : 4;
                return (board.GameState & mask) != 0;
            }
        }

        // Player can castle with queenside rook
        bool HasQueensideCastlePermission {
            get {
                int mask = board.IsWhiteTurn ? 2 : 8;
                return (board.GameState & mask) != 0;
            }
        }

        // Generates a map of squares attacked by opponent long range pieces
        void GenerateLongRangeAttackMap() {
            opponentRangedAttackMap = 0;
            PieceList enemyRooks = board.Rooks[opponentColourIdx];
            PieceList enemyQueens = board.Queens[opponentColourIdx];
            PieceList enemyBishops = board.Bishops[opponentColourIdx];

            for (int i = 0; i < enemyRooks.Count; i++)
                UpdatePieceAttackMap(enemyRooks[i], 0, 4);
            for (int i = 0; i < enemyQueens.Count; i++)
                UpdatePieceAttackMap(enemyQueens[i], 0, 8);
            for (int i = 0; i < enemyBishops.Count; i++)
                UpdatePieceAttackMap(enemyBishops[i], 4, 8);
        }

        // Updates the long range piece attack map in the specified range
        void UpdatePieceAttackMap(int startSquare, int startDir, int endDir) {
            for (int dir = startDir; dir < endDir; dir++) {
                int dirOffset = DirectionOffsets[dir];

                for (int n = 0; n < SquaresToEdge[startSquare][dir]; n++) {
                    int target = startSquare + dirOffset * (n + 1);
                    int targetPiece = board.Square[target];
                    opponentRangedAttackMap |= 1ul << target;

                    // Stop if hitting a piece
                    if (target != playerKingSquare) {
                        if (targetPiece != Piece.None) {
                            break;
                        }
                    }
                }
            }
        }

        // Generates bitmaps for opponent attacks on player pieces
        void GenerateAttackInfo() {
            GenerateLongRangeAttackMap();

            // Check squares in all directions around king for checks or pins by queen, bishop & rook
            int startDir = 0;
            int endDir = 8;

            // Update start/end direction depending on if opponent has queens/rooks/bishops
            if (board.Queens[opponentColourIdx].Count == 0) {
                startDir = (board.Rooks[opponentColourIdx].Count > 0) ? 0 : 4;
                endDir = (board.Bishops[opponentColourIdx].Count > 0) ? 8 : 4;
            }

            // Loop through all directions
            for (int dir = startDir; dir < endDir; dir++) {
                bool isDiag = dir > 3; // Direction is diagonal
                int sqToEdge = SquaresToEdge[playerKingSquare][dir]; // num squares to edge from king
                int dirOffset = DirectionOffsets[dir];
                bool isPlayerPieceOnLine = false;
                ulong rayMask = 0;

                for (int i = 0; i < sqToEdge; i++) {
                    int square = playerKingSquare + dirOffset * (i + 1);
                    int piece = board.Square[square];
                    rayMask |= 1ul << square;

                    if (piece != Piece.None) {
                        if (Piece.IsColour(piece, playerColour)) {
                            // Check if player piece is pinned
                            if (!isPlayerPieceOnLine) {
                                isPlayerPieceOnLine = true;
                            }
                            // 2nd player piece found in the direction, so pin not possible
                            else {
                                break;
                            }
                        }

                        else {
                            int pieceType = Piece.GetType(piece);

                            // Check if piece in bitmask of pieces able to move in this direction
                            if (isDiag && Piece.IsQueenOrBishop(pieceType) || !isDiag && Piece.IsQueenOrRook(pieceType)) {
                                if (isPlayerPieceOnLine) {
                                    // Piece blocks check so is pin
                                    isPinsInPosition = true;
                                    pinLineBitmask |= rayMask;
                                }
                                // Not blocking attack, so is a check
                                else {
                                    checkBitmask |= rayMask;
                                    inDoubleCheck = inCheck; // double check if was already in check
                                    inCheck = true;
                                }
                                break;
                            }
                            else {
                                // This enemy piece is blocking checks or pins
                                break;
                            }
                        }
                    }
                }
                // Can stop searching in double check as only the king can move
                if (inDoubleCheck) {
                    break;
                }

            }

            // Knight attacks
            PieceList opponentKnights = board.Knights[opponentColourIdx];
            opponentKnightAttackMap = 0;
            bool isKnightCheck = false;

            for (int i = 0; i < opponentKnights.Count; i++) {
                int start = opponentKnights[i];
                opponentKnightAttackMap |= KnightAttackBitboards[start]; // Retrieve bitboard from start square

                // Check if knight is attacking king
                if (!isKnightCheck && BoardCoordinateUtility.BitboardHasSquare(opponentKnightAttackMap, playerKingSquare)) {
                    isKnightCheck = true;
                    inDoubleCheck = inCheck;
                    inCheck = true;
                    checkBitmask |= 1ul << start; // update check bitmask
                }
            }

            // Pawn attacks
            PieceList opponentPawns = board.Pawns[opponentColourIdx];
            OpponentPawnAttackMap = 0;
            bool isPawnCheck = false;

            for (int i = 0; i < opponentPawns.Count; i++) {
                int pawnSquare = opponentPawns[i];
                ulong attacks = PawnAttackBitboards[pawnSquare][opponentColourIdx]; // Retrive bitboard
                OpponentPawnAttackMap |= attacks;

                // Check if pawn is attacking king
                if (!isPawnCheck && BoardCoordinateUtility.BitboardHasSquare(attacks, playerKingSquare)) {
                    isPawnCheck = true;
                    inDoubleCheck = inCheck;
                    inCheck = true;
                    checkBitmask |= 1ul << pawnSquare; // update bitmask
                }
            }

            int enemyKingIdx = board.KingSquare[opponentColourIdx];
            opponentAttackMapNoPawns = opponentRangedAttackMap | opponentKnightAttackMap | KingAttackBitboards[enemyKingIdx];
            OpponentAttackMap = opponentAttackMapNoPawns | OpponentPawnAttackMap;
        }

        // Checks if a square is being attacked by opponent
        bool IsAttacked(int square) {
            return BoardCoordinateUtility.BitboardHasSquare(OpponentAttackMap, square);
        }

        // Checks if player is in check after an Enpassant capture
        bool InCheckAfterEnPassant(int start, int target, int capturedPawnSquare) {
            // Update board:
            board.Square[target] = board.Square[start];
            board.Square[start] = Piece.None;
            board.Square[capturedPawnSquare] = Piece.None;

            bool inCheckAfterEnPasssant = false;
            if (AttackedAfterEnPassant(capturedPawnSquare, start)) {
                inCheckAfterEnPasssant = true;
            }

            // Undo
            board.Square[target] = Piece.None;
            board.Square[start] = Piece.Pawn | playerColour;
            board.Square[capturedPawnSquare] = Piece.Pawn | opponentColour;
            return inCheckAfterEnPasssant;
        }

        // Checks if a square is being attacked by opponent after an enpassant
        bool AttackedAfterEnPassant(int epCaptureSquare, int capturingPawnStartSquare) {
            // Check if bitboard has attacks on king
            if (BoardCoordinateUtility.BitboardHasSquare(opponentAttackMapNoPawns, playerKingSquare))
                return true;

            // Loop horizontally towards the capture to see if there are king attacks
            int dir = (epCaptureSquare < playerKingSquare) ? 2 : 3;

            for (int i = 0; i < SquaresToEdge[playerKingSquare][dir]; i++) {
                int square = playerKingSquare + DirectionOffsets[dir] * (i + 1);
                int piece = board.Square[square];
                if (piece != Piece.None) {
                    // Player piece is blocking
                    if (Piece.IsColour(piece, playerColour)) {
                        break;
                    }
                    // Occupied by opponent piece
                    else {
                        // King is being attacked if the piece can attack horizontally (rook or queen)
                        if (Piece.IsQueenOrRook(piece)) {
                            return true;
                        }
                        else {
                            // Piece can't move in this direction
                            break;
                        }
                    }
                }
            }

            // Check if opponent pawn controls square
            for (int i = 0; i < 2; i++) {
                // Check if diagonal square exists to player's king
                if (SquaresToEdge[playerKingSquare][PawnAttackDirections[playerColourIdx][i]] > 0) {
                    // Check if opponent pawns can attack
                    int piece = board.Square[playerKingSquare + DirectionOffsets[PawnAttackDirections[playerColourIdx][i]]];
                    if (piece == (Piece.Pawn | opponentColour))
                        return true;
                }
            }

            return false;
        }
    }

}