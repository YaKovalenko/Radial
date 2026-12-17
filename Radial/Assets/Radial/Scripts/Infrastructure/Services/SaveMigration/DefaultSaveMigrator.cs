using System.Collections.Generic;
using Radial.Radial.Scripts.Utils;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveMigration
{
    public class DefaultSaveMigrator : ISaveMigrator
    {
        public Dictionary<string, string> Migrate(Dictionary<string, string> oldData, int fromVersion, int toVersion)
        {
            var data = new Dictionary<string, string>(oldData);
            for (int version = fromVersion; version < toVersion; version++) Step(data, version);
            return data;
        }

        private static void Step(Dictionary<string, string> data, int version)
        {
            switch (version)
            {
                default:
                    DebugLogger.DebugWarning($"[SaveMigration] No migration step from version {version}");
                    break;
            }
        }
    }
}
