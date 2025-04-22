using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Chess
{
    /*
	 * Class for handling zobrist key hashing of chess positions
	 */
    public static class ZobristHashing
    {
        const int Seed = 3342516;
        const string RandomNumsTxt = "RandomNumbers.txt";

        public static readonly ulong[,,] PiecesArray = new ulong[8, 2, 64]; // [type, colour, index]
        public static readonly ulong[] CastlingPermissions = new ulong[16];
        public static readonly ulong[] EnPassantFile = new ulong[9]; // 0 means no enpassant
        public static readonly ulong SideWithTurn;
        static System.Random prng = new System.Random(Seed);

        static void WriteRandomNumbers() {
            prng = new System.Random(Seed);
            string randomNumberString = "";
            int numRandomNumbers = 64 * 8 * 2 + CastlingPermissions.Length + 9 + 1;

            for (int i = 0; i < numRandomNumbers; i++) {
                randomNumberString += GetRandomULong();
                if (i != numRandomNumbers - 1) {
                    randomNumberString += ',';
                }
            }

            StreamWriter writer = new StreamWriter(randomNumbersPath);
            writer.Write(randomNumberString);
            writer.Close();
        }

        static Queue<ulong> ReadRandomNumbers() {
            // Create file if doesn't exist
            if (!File.Exists(randomNumbersPath)) {
                WriteRandomNumbers();
            }
            Queue<ulong> randomNums = new Queue<ulong>();

            StreamReader streamReader = new StreamReader(randomNumbersPath);
            string randomNumsFileContent = streamReader.ReadToEnd();
            streamReader.Close();
            string[] numbersStrings = randomNumsFileContent.Split(',');

            // Parse strings into numbers and add to queue:
            for (int i = 0; i < numbersStrings.Length; i++) {
                ulong number = ulong.Parse(numbersStrings[i]);
                randomNums.Enqueue(number);
            }
            return randomNums;
        }

        static ZobristHashing() {
            Queue<ulong> randomNums = ReadRandomNumbers();

            for (int square = 0; square < 64; square++) {
                for (int piece = 0; piece < 8; piece++) {
                    PiecesArray[piece, Chessboard.White, square] = randomNums.Dequeue();
                    PiecesArray[piece, Chessboard.Black, square] = randomNums.Dequeue();
                }
            }

            // Castling & Enpassant:
            for (int i = 0; i < 16; i++)
                CastlingPermissions[i] = randomNums.Dequeue();
            for (int i = 0; i < EnPassantFile.Length; i++)
                EnPassantFile[i] = randomNums.Dequeue();

            SideWithTurn = randomNums.Dequeue();
        }

        // Calculates the zobrist key for the board position
        public static ulong CalculateZobristKey(Chessboard board) {
            ulong zobristKey = 0;

            for (int square = 0; square < 64; square++) {
                if (board.Square[square] != 0) {
                    int pieceType = Piece.GetType(board.Square[square]);
                    int pieceColour = Piece.GetColour(board.Square[square]);

                    zobristKey ^= PiecesArray[pieceType, (pieceColour == Piece.White) ? Chessboard.White : Chessboard.Black, square];
                }
            }

            // Add enpassant to key if exists
            int enPassantIdx = (int)(board.GameState >> 4) & 15;
            if (enPassantIdx != -1)
                zobristKey ^= EnPassantFile[enPassantIdx];

            // Update key for black turn
            if (board.ColourWithTurn == Piece.Black)
                zobristKey ^= SideWithTurn;

            // Update key with castling permissions
            zobristKey ^= CastlingPermissions[board.GameState & 0b1111];
            return zobristKey;
        }

        // Calculate random ulong number
        static ulong GetRandomULong() {
            byte[] buffer = new byte[8];
            prng.NextBytes(buffer);
            return BitConverter.ToUInt64(buffer, 0);
        }

        // Path of .txt file containing random numbers
        static string randomNumbersPath {
            get { return Path.Combine(Application.streamingAssetsPath, RandomNumsTxt); }
        }
    }
}