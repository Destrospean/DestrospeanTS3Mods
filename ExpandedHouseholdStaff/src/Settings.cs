using Sims3.SimIFace;

namespace Sims3.Gameplay.Destrospean.ExpandedHouseholdStaff
{
    public class Settings
    {
        [Tunable]
        public static bool kAllowAllServicesOnCommunityLots;

        [Tunable]
        public static bool kExportServiceCollectionsAsXMLs;

        [Tunable]
        public static bool kShowAdvancedOutputDialogs;
        
        [Tunable]
        public static bool kUseMannequinsForPlanningUniforms = true;
    }
}
