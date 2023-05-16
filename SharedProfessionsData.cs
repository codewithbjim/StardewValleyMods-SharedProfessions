using System.Collections.Generic;
using System.Dynamic;

namespace SharedProfessions
{
    class SharedProfessionsData
    {
        public IList<ProfessionsData> OriginalProfessions { get; set; } = new List<ProfessionsData>();
    }

    class ProfessionsData
    {
        public string DisplayName { get; set; }
        public long PlayerID { get; set; }
        public IList<int> Professions { get; set; }
    }
}
