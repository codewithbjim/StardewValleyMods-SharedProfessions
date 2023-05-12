using System.Collections.Generic;

namespace SharedProfessions
{
    class SharedProfessionsData
    {
        public IList<ProfessionsData> OriginalProfessions { get; set; } = new List<ProfessionsData>();
    }

    class ProfessionsData
    {
        public long PlayerID { get; set; }
        public IList<int> Professions { get; set; }
        public bool PendingLevelChangedUpdates { get; set; }
    }
}
