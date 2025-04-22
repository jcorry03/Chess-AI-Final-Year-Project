namespace Chess
{
    using System.Collections.Generic;

    /*
     * Class for storing book moves
     */
    [System.Serializable]
    public class Book
    {

        public Dictionary<ulong, BookPosition> positions;

        public Book() {
            positions = new Dictionary<ulong, BookPosition>();
        }

        // Check if book has a chess position
        public bool ContainsKey(ulong key) {
            return positions.ContainsKey(key);
        }

        // Gets a random book move, weighted toward moves that haven't been played before
        public Move GetRndBookMove(ulong key) {
            BookPosition position = positions[key];
            ushort[] moves = new List<ushort>(position.movePlayedCount.Keys).ToArray();
            int[] numTimesMovePlayed = new List<int>(position.movePlayedCount.Values).ToArray();

            // Store weights for each move
            float[] weights = new float[moves.Length];
            for (int i = 0; i < weights.Length; i++)
                weights[i] = numTimesMovePlayed[i];
            SmoothWeights(weights, 0.5f);

            // Add weights
            float sum = 0;
            foreach (float w in weights) {
                sum += w;
            }

            // Calculate the cumulative probabilities for each move
            float[] cumulativeChances = new float[weights.Length];
            float prevChance = 0;
            for (int i = 0; i < weights.Length; i++) {
                cumulativeChances[i] = prevChance + weights[i] / sum;
                prevChance = cumulativeChances[i];
            }

            // Return random move
            System.Random rng = new System.Random();
            float rndFloat = (float)rng.NextDouble();
            for (int i = 0; i < moves.Length; i++) {
                if (rndFloat <= cumulativeChances[i])
                    return new Move(moves[i]);
            }

            return new Move(moves[0]);
        }

        // Smooths weights by computing averages and applying a strength value (0-1)
        void SmoothWeights(float[] weights, float strength) {
            float sum = 0;
            foreach (float w in weights)
                sum += w;
            float avg = sum / weights.Length;

            for (int i = 0; i < weights.Length; i++) {
                float avgOffset = avg - weights[i];
                weights[i] += avgOffset * strength;
            }
        }

        // Add a [key, position] entry to the book
        public void AddEntry(ulong key, Move move) {
            if (!positions.ContainsKey(key))
                positions.Add(key, new BookPosition());
            positions[key].AddMove(move);
        }

        // Add a [key, position] entry to the book with the number of times it has been played
        public void AddEntry(ulong positionKey, Move move, int numTimesPlayed) {
            if (!positions.ContainsKey(positionKey)) {
                positions.Add(positionKey, new BookPosition());
            }

            positions[positionKey].AddMove(move, numTimesPlayed);
        }
    }

    [System.Serializable]
    public class BookPosition
    {
        public Dictionary<ushort, int> movePlayedCount;

        public BookPosition() {
            movePlayedCount = new Dictionary<ushort, int>();
        }

        // Add a move to the dictionary and count the times its been played
        public void AddMove(Move move, int numTimesPlayed = 1) {
            if (movePlayedCount.ContainsKey(move.Value))
                movePlayedCount[move.Value]++;
            else
                movePlayedCount.Add(move.Value, numTimesPlayed);
        }
    }

}