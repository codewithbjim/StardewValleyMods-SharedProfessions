using System.Collections.Generic;

namespace SharedProfessions
{
    class SharedProfessionsMessage
    {
        public IList<int> OriginalProfessions { get; set; }
        public long PlayerID { get; set; }
        public int Skill { get; set; }
        public int SkillLevel { get; set; }
        public bool PendingLevelChangedUpdates { get; set; }
    }
}
