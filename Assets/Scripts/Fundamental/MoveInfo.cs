using System;
using System.Collections.Generic;

namespace Chess
{
    /*
     * Static class that calculates & stores precomputed data for legal piece moves & attack bitboards
     */
    public static class MoveInfo
    {
        public static readonly int[] DirectionOffsets = { 8, -8, -1, 1, 7, -7, 9, -9 }; // (N, S, W, E, NW, SE, NE, SW)
        public static readonly int[][] SquaresToEdge; // [direction][square index] = No. of squares available from given square to edge of board in direction

        // Stores indices of every square the piece can go to, from any square:
        public static readonly byte[][] KnightMoves;
        public static readonly byte[][] KingMoves;
        public static readonly ulong[] RookMoves;
        public static readonly ulong[] BishopMoves;
        public static readonly ulong[] QueenMoves;

        // Bitboards of squares that pieces attack, from any square
        public static readonly ulong[] KnightAttackBitboards;
        public static readonly ulong[] KingAttackBitboards;
        public static readonly ulong[][] PawnAttackBitboards;
        public static readonly int[][] PawnAttacksWhite;
        public static readonly int[][] PawnAttacksBlack;

        // Pawn attack directions (white: NW, NE - black: SW SE)
        public static readonly byte[][] PawnAttackDirections = {
            new byte[] { 4, 6 },
            new byte[] { 7, 5 }
        };
        public static readonly int[] DirectionLookup;
        public static int[,] OrthogonalDistance; // Distance between 2 squares
        public static int[,] KingDistance; // Num moves for king to go from square A to B
        public static int[] CentreManhattanDistance; // Distance from centre to a square

        // Returns orthogonal distance between 2 squares
        public static int RookDistToSquare(int startSquare, int targetSquare) {
            return OrthogonalDistance[startSquare, targetSquare];
        }

        // Precompute data
        static MoveInfo() {
            PawnAttacksWhite = new int[64][];
            PawnAttacksBlack = new int[64][];
            SquaresToEdge = new int[8][];
            KnightMoves = new byte[64][];
            KingMoves = new byte[64][];
            SquaresToEdge = new int[64][];
            RookMoves = new ulong[64];
            BishopMoves = new ulong[64];
            QueenMoves = new ulong[64];

            // Calculating knight moves for every square on board:
            int[] knightOffsets = { 15, 17, -17, -15, 10, -6, 6, -10 };
            KnightAttackBitboards = new ulong[64];
            KingAttackBitboards = new ulong[64];
            PawnAttackBitboards = new ulong[64][];

            for (int square = 0; square < 64; square++) {
                int y = square / 8;
                int x = square - y * 8;
                // Directions:
                int N = 7 - y;
                int S = y;
                int E = 7 - x;
                int W = x;

                SquaresToEdge[square] = new int[8];
                SquaresToEdge[square][0] = N;
                SquaresToEdge[square][1] = S;
                SquaresToEdge[square][2] = W;
                SquaresToEdge[square][3] = E;
                SquaresToEdge[square][4] = Math.Min(N, W);
                SquaresToEdge[square][5] = Math.Min(S, E);
                SquaresToEdge[square][6] = Math.Min(N, E);
                SquaresToEdge[square][7] = Math.Min(S, W);

                // Knights:
                // All squares knight can go to from current position:
                List<byte> validKnightMoves = new List<byte>();
                ulong knightBitboard = 0;

                foreach (int offset in knightOffsets) {
                    int moveSquare = square + offset;
                    if (moveSquare >= 0 && moveSquare < 64) {
                        int squareY = moveSquare / 8;
                        int squareX = moveSquare - squareY * 8;

                        // Check if indices have wrapped around side of board)
                        int moveDist = Math.Max(Math.Abs(x - squareX), Math.Abs(y - squareY));
                        if (moveDist == 2) {
                            validKnightMoves.Add((byte)moveSquare);
                            knightBitboard |= 1ul << moveSquare; // update knight moves bitboard
                        }
                    }
                }
                KnightMoves[square] = validKnightMoves.ToArray(); // Update valid knight moves array from current square
                KnightAttackBitboards[square] = knightBitboard;

                // Kings:
                // All squares king can go to from current position:
                List<byte> legalKingMoves = new List<byte>();
                foreach (int offset in DirectionOffsets) {
                    int moveSquare = square + offset;

                    if (moveSquare >= 0 && moveSquare < 64) {
                        int squareY = moveSquare / 8;
                        int squareX = moveSquare - squareY * 8;

                        // Check indices
                        int moveDist = Math.Max(Math.Abs(x - squareX), Math.Abs(y - squareY));
                        if (moveDist == 1) {
                            legalKingMoves.Add((byte)moveSquare);
                            KingAttackBitboards[square] |= 1ul << moveSquare;
                        }
                    }
                }
                KingMoves[square] = legalKingMoves.ToArray(); // Update valid king moves from current square

                // Pawns:
                // Calculate valid captures for black & white pawns, and update their bitboards:
                List<int> capturesWhite = new List<int>();
                List<int> capturesBlack = new List<int>();
                PawnAttackBitboards[square] = new ulong[2];
                if (x > 0) {
                    if (y < 7) {
                        capturesWhite.Add(square + 7);
                        PawnAttackBitboards[square][Chessboard.White] |= 1ul << (square + 7);
                    }
                    if (y > 0) {
                        capturesBlack.Add(square - 9);
                        PawnAttackBitboards[square][Chessboard.Black] |= 1ul << (square - 9);
                    }
                }
                if (x < 7) {
                    if (y < 7) {
                        capturesWhite.Add(square + 9);
                        PawnAttackBitboards[square][Chessboard.White] |= 1ul << (square + 9);
                    }
                    if (y > 0) {
                        capturesBlack.Add(square - 7);
                        PawnAttackBitboards[square][Chessboard.Black] |= 1ul << (square - 7);
                    }
                }
                // Update attack moves from current square
                PawnAttacksWhite[square] = capturesWhite.ToArray();
                PawnAttacksBlack[square] = capturesBlack.ToArray();

                // Rooks:
                for (int dir = 0; dir < 4; dir++) {
                    int dirOffset = DirectionOffsets[dir];
                    for (int n = 0; n < SquaresToEdge[square][dir]; n++) {
                        int target = square + dirOffset * (n + 1);
                        RookMoves[square] |= 1ul << target; // Update rook moves for current square
                    }
                }

                // Bishops:
                for (int dir = 4; dir < 8; dir++) {
                    int dirOffset = DirectionOffsets[dir];
                    for (int n = 0; n < SquaresToEdge[square][dir]; n++) {
                        int target = square + dirOffset * (n + 1);
                        BishopMoves[square] |= 1ul << target; // Update bishop moves for current square
                    }
                }

                // Queens: (combine rook & bishop)
                QueenMoves[square] = RookMoves[square] | BishopMoves[square];
            }

            // Direction lookup:
            DirectionLookup = new int[127];

            for (int i = 0; i < 127; i++) {
                int offset = i - 63;
                int absOffset = Math.Abs(offset);
                int absDir = 1;

                if (absOffset % 9 == 0)
                    absDir = 9;
                else if (absOffset % 8 == 0)
                    absDir = 8;
                else if (absOffset % 7 == 0)
                    absDir = 7;

                DirectionLookup[i] = absDir * Math.Sign(offset);
            }

            // Distance lookup (distances from every square to every other square):
            OrthogonalDistance = new int[64, 64];
            KingDistance = new int[64, 64];
            CentreManhattanDistance = new int[64];

            for (int sq1 = 0; sq1 < 64; sq1++) {
                ChessCoordinate coord1 = BoardCoordinateUtility.CoordFromIndex(sq1);
                int filesFromCentre = Math.Max(3 - coord1.fileIndex, coord1.fileIndex - 4);
                int ranksFromCentre = Math.Max(3 - coord1.rankIndex, coord1.rankIndex - 4);
                CentreManhattanDistance[sq1] = filesFromCentre + ranksFromCentre;

                for (int sq2 = 0; sq2 < 64; sq2++) {
                    ChessCoordinate coord2 = BoardCoordinateUtility.CoordFromIndex(sq2);
                    int rankDistance = Math.Abs(coord1.rankIndex - coord2.rankIndex);
                    int fileDistance = Math.Abs(coord1.fileIndex - coord2.fileIndex);

                    OrthogonalDistance[sq1, sq2] = fileDistance + rankDistance;
                    KingDistance[sq1, sq2] = Math.Max(fileDistance, rankDistance);
                }
            }
        }
    }
}