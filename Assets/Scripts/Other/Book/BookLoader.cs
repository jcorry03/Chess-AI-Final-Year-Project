namespace Chess
{
    using System.IO;
    using UnityEngine;

    // Class for handling loading a book from a file
    public class BookLoader : MonoBehaviour
    {
        public int MaxPly; // Maximum number of book moves allowed
        public int MinMovePlayCount = 10;

        // Loads the txt file into a book object
        public static Book LoadBookFromFile(TextAsset bookFile) {
            Book book = new Book();
            StringReader strReader = new StringReader(bookFile.text);
            string str;

            while (!string.IsNullOrEmpty(str = strReader.ReadLine())) {
                // Parse the position key
                ulong key = ulong.Parse(str.Split(':')[0]);
                // Extract move information section
                string[] moveData = str.Split(':')[1].Trim().Split(',');

                for (int i = 0; i < moveData.Length; i++) {
                    string moveDataStr = moveData[i].Trim();

                    if (!string.IsNullOrEmpty(moveDataStr)) {
                        // Extract individual data components:
                        ushort moveValue = ushort.Parse(moveDataStr.Split(' ')[0]);
                        string numTimesPlayedString = moveDataStr.Split(' ')[1].Replace("(", "").Replace(")", "");
                        int numTimesPlayed = int.Parse(numTimesPlayedString);

                        // Add entry to book object
                        book.AddEntry(key, new Move(moveValue), numTimesPlayed);
                    }
                }
            }

            return book;
        }

    }
}