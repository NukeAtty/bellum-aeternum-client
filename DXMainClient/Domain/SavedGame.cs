#nullable enable

using System;
using System.IO;

using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using OpenMcdf;

using ClientCore;

using Rampastring.Tools;

namespace DTAClient.Domain
{
    /// <summary>
    /// A single-player saved game.
    /// </summary>
    public class SavedGame
    {
        const string SAVED_GAME_PATH = "Saved Games/";

        const int MAX_SCENARIO_DESCRIPTION_BYTES = 1024 * 1024;
        const int MAX_CONTENTS_SCAN_BYTES = 1024 * 1024;

        public SavedGame(string fileName)
        {
            FileName = fileName;
        }

        public string FileName { get; private set; }
        public string GUIName { get; private set; } = string.Empty;
        public DateTime LastModified { get; private set; }
        public int CustomMissionID { get; private set; }

        /// <summary>
        /// The scenario file name stored in the saved game (for example "SOV05SMD.MAP"),
        /// or null when it could not be determined.
        /// </summary>

        public string? Scenario { get; private set; }

        /// <summary>
        /// Reads and sets the saved game's name and last modified date, and returns true if succesful.
        /// </summary>
        /// <returns>True if parsing the info was succesful, otherwise false.</returns>
        public bool ParseInfo()
        {
            try
            {
                FileInfo savedGameFileInfo = SafePath.GetFile(ProgramConstants.GamePath, SAVED_GAME_PATH, FileName);

                using (Stream file = savedGameFileInfo.Open(FileMode.Open, FileAccess.Read))
                {
                    SavedGameMetadata metadata = OpenTSSavedGameReader.HasSignature(file)
                        ? OpenTSSavedGameReader.ReadInfo(file)
                        : OleSavedGameReader.ReadInfo(file);

                    GUIName = metadata.Description;
                    CustomMissionID = metadata.CustomMissionID;
                    Scenario = metadata.Scenario;
                }

                LastModified = savedGameFileInfo.LastWriteTime;

                return true;
            }
            catch (Exception ex)
            {
                Logger.Log("An error occured while parsing saved game " + FileName + ":" +
                    ex.ToString());

                return false;
            }
        }

        /// <summary>
        /// Attempts to read the scenario file name from the save's CONTENTS stream.
        /// Failures are logged and ignored so that a save remains listable even if
        /// the scenario cannot be determined.
        /// </summary>
        private void ParseScenario(RootStorage root)
        {
            try
            {
                if (!root.TryOpenStream("CONTENTS", out CfbStream contentsStream))
                    return;

                using (contentsStream)
                {
                    int length = checked((int)Math.Min(contentsStream.Length, MAX_CONTENTS_SCAN_BYTES));
                    byte[] buffer = new byte[length];

                    int bytesRead = 0;
                    while (bytesRead < length)
                    {
                        int readCount = contentsStream.Read(buffer, bytesRead, length - bytesRead);
                        if (readCount == 0)
                            break;

                        bytesRead += readCount;
                    }

                    string contents = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                    Match match = Regex.Match(contents, @"[A-Za-z0-9_]+\.MAP", RegexOptions.IgnoreCase);
                    if (match.Success)
                        Scenario = match.Value;
                }
            }
            catch (Exception ex)
            {
                Logger.Log("An error occured while reading the scenario name of saved game " +
                    FileName + ": " + ex.Message);
            }
        }
    }
}
