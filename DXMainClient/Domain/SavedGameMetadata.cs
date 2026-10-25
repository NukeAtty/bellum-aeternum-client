#nullable enable

namespace DTAClient.Domain
{
    internal sealed class SavedGameMetadata
    {
        internal SavedGameMetadata(string description, int customMissionID, string? scenario = null)
        {
            Description = description;
            CustomMissionID = customMissionID;
            Scenario = scenario;
        }

        public string Description { get; }
        public int CustomMissionID { get; }
        public string? Scenario { get; }
    }
}
