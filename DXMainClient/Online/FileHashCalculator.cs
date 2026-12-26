using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

using ClientCore;
using ClientCore.I18N;

using DTAClient.DXGUI;

using DTAClient.DXGUI;

using Rampastring.Tools;

namespace DTAClient.Online
{
    public class FileHashCalculator
    {
        private const string CONFIGNAME = "FHCConfig.ini";
        private bool calculateGameExeHash = true;

        private static readonly IReadOnlyList<string> knownTextFileExtensions = [".txt", ".ini", ".json", ".xml"];

        private string[] fileNamesToCheck = ClientConfiguration.Instance.ClientGameType switch
        {
            ClientType.TS => new string[]
            {
                "spawner.xdp",
                "rules.ini",
                "ai.ini",
                "art.ini",
                "shroud.shp",
                "Configs/Rules.ini",
                "Configs/Enhance.ini",
                "Configs/Firestrm.ini",
                "Configs/Art.ini",
                "Configs/ArtE.ini",
                "Configs/ArtFS.ini",
                "Configs/AI.ini",
                "Configs/AIE.ini",
                "Configs/AIFS.ini"
            },
            ClientType.YR => new string[]
            {
                "spawner.xdp",
                "spawner2.xdp",
                "artmd.ini",
                "soundmd.ini",
                "aimd.ini",
                "shroud.shp",
                "Configs/Map Code/Cooperative.ini",
                "Configs/Map Code/Free For All.ini",
                "Configs/Map Code/Land Rush.ini",
                "Configs/Map Code/Meat Grinder.ini",
                "Configs/Map Code/Megawealth.ini",
                "Configs/Map Code/Naval War.ini",
                "Configs/Map Code/Standard.ini",
                "Configs/Map Code/Team Alliance.ini",
                "Configs/Map Code/Unholy Alliance.ini",
                "Configs/Game Options/Allies Allowed.ini",
                "Configs/Game Options/Brutal AI.ini",
                "Configs/Game Options/No Dog Engi Eat.ini",
                "Configs/Game Options/No Spawn Previews.ini",
                "Configs/Game Options/RA2 Classic Mode.ini",
                "Configs/Map Code/GlobalCode.ini",
                "Configs/Map Code/MultiplayerGlobalCode.ini"
            },
            ClientType.Ares => new string[]
            {
                "Ares.dll",
                "Ares.dll.inj",
                "Ares.mix",
                "Syringe.exe",
                "cncnet5.dll",
                "rulesmd.ini",
                "artmd.ini",
                "soundmd.ini",
                "aimd.ini",
                "shroud.shp"
            },
            _ => new string[] { }
        };

        public FileHashCalculator() => ParseConfigFile();

        /// <summary>A file covered by compatibility hashing.</summary>
        public readonly struct TrackedFile
        {
            public TrackedFile(string relativePath, string fullPath)
            {
                RelativePath = relativePath;
                FullPath = fullPath;
            }

            public string RelativePath { get; }

            public string FullPath { get; }
        }

        /// <summary>Enumerates configured files and INI directories used by compatibility checks.</summary>
        public IEnumerable<TrackedFile> EnumerateTrackedFiles()
        {
            foreach (string relativePath in fileNamesToCheck)
            {
                string basePath = NormalizePath(relativePath).StartsWith("Configs/", StringComparison.OrdinalIgnoreCase)
                    ? ProgramConstants.GetBaseResourcePath()
                    : ProgramConstants.GamePath;

                yield return new TrackedFile(relativePath, SafePath.CombineFilePath(basePath, relativePath));
            }

            List<DirectoryInfo> iniPaths = [SafePath.GetDirectory(ProgramConstants.GetBaseResourcePath(), "Configs", "Game Options")];

            if (ClientConfiguration.Instance.ClientGameType != ClientType.YR)
                iniPaths.Add(SafePath.GetDirectory(ProgramConstants.GetBaseResourcePath(), "Configs", "Map Code"));

            // Add coop difficulty INIs unless they were already in one of the paths.
            foreach (var path in ClientConfiguration.Instance.CoopDifficultyINIPaths)
            {
                var fullPath = SafePath.CombineFilePath(ProgramConstants.GamePath, path);
                var dir = SafePath.GetDirectory(Path.GetDirectoryName(fullPath));

                if (iniPaths.Any(x => x.FullName.Equals(dir.FullName)))
                    continue;

                iniPaths.Add(dir);
            }

            foreach (DirectoryInfo path in iniPaths)
            {
                if (!path.Exists)
                    continue;

                foreach (string filename in path.EnumerateFiles("*", SearchOption.AllDirectories).Select(s => s.FullName.Substring(path.FullName.Length)))
                {
                    if (Path.GetFileName(filename).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string fileFullPath = SafePath.CombineFilePath(path.FullName, filename);
                    Debug.Assert(File.Exists(fileFullPath), $"File {fileFullPath} is supposed to but does not exist.");

                    yield return new TrackedFile(SafePath.CombineFilePath(path.Name, filename), fileFullPath);
                }
            }
        }

        private string finalHash = string.Empty;

        public void CalculateHashes()
        {
            FileHashes fh = new()
            {
                ClientDefinitionsHash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GetBaseResourcePath(), ClientConfiguration.CLIENT_DEFS)),
                GameOptionsHash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GamePath, ProgramConstants.BASE_RESOURCE_PATH, ClientConfiguration.GAME_OPTIONS)),
                ClientDXHash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GetBaseResourcePath(), "clientdx.exe")),
                ClientXNAHash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GetBaseResourcePath(), "clientxna.exe")),
                ClientOGLHash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GetBaseResourcePath(), "clientogl.exe")),
                ClientDXNET8Hash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GetBaseResourcePath(), "BinariesNET8", "Windows", "clientdx.dll")),
                ClientXNANET8Hash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GetBaseResourcePath(), "BinariesNET8", "XNA", "clientxna.dll")),
                ClientOGLNET8Hash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GetBaseResourcePath(), "BinariesNET8", "OpenGL", "clientogl.dll")),
                ClientUGLNET8Hash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GetBaseResourcePath(), "BinariesNET8", "UniversalGL", "clientogl.dll")),
                GameExeHash = calculateGameExeHash
                    ? CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GamePath, ClientConfiguration.Instance.GetGameExecutableName()))
                    : string.Empty,
                LauncherExeHash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GamePath, ClientConfiguration.Instance.GameLauncherExecutableName)),
                MPMapsHash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.GamePath, ClientConfiguration.Instance.MPMapsIniPath)),
                FHCConfigHash = CalculateSHA1ForFile(SafePath.CombineFilePath(ProgramConstants.BASE_RESOURCE_PATH, CONFIGNAME)),
            };

            Logger.Log($"Hash for {ProgramConstants.BASE_RESOURCE_PATH}\\{ClientConfiguration.CLIENT_DEFS}: {fh.ClientDefinitionsHash}");
            Logger.Log($"Hash for {ProgramConstants.BASE_RESOURCE_PATH}\\{CONFIGNAME}: {fh.FHCConfigHash}");
            Logger.Log($"Hash for {ProgramConstants.BASE_RESOURCE_PATH}\\{ClientConfiguration.GAME_OPTIONS}: {fh.GameOptionsHash}");
            Logger.Log($"Hash for {ProgramConstants.BASE_RESOURCE_PATH}\\clientdx.exe: {fh.ClientDXHash}");
            Logger.Log($"Hash for {ProgramConstants.BASE_RESOURCE_PATH}\\clientxna.exe: {fh.ClientXNAHash}");
            Logger.Log($"Hash for {ProgramConstants.BASE_RESOURCE_PATH}\\clientogl.exe: {fh.ClientOGLHash}");
            Logger.Log($"Hash for ClientDX NET8: {fh.ClientDXNET8Hash}");
            Logger.Log($"Hash for ClientXNA NET8: {fh.ClientXNANET8Hash}");
            Logger.Log($"Hash for ClientOGL NET8: {fh.ClientOGLNET8Hash}");
            Logger.Log($"Hash for ClientUGL NET8: {fh.ClientUGLNET8Hash}");
            Logger.Log($"Hash for {ClientConfiguration.Instance.MPMapsIniPath}: {fh.MPMapsHash}");

            if (calculateGameExeHash)
                Logger.Log($"Hash for {ClientConfiguration.Instance.GetGameExecutableName()}: {fh.GameExeHash}");

            if (!string.IsNullOrEmpty(ClientConfiguration.Instance.GameLauncherExecutableName))
                Logger.Log($"Hash for {ClientConfiguration.Instance.GameLauncherExecutableName}: {fh.LauncherExeHash}");

            foreach (TrackedFile tracked in EnumerateTrackedFiles())
            {
                string hash = fh.AddHashForFileIfExists(tracked.RelativePath, tracked.FullPath);
                if (!string.IsNullOrEmpty(hash))
                {
                    StoreTrackedFileHash(tracked.FullPath, hash);
                    Logger.Log($"Hash for {tracked.RelativePath}: {hash}");
                }
            }

            // Add the hashes for each checked file from the available translations
            if (Directory.Exists(ClientConfiguration.Instance.TranslationsFolderPath))
            {
                DirectoryInfo translationsFolderPath = SafePath.GetDirectory(ClientConfiguration.Instance.TranslationsFolderPath);

                List<TranslationGameFile> translationGameFiles = ClientConfiguration.Instance.TranslationGameFiles
                    .Where(tgf => tgf.Checked).ToList();

                foreach (DirectoryInfo translationFolder in translationsFolderPath.EnumerateDirectories())
                {
                    foreach (TranslationGameFile tgf in translationGameFiles)
                    {
                        string fileRelativePath = SafePath.CombineFilePath(translationFolder.Name, tgf.Source);
                        string fileFullPath = SafePath.CombineFilePath(translationFolder.FullName, tgf.Source);

                        string hash = fh.AddHashForFileIfExists(fileRelativePath, fileFullPath);
                        if (!string.IsNullOrEmpty(hash))
                            Logger.Log($"Hash for {fileRelativePath}: {hash}");
                    }
                }
            }

            finalHash = fh.GetFinalHash();
            Logger.Log($"Complete hash: {finalHash}");
        }

        public string GetCompleteHash() => finalHash;

        private void ParseConfigFile()
        {
            IniFile config = new IniFile(SafePath.CombineFilePath(ProgramConstants.GetBaseResourcePath(), CONFIGNAME));
            calculateGameExeHash = config.GetBooleanValue("Settings", "CalculateGameExeHash", true);

            List<string> keys = config.GetSectionKeys("FilenameList");
            if (keys == null || keys.Count < 1)
                return;

            List<string> filenames = new List<string>();
            foreach (string key in keys)
            {
                string value = config.GetStringValue("FilenameList", key, string.Empty);
                filenames.Add(value == string.Empty ? key : value);
            }

            fileNamesToCheck = filenames.ToArray();
        }

        internal static string NormalizePath(string path) => path.Replace('\\', '/');

        /// <summary>Hashes computed by the most recent compatibility check, keyed by full path.</summary>
        private static readonly Dictionary<string, CachedFileHash> trackedFileHashes
            = new(StringComparer.OrdinalIgnoreCase);

        private readonly struct CachedFileHash
        {
            public CachedFileHash(FileInfo file, string hash)
            {
                length = file.Length;
                lastWriteTicks = file.LastWriteTimeUtc.Ticks;
                Hash = hash;
            }

            private readonly long length;
            private readonly long lastWriteTicks;

            public string Hash { get; }

            public bool Matches(FileInfo file)
                => length == file.Length && lastWriteTicks == file.LastWriteTimeUtc.Ticks;
        }

        private static void StoreTrackedFileHash(string fullPath, string hash)
        {
            FileInfo file = SafePath.GetFile(fullPath);

            if (file.Exists)
                trackedFileHashes[fullPath] = new CachedFileHash(file, hash);
        }

        /// <summary>
        /// Reuses the hash of an unchanged file. <see cref="CalculateHashes"/> deliberately does not
        /// use this, so that it keeps detecting files modified during a client session.
        /// </summary>
        internal static string GetTrackedFileHash(string fullPath)
        {
            FileInfo file = SafePath.GetFile(fullPath);

            if (!file.Exists)
                return string.Empty;

            if (trackedFileHashes.TryGetValue(fullPath, out CachedFileHash cached) && cached.Matches(file))
                return cached.Hash;

            string hash = CalculateSHA1ForFile(fullPath);

            if (!string.IsNullOrEmpty(hash))
                StoreTrackedFileHash(fullPath, hash);

            return hash;
        }

        private static string CalculateSHA1ForFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            Stream inputStream = OpenFileForHashing(path);
            if (inputStream == null)
                return string.Empty;

            using (inputStream)
            {
                if (knownTextFileExtensions.Contains(Path.GetExtension(path), StringComparer.InvariantCultureIgnoreCase))
                {
                    // Normalize line endings to LF
                    UTF8Encoding utf8Encoding = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

                    using StreamReader reader = new(inputStream, utf8Encoding, detectEncodingFromByteOrderMarks: false);
                    string text = reader.ReadToEnd();
                    text = text.Replace("\r\n", "\n").Trim();

                    byte[] bytes = utf8Encoding.GetBytes(text);

                    using SHA1 sha1 = SHA1.Create();
                    return Utilities.BytesToHexString(sha1.ComputeHash(bytes));
                }
                else
                {
                    using SHA1 sha1 = SHA1.Create();
                    return Utilities.BytesToHexString(sha1.ComputeHash(inputStream));
                }
            }
        }

        /// <summary>
        /// Opens a file for hashing. Files that are not present on the file system
        /// are looked up in the encrypted client asset archive so that packed INI
        /// files (for example GameOptions.ini) can still be hashed.
        /// </summary>
        private static Stream OpenFileForHashing(string path)
        {
            FileInfo file = SafePath.GetFile(path);
            if (file.Exists)
                return file.OpenRead();

            if (ClientAssetPak.TryReadFile(path, out byte[] data))
                return new MemoryStream(data, writable: false);

            return null;
        }

        private class FileHashes()
        {
            public string ClientDefinitionsHash;
            public string GameOptionsHash;
            public string ClientDXHash;
            public string ClientXNAHash;
            public string ClientOGLHash;
            public string ClientDXNET8Hash;
            public string ClientXNANET8Hash;
            public string ClientOGLNET8Hash;
            public string ClientUGLNET8Hash;
            public string MPMapsHash;
            public string GameExeHash;
            public string LauncherExeHash;
            public string FHCConfigHash;

            public readonly SortedDictionary<string, string> AdditionalFileHashes = new(StringComparer.InvariantCultureIgnoreCase);

            public string AddHashForFileIfExists(string relativePath) =>
                AddHashForFileIfExists(relativePath, relativePath);

            public string AddHashForFileIfExists(string relativePath, string filePath)
            {
                Debug.Assert(!relativePath.StartsWith(ProgramConstants.GamePath), $"File path {relativePath} should be a relative path.");

                string hash = CalculateSHA1ForFile(filePath);
                if (!string.IsNullOrEmpty(hash))
                {
                    AdditionalFileHashes[NormalizePath(relativePath)] = hash;
                    return hash;
                }
                else
                {
                    return string.Empty;
                }
            }

            public string GetFinalHash()
            {
                var sb = new StringBuilder();
                sb.Append(ClientDefinitionsHash);
                sb.Append(GameOptionsHash);
                sb.Append(ClientDXHash);
                sb.Append(ClientXNAHash);
                sb.Append(ClientOGLHash);
                sb.Append(ClientDXNET8Hash);
                sb.Append(ClientXNANET8Hash);
                sb.Append(ClientOGLNET8Hash);
                sb.Append(ClientUGLNET8Hash);
                sb.Append(GameExeHash);
                sb.Append(LauncherExeHash);
                sb.Append(MPMapsHash);
                sb.Append(FHCConfigHash);

                // Append additional file hashes, ordered by key
                foreach (string fileHash in AdditionalFileHashes.Values)
                    sb.Append(fileHash);

                // Merge hashes
                string finalHash = sb.ToString();
                byte[] buffer = Encoding.ASCII.GetBytes(finalHash);
                using SHA1 sha1 = SHA1.Create();
                byte[] hash = sha1.ComputeHash(buffer);
                return Utilities.BytesToHexString(hash);
            }
        }
    }
}
