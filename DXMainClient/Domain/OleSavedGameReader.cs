#nullable enable

using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

using OpenMcdf;

using Rampastring.Tools;

namespace DTAClient.Domain
{
    internal static class OleSavedGameReader
    {
        private const int MaxScenarioDescriptionBytes = 1024 * 1024;
        private const int MaxContentsScanBytes = 1024 * 1024;

        internal static SavedGameMetadata ReadInfo(Stream file)
        {
            using (RootStorage root = RootStorage.Open(file))
            {
                string description;

                using (CfbStream scenarioDescStream = root.OpenStream("Scenario Description"))
                {
                    if (scenarioDescStream.Length > MaxScenarioDescriptionBytes)
                        throw new InvalidDataException($"Scenario Description stream was unexpectedly large: {scenarioDescStream.Length} bytes.");

                    int scenarioDescLength = checked((int)scenarioDescStream.Length);
                    byte[] scenarioDescData = new byte[scenarioDescLength];
                    int bytesRead = 0;

                    while (bytesRead < scenarioDescLength)
                    {
                        int readCount = scenarioDescStream.Read(scenarioDescData, bytesRead, scenarioDescLength - bytesRead);

                        if (readCount == 0)
                            throw new EndOfStreamException("Unexpected end of stream while reading Scenario Description.");

                        bytesRead += readCount;
                    }

                    description = Encoding.Unicode.GetString(scenarioDescData).TrimEnd(['\0']);
                }

                int customMissionID = 0;

                if (root.TryOpenStream("CustomMissionID", out CfbStream? customMissionIdStream))
                {
                    using (customMissionIdStream)
                    {
                        byte[] customMissionIdData = new byte[sizeof(int)];
                        int bytesRead = customMissionIdStream.Read(customMissionIdData, 0, customMissionIdData.Length);
                        customMissionID = bytesRead < customMissionIdData.Length
                            ? throw new EndOfStreamException("Unexpected end of stream while reading CustomMissionID.")
                            : BinaryPrimitives.ReadInt32LittleEndian(customMissionIdData);
                    }
                }

                return new SavedGameMetadata(description, customMissionID, ParseScenario(root));
            }
        }

        /// <summary>
        /// Attempts to read the scenario file name from the save's CONTENTS stream.
        /// Failures are logged and ignored so that a save remains listable even if
        /// the scenario cannot be determined.
        /// </summary>
        private static string? ParseScenario(RootStorage root)
        {
            try
            {
                if (!root.TryOpenStream("CONTENTS", out CfbStream? contentsStream))
                    return null;

                using (contentsStream)
                {
                    int length = checked((int)Math.Min(contentsStream.Length, MaxContentsScanBytes));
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
                    Match match = Regex.Match(contents, @"(?<![A-Za-z0-9_])[A-Za-z0-9_]+\.MAP", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

                    return match.Success ? match.Value : null;
                }
            }
            catch (Exception ex)
            {
                Logger.Log("Could not read the saved game scenario name: " + ex.Message);

                return null;
            }
        }
    }
}
